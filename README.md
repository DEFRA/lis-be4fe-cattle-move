# lis-be4fe-cattle-move

Part of the Livestock Information Service (LIS), which lets livestock keepers, owners, agents and
delegates record and manage their animals.

This is the backend-for-frontend (BE4FE) API for the cattle move microsite. It gives the
`lis-apps-cattle-move` spoke one API for building up a move submission and sending it to
`lis-api-cattle`. It is a .NET 10 minimal API that keeps submissions in MongoDB.

Deployed on the Core Delivery Platform (CDP). See the
[CDP portal service page](https://portal.cdp-int.defra.cloud/services/lis-be4fe-cattle-move) for
environments, deployments, logs and metrics.

## Architecture

```text
hub (front-office or back-office) → lis-apps-cattle-move → this API → lis-api-cattle → KRDS and CADS
```

- Callers: intended for `lis-apps-cattle-move` only, which calls it. This is an internal CDP
  service with no sign-in of its own.
- Authentication: every `/off/submission`, `/on/submission` and `/data` endpoint needs an `x-api-key` header that matches one of the keys in
  `ApiKeyAuthentication__Keys__N`, or it returns `401`. The spoke is expected to send its key from `CATTLE_MOVE_API_KEY`.
  `/health`, the OpenAPI document and Scalar are anonymous. The endpoints use the `ServiceToService`
  authorisation policy, so another scheme can be added to that policy later. Every submission and `/data` request also
  needs an `x-cdp-request-id` header (see [Correlation ID](#correlation-id)).
- User identity: every submission request also needs the hub token the spoke forwards, in `x-lis-jwt-assertion`, or it
  returns `401`. Drafts belong to the user it names: the user key is the base64url SHA-256 of the token's `iss` and `sub`.
  The spoke has already verified the token, so this API only decodes it and does not check its signature or expiry. Nothing
  from the token is logged.
- Downstream calls: `lis-api-cattle`, through the client in `src/Integrations/CattleApi`, for the animal lookups and to
  send each submitted move as a bundle to its `v1/moves` endpoint. This API does not send or check an AWS STS service token.
- Data store: MongoDB (database `lis-be4fe-cattle-move`) holds submissions in two collections: `off-movement-submissions` for
  off-movements and `on-movement-submissions` for on-movements. The old `submissions` collection is no longer used and can be
  dropped. Each submission has a GUID as its document id, which stays internal, and a hash id (`XXX-XXX-XXX`, Crockford
  base32) that is the only id the API uses.

See [HUB-ARCHITECTURE.md](https://github.com/DEFRA/lis-dev/blob/main/HUB-ARCHITECTURE.md) for the hub and spoke design.

### Structure

- `src/Api` is the application: endpoints, authentication, middleware and services
- `src/Integrations/CattleApi` is the client for `lis-api-cattle`
- `src/Models` holds the shared request and response models, including the move bundle sent to `lis-api-cattle`
- `tests/Api.Tests` holds the unit and endpoint tests
- `compose.yml` starts MongoDB and this API on their own

### Endpoints

Paths under `/off/submission`, `/on/submission` and `/data` need the `x-api-key` and `x-cdp-request-id` headers. Paths under
`/off/submission` and `/on/submission` also need the `x-lis-jwt-assertion` hub token.

| Method and path | Purpose |
|---|---|
| `GET /health` | Health check |
| `GET /openapi/v1.json` | OpenAPI v1 document (`/openapi` redirects to it) |
| `GET /scalar/v1` | Interactive Scalar API reference |
| `/off/submission/{county}/{parish}/{holding}/...` | The submission endpoints for off-movements (installation `off-movement`). Submitting sends the move to the cattle API with the direction `off` |
| `/on/submission/{county}/{parish}/{holding}/...` | The submission endpoints for on-movements (installation `on-movement`). Submitting sends the move with the direction `on` |
| `GET /data/{county}/{parish}/{holding}/animals` | All animals on the holding, with breed, date of birth and sex, from the cattle API. `404` if the holding is unknown |
| `GET /data/{county}/{parish}/{holding}/animals/{animalId}` | The animal on the holding whose eartag matches `animalId`, from the cattle API. `404` if the holding is unknown or no animal on it has that eartag |
| `POST /data/animals/registered` | The national existence check. The body `{"eartags": [...]}` holds up to 500 ear tags, in any spacing or case. Returns `{"eartags": [...]}`: those that are a live animal on any holding, in capitals with no spaces, each once, in the order given. `400` if the list is missing or too long |

Both sets are the BFF framework submission endpoints, from the
[`Defra.Livestock.Sdk.Submissions`](https://github.com/DEFRA/lis-sdk-nuget-submissions#endpoints) package. A draft under one
is never seen under the other: each is a separate installation of the package with its own collection, transfer and
clean-up, and the direction is the route, not something held on the submission.

The `/data` endpoints return `400` for an invalid CPH and `503` when the cattle API is unavailable or answers `429`, `502`,
`503` or `504`. The cattle API has no batch lookup, so `POST /data/animals/registered` makes one `v1/cattle/{earTag}` call
per distinct ear tag, at most 8 at a time. Errors use problem details; a `500` carries a generic detail, and the exception is only logged.

The submission endpoints, their storage in the MongoDB collections and the cleanup of old submissions
come from [`Defra.Livestock.Sdk.Submissions`](https://github.com/DEFRA/lis-sdk-nuget-submissions); this service supplies the
Mongo database (through `Defra.Livestock.Sdk.Storage.Mongo`), the service-to-service
authorization, the user key (the package's hub token provider, `AddHubTokenSubmissionUserKey`) and the transfer. Each
user sees and changes only their own drafts. The transfers (`OffMovementSubmissionTransfer` and `OnMovementSubmissionTransfer`) post the completed submission to the cattle API's
`v1/moves` endpoint. Submitting returns:

- `400` when the cattle API rejects the bundle, or when an animal has no movement date
- `503` when the cattle API is unavailable or answers `429`, `502`, `503` or `504`

In both cases the submission stays a draft, so it can be corrected or retried.

### Correlation ID

Every submission and `/data` endpoint needs a single `x-cdp-request-id` header, as set out in the
[Correlation ID standard](https://eaflood.atlassian.net/wiki/spaces/LDD/pages/6438093586/Correlation+ID+standard).
Without it the request is rejected with `400` and `"code": "missing_header"` before authentication runs.
A value that is not printable ASCII or is longer than 128 characters is rejected with `400` and `"code": "invalid_header"`.
The value is returned on the response and as `correlationId` in error problem details, written as `CorrelationId`
on every log line, and sent on to `lis-api-cattle`. When calling the API by hand, send your own, for example
`-H 'x-cdp-request-id: local-test-1'`.

The OpenAPI document declares the header as required on every endpoint that checks it
(`CorrelationIdOpenApiExtensions`), with an example GUID. Scalar fills that example in, so requests sent from
`/scalar/v1` carry the header without any setup. The example stays the same until the API restarts; edit it in
Scalar if you want a different value per request.

## Prerequisites

- The .NET SDK named in `global.json` (10.0.100 or later; check with `dotnet --version`)
- Docker with Docker Compose
- A local clone of [lis-dev](https://github.com/DEFRA/lis-dev) (recommended, see [Running with lis-dev](#running-with-lis-dev-recommended))

## Setup

### Development

```bash
dotnet restore be4fe-cattle-move.slnx
dotnet build be4fe-cattle-move.slnx
```

There is no `.env` file. Configuration comes from `appsettings.json`, `appsettings.<Environment>.json` and
environment variables, in that order (see [Configuration](#configuration)). The `Development` launch profile in
`src/Api/Properties/launchSettings.json` sets the values needed to run on the host.

### Test

There are no tools to install beyond the .NET SDK. Tests use xUnit v3 on Microsoft.Testing.Platform (MTP), set as the
`dotnet test` runner in `global.json`, and need no Docker or database.

## Running with lis-dev (recommended)

[lis-dev](https://github.com/DEFRA/lis-dev) runs the wider stack locally with Docker Compose and serves it behind
local HTTPS hostnames. Follow its README for the one-time setup.

Start the stack:

```bash
cd lis-dev
docker compose up -d
```

In compose this API is the `lis-be4fe-cattle-move` service, built from this repo and published on port 8088.
Compose does not yet set `CattleApi__BaseUrl`, `CattleApi__ApiKey` or `ApiKeyAuthentication__Keys__0`, so until it does
submission and `/data` requests are rejected with `401` there. `/health` works.

To work on this API with the rest of the stack still in Docker, stop its container and run it on the host on the same
port:

```bash
cd lis-dev
docker compose stop lis-be4fe-cattle-move

cd be4fe/cattle-move
ASPNETCORE_URLS=http://localhost:8088 \
Mongo__DatabaseUri=mongodb://127.0.0.1:27017/ \
CattleApi__BaseUrl=http://localhost:8091 \
CattleApi__ApiKey=local-dev-cattle-api-key \
ApiKeyAuthentication__Keys__0=local-dev-cattle-move-api-key \
dotnet run --project src/Api --no-launch-profile
```

MongoDB and `lis-api-cattle` publish ports 27017 and 8091 on the host. Use `dotnet watch` in place of `dotnet run` to
restart on changes. When done, press Ctrl+C and run `docker compose start lis-be4fe-cattle-move`.

## Running standalone

You can also run the API on its own with the `Development` launch profile:

```bash
docker compose up -d mongodb
dotnet run --project src/Api --launch-profile Development   # http://localhost:8088
```

The launch profile uses the lis-dev ports: this API on 8088 and `lis-api-cattle` on `http://localhost:8091`.

`/health` and `/scalar/v1` work without any other service, because the cattle API options are only checked when
used. The submission endpoints need MongoDB on `127.0.0.1:27017`.

To run this API and MongoDB together in containers, without lis-dev:

```bash
docker compose up --build
```

This publishes the API on <http://localhost:3227> and expects `lis-api-cattle` on `host.docker.internal:3250`.

### Configuration

Settings are in `src/Api/appsettings.json`, with `appsettings.Development.json` for local use. Each setting can be
overridden by an environment variable, with `__` in place of `:`. Values marked secret must be set as secrets in
the CDP portal for every deployed environment.

| Variable | Description | Required | Default |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | Selects `appsettings.<Environment>.json` | no | `Production` |
| `ASPNETCORE_URLS` | Address and port to bind. The container sets `http://+:8085` | no | .NET default |
| `Mongo__DatabaseUri` | MongoDB connection string. CDP replaces the placeholder with the platform's AWS-authenticated URI | yes | `mongodb://set-automatically-when-deployed/admin?authSource=$external&authMechanism=MONGODB-AWS` (`mongodb://127.0.0.1:27017` in Development) |
| `Mongo__DatabaseName` | MongoDB database name | yes | `lis-be4fe-cattle-move` |
| `CattleApi__BaseUrl` | Base URL of `lis-api-cattle`. CDP sets it per environment | for the `/data` animal lookups | empty (`http://localhost:5019` in Development) |
| `CattleApi__ApiKey` | Secret. Key sent to `lis-api-cattle` as `x-api-key`. Must match one of that API's `ApiKeyAuthentication__Keys__N` | for the `/data` animal lookups | empty |
| `ApiKeyAuthentication__Keys__0` | Secret. Key callers must send as `x-api-key`. Must equal `CATTLE_MOVE_API_KEY` in `lis-apps-cattle-move` | yes | none |
| `ApiKeyAuthentication__Keys__1` | Secret. Optional second key, so a key can be rotated without downtime | no | none |
| `ApiKeyAuthentication__HeaderName` | Header that carries the key | no | `x-api-key` |
| `TraceHeader` | Header copied from the request to downstream calls | no | `x-cdp-request-id` |
| `AllowedHosts` | ASP.NET allowed hosts | no | `*` |
| `Serilog__MinimumLevel__Default` | Log level | no | `Information` |
| `HTTP_PROXY`, `HTTPS_PROXY`, `NO_PROXY` | Outbound proxy settings, read by the default .NET handler | no | none |
| `TRUSTSTORE_*` | CDP-supplied certificates, loaded into the trust store at start-up | no | none |

With no inbound key configured, the API starts and answers `/health` but rejects every submission and `/data` request. With no
`CattleApi__BaseUrl` or `CattleApi__ApiKey`, it also starts, as those are only checked when the cattle API is called.
On CDP, logs go to the console in Elastic Common Schema format. Request paths are logged as the route template
(for example `/off/submission/{county}/{parish}/{holding}/{submissionId}/{animalId}`), never the raw path, because the path can carry identifiers. The
sources that log raw URLs (ASP.NET Core hosting, `HttpClient` and the SDK REST client) are held at `Warning`
whatever the configuration says.

## Running tests

```bash
dotnet test be4fe-cattle-move.slnx      # unit and endpoint tests
dotnet test be4fe-cattle-move.slnx --coverage --coverage-output-format xml --report-trx --results-directory coverage   # as CI's Sonar job runs them
dotnet format be4fe-cattle-move.slnx    # format the code; the build also runs StyleCop and Sonar analysers
```

The tests run on MTP only: the test project is an executable with no VSTest packages, and coverage and TRX reports come
from the `Microsoft.Testing.Extensions.CodeCoverage` and `Microsoft.Testing.Extensions.TrxReport` extensions. MTP-only
arguments such as `--coverage` are not available under VSTest.

`tests/Api.Tests` covers authentication, the hub token check, the correlation ID check, error handling, logging, OpenAPI,
the cattle API client (including the `v1/moves` call), the `/data` endpoints, the submission wiring and the transfer of a
submission into a move bundle. The endpoint tests run in memory with the submission service replaced and the submission cleanup
turned off, so they need no Docker or database. The MongoDB submission repository itself is not covered by them.

End-to-end journeys are covered by [lis-journey-tests](https://github.com/DEFRA/lis-journey-tests).

## Monitoring

- Health check: `GET /health` returns `{"status":"Healthy"}`. It shows the API is running and does not call MongoDB or `lis-api-cattle`.
- Logs: OpenSearch dashboard per environment, linked from the [CDP portal service page](https://portal.cdp-int.defra.cloud/services/lis-be4fe-cattle-move) under Logs
- Metrics: Grafana dashboard per environment, linked from the [CDP portal service page](https://portal.cdp-int.defra.cloud/services/lis-be4fe-cattle-move) under Metrics

## Pipelines

Build, versioning and publishing run in GitHub Actions (`.github/workflows`) using the shared composite actions from
[lis-github-actions](https://github.com/DEFRA/lis-github-actions):

- **Pull request to `main`**: version, build and test, Sonar analysis
- **Push to a `feature/` or `hotfix/` branch**: prerelease build and test, Sonar analysis, then a prerelease tag if the quality gate passes
- **Merge to `main`**: build and test, Sonar analysis, then a release tag if the quality gate passes
- **Release tag pushed**: publish the container image to CDP

Versions come from git tags (SemVer). The `Dockerfile` runs the tests and publishes the API.

## Branching policy

The repo uses mainline development. Branch from `main` and name the branch:

- `feature/LREG-<ticket>-<short-kebab-description>`
- `hotfix/LREG-<ticket>-<short-kebab-description>`

`LREG` must be uppercase, because the GitHub ruleset rejects other branch names. Rebase onto `main`
rather than merging `main` in. Incomplete work goes behind a feature flag.

## Contributing to this project

- Follow the [Defra software development standards](https://github.com/DEFRA/software-development-standards).
- Before you push, run `dotnet format be4fe-cattle-move.slnx` and `dotnet test be4fe-cattle-move.slnx`. Fix StyleCop and Sonar warnings rather than suppress them.
- Open a pull request against `main` using the PR template. CI must pass and the Sonar quality gate must be green before merge.

## Licence

THIS INFORMATION IS LICENSED UNDER THE CONDITIONS OF THE OPEN GOVERNMENT LICENCE found at:

<http://www.nationalarchives.gov.uk/doc/open-government-licence/version/3>

The following attribution statement MUST be cited in your products and applications when using this information.

> Contains public sector information licensed under the Open Government licence v3

### About the licence

The Open Government Licence (OGL) was developed by the Controller of His Majesty's Stationery Office (HMSO) to enable information providers in the public sector to license the use and re-use of their information under a common open licence.

It is designed to encourage use and re-use of information freely and flexibly, with only a few conditions.
