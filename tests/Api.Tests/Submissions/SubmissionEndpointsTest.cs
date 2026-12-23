// <copyright file="SubmissionEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Submissions;

using System.Net;
using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Authentication;
using Defra.Livestock.Be4Fe.Api.Middleware.Headers;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Api.Tests.Authentication;
using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Sdk.Submissions;
using Defra.Livestock.Sdk.Submissions.Exceptions;
using Defra.Livestock.Sdk.Submissions.Models;
using Defra.Livestock.Sdk.Submissions.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using CoreServiceUnavailableException = Defra.Livestock.Sdk.Core.Exceptions.ServiceUnavailableException;

/// <summary>
/// Checks the submission package is wired into the move host: the endpoints are mapped, call the registered service,
/// and the host maps the package's exceptions to status codes. The submission process itself is tested in the package.
/// </summary>
public sealed class SubmissionEndpointsTest
{
    private const string SubmissionId = "ABC-DEF-GHJ";

    [Theory]
    [InlineData("/off/submission")]
    [InlineData("/on/submission")]
    public async Task StartShouldReturnTheDraftUnderEachDirection(string prefix)
    {
        await using var factory = new SubmissionFactory();

        var response = await factory.CreateAuthenticatedClient().GetAsync($"{prefix}/12/345/6789/start", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        body.RootElement.GetProperty("submission-id").GetString().ShouldBe(SubmissionId);
    }

    [Fact]
    public async Task EachDirectionShouldUseItsOwnSubmissionService()
    {
        var offMovements = new FakeSubmissionService();
        var onMovements = new FakeSubmissionService();
        await using var factory = new SubmissionFactory(offMovements, onMovements);
        var client = factory.CreateAuthenticatedClient();

        (await client.GetAsync("/off/submission/12/345/6789/start", TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.OK);

        offMovements.LastUserKey.ShouldBe(TestAuthentication.HubTokenUserKey);
        onMovements.LastUserKey.ShouldBeNull();

        (await client.GetAsync("/on/submission/12/345/6789/start", TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.OK);

        onMovements.LastUserKey.ShouldBe(TestAuthentication.HubTokenUserKey);
    }

    [Theory]
    [InlineData("/off/submission", null, "GET", "start")]
    [InlineData("/off/submission", null, "POST", "ABC-DEF-GHJ")]
    [InlineData("/off/submission", "not-a-token", "GET", "start")]
    [InlineData("/off/submission", "not-a-token", "POST", "ABC-DEF-GHJ")]
    [InlineData("/on/submission", null, "GET", "start")]
    [InlineData("/on/submission", null, "POST", "ABC-DEF-GHJ")]
    [InlineData("/on/submission", "not-a-token", "GET", "start")]
    [InlineData("/on/submission", "not-a-token", "POST", "ABC-DEF-GHJ")]
    public async Task DirectionEndpointsShouldReturn401WithoutAReadableHubToken(string prefix, string? hubToken, string method, string route)
    {
        var service = new FakeSubmissionService();
        await using var factory = new SubmissionFactory(service, service);
        var client = factory.CreateAuthenticatedClient();
        client.DefaultRequestHeaders.Remove(HubTokenUserKey.HeaderName);
        if (hubToken is not null)
        {
            client.DefaultRequestHeaders.Add(HubTokenUserKey.HeaderName, hubToken);
        }

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), $"{prefix}/12/345/6789/{route}"), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        service.LastUserKey.ShouldBeNull();
    }

    [Theory]
    [InlineData("/off/submission")]
    [InlineData("/on/submission")]
    public async Task TheApiKeyShouldBeCheckedBeforeTheHubTokenUnderEachDirection(string prefix)
    {
        await using var factory = new SubmissionFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(RequestHeaderNames.CorrelationId, "corr-submission-test");
        client.DefaultRequestHeaders.Add(HubTokenUserKey.HeaderName, TestAuthentication.HubToken);

        var response = await client.GetAsync($"{prefix}/12/345/6789/start", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.ShouldNotBeEmpty();
    }

    [Theory]
    [InlineData("/off/submission")]
    [InlineData("/on/submission")]
    public async Task SubmitShouldReturn503UnderEachDirectionWhenTheCattleApiCannotTakeTheSubmission(string prefix)
    {
        var service = new FakeSubmissionService { SubmitFailure = new CoreServiceUnavailableException("The cattle API is temporarily unavailable, try again later.") };
        await using var factory = new SubmissionFactory(service, service);

        var response = await factory.CreateAuthenticatedClient().PostAsync($"{prefix}/12/345/6789/{SubmissionId}", null, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Theory]
    [InlineData("/off/submission")]
    [InlineData("/on/submission")]
    public async Task SubmitShouldReturn409UnderEachDirectionForASubmissionAlreadySubmitted(string prefix)
    {
        var service = new FakeSubmissionService { SubmitFailure = new SubmissionAlreadySubmittedException(SubmissionId) };
        await using var factory = new SubmissionFactory(service, service);

        var response = await factory.CreateAuthenticatedClient().PostAsync($"{prefix}/12/345/6789/{SubmissionId}", null, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("/off/submission")]
    [InlineData("/on/submission")]
    public async Task GetShouldReturn404UnderEachDirectionForAnUnknownSubmission(string prefix)
    {
        await using var factory = new SubmissionFactory();

        var response = await factory.CreateAuthenticatedClient().GetAsync($"{prefix}/12/345/6789/XXX-XXX-XXX", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task TheDefaultSubmissionRoutesShouldNotBeMapped()
    {
        await using var factory = new SubmissionFactory();

        var response = await factory.CreateAuthenticatedClient().GetAsync("/submission/22/002/0002/start", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task TheHostShouldRegisterATransferForEachDirectionAndNoDefaultTransfer()
    {
        await using var factory = new SubmissionFactory();
        using var scope = factory.Services.CreateScope();

        scope.ServiceProvider.GetRequiredKeyedService<ISubmissionTransfer>(SubmissionInstallations.OffMovement).ShouldBeOfType<OffMovementSubmissionTransfer>();
        scope.ServiceProvider.GetRequiredKeyedService<ISubmissionTransfer>(SubmissionInstallations.OnMovement).ShouldBeOfType<OnMovementSubmissionTransfer>();
        scope.ServiceProvider.GetService<ISubmissionTransfer>().ShouldBeNull();
        scope.ServiceProvider.GetRequiredService<ICattleMoveClient>().ShouldBeOfType<CattleHoldingRestClient>();
    }

    [Fact]
    public async Task EachDirectionShouldKeepItsOwnCollection()
    {
        await using var factory = new SubmissionFactory();

        var options = factory.Services.GetRequiredService<IOptionsMonitor<SubmissionOptions>>();
        options.Get("off-movement").CollectionName.ShouldBe("off-movement-submissions");
        options.Get("on-movement").CollectionName.ShouldBe("on-movement-submissions");
    }

    private sealed class SubmissionFactory(
        ISubmissionService? offMovements = null,
        ISubmissionService? onMovements = null) : ApiFactory
    {
        public HttpClient CreateAuthenticatedClient()
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Add(RequestHeaderNames.ApiKey, TestAuthentication.ApiKey);
            client.DefaultRequestHeaders.Add(RequestHeaderNames.CorrelationId, "corr-submission-test");
            client.DefaultRequestHeaders.Add(HubTokenUserKey.HeaderName, TestAuthentication.HubToken);
            return client;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting($"{ApiKeyAuthenticationOptions.SectionName}:Keys:0", TestAuthentication.ApiKey);
            builder.ConfigureServices(services =>
            {
                services.RemoveAllKeyed<ISubmissionService>(SubmissionInstallations.OffMovement);
                services.AddKeyedScoped<ISubmissionService>(SubmissionInstallations.OffMovement, (_, _) => offMovements ?? new FakeSubmissionService());
                services.RemoveAllKeyed<ISubmissionService>(SubmissionInstallations.OnMovement);
                services.AddKeyedScoped<ISubmissionService>(SubmissionInstallations.OnMovement, (_, _) => onMovements ?? new FakeSubmissionService());

                // The package's retention cleanup reads Mongo, which these tests do not run.
                services.RemoveAll<IHostedService>();
            });
        }
    }

    private sealed class FakeSubmissionService : ISubmissionService
    {
        public Exception? SubmitFailure { get; init; }

        public string? LastUserKey { get; private set; }

        public Task<SubmissionResponse> GetDraftAsync(string cph, string userKey, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<SubmissionResponse> ReplaceDraftAsync(string cph, string userKey, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<SubmissionResponse> StartAsync(
            string cph,
            string userKey,
            CancellationToken cancellationToken = default) =>
            StartAsync(cph, userKey, null, cancellationToken);

        public Task<SubmissionResponse> StartAsync(
            string cph,
            string userKey,
            string? key,
            CancellationToken cancellationToken)
        {
            LastUserKey = userKey;
            return Task.FromResult(new SubmissionResponse
            {
                SubmissionId = SubmissionId,
                AnimalCount = 0,
                Status = SubmissionStatus.Draft,
                CreatedDate = DateTimeOffset.UtcNow,
            });
        }

        public Task<SubmissionResponse> GetSubmissionAsync(
            string cph,
            string userKey,
            string submissionId,
            CancellationToken cancellationToken = default) =>
            throw new SubmissionNotFoundException(submissionId);

        public Task SubmitAsync(
            string cph,
            string userKey,
            string submissionId,
            CancellationToken cancellationToken = default) =>
            SubmitFailure is null ? Task.CompletedTask : Task.FromException(SubmitFailure);

        public Task<AnimalResponse> GetAnimalAsync(
            string cph,
            string userKey,
            string submissionId,
            string animalId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task UpsertAnimalAsync(
            string cph,
            string userKey,
            string submissionId,
            string animalId,
            AnimalRequest request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task UpsertPropertiesAsync(
            string cph,
            string userKey,
            string submissionId,
            SubmissionPropertiesRequest request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DeleteAnimalAsync(
            string cph,
            string userKey,
            string submissionId,
            string animalId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DeleteSubmissionAsync(
            string cph,
            string userKey,
            string submissionId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<SubmissionListResponse> ListAsync(
            string cph,
            string userKey,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
