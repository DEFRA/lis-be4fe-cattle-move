// <copyright file="RequestPathLoggingTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Logging;

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;
using Defra.Livestock.Be4Fe.Api.Authentication;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Middleware;
using Defra.Livestock.Be4Fe.Api.Middleware.Headers;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Api.Tests.Authentication;
using Defra.Livestock.Be4Fe.Api.Utils.Logging;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Submissions;
using Defra.Livestock.Sdk.Submissions.Endpoints;
using Defra.Livestock.Sdk.Submissions.Models;
using Defra.Livestock.Sdk.Submissions.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Core;
using Serilog.Events;

/// <summary>
/// Runs the submission endpoints through the logging pipeline from <c>Program</c> and checks that request paths are
/// logged as route templates, so identifiers in a path never reach the logs.
/// </summary>
[SuppressMessage("SonarCloud", "S1172",  Justification = "interface implementation.")]
[SuppressMessage("SonarCloud", "S1144",  Justification = "interface implementation.")]
[SuppressMessage("SonarCloud", "S2325",  Justification = "interface implementation.")]
public class RequestPathLoggingTests
{
    private const string PathIdentifier = "5e0c8f8a-4b1d-4c7e-9a3f-6d2b8e1f0a47";
    private const string PathCph = "98/765/4321";
    private const string PathAnimalId = "UK987654300017";
    private const string CorrelationId = "corr-path";

    private readonly CapturingSink sink = new();

    [Theory]
    [InlineData("/off/submission")]
    [InlineData("/on/submission")]
    public async Task GetAnimal_LogsTheRouteTemplate(string prefix)
    {
        await using var app = await StartAppAsync();

        var response = await AuthenticatedClient(app).GetAsync($"{prefix}/98/765/4321/{PathIdentifier}/{PathAnimalId}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AssertRequestLoggedWithRouteTemplate("GET", $"{prefix}/{{county}}/{{parish}}/{{holding}}/{{submissionId}}/{{animalId}}");
        AssertNoEventContainsThePathIdentifier();
    }

    [Theory]
    [InlineData("/off/submission")]
    [InlineData("/on/submission")]
    public async Task GetAnimal_LogsNoRawPath_WhenTheRequestFails(string prefix)
    {
        await using var app = await StartAppAsync();

        var response = await AuthenticatedClient(app).GetAsync($"{prefix}/98/765/4321/{PathIdentifier}/unknown", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        AssertRequestLoggedWithRouteTemplate("GET", $"{prefix}/{{county}}/{{parish}}/{{holding}}/{{submissionId}}/{{animalId}}");
        AssertNoEventContainsThePathIdentifier();
    }

    [Theory]
    [InlineData("/off/submission")]
    [InlineData("/on/submission")]
    public async Task GetAnimal_LogsNoRawPath_WhenTheCorrelationIdIsMissing(string prefix)
    {
        await using var app = await StartAppAsync();

        var response = await app.GetAuthenticatedTestClient().GetAsync($"{prefix}/98/765/4321/{PathIdentifier}/{PathAnimalId}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        sink.Events.ShouldContain(e => e.MessageTemplate.Text.Contains(RequestHeaderNames.CorrelationId, StringComparison.Ordinal));
        AssertNoEventContainsThePathIdentifier();
    }

    [Theory]
    [InlineData("/off/submission")]
    [InlineData("/on/submission")]
    public async Task GetAnimal_LogsNoRawPath_WhenTheApiKeyIsMissing(string prefix)
    {
        await using var app = await StartAppAsync();
        var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add(RequestHeaderNames.CorrelationId, CorrelationId);

        var response = await client.GetAsync($"{prefix}/98/765/4321/{PathIdentifier}/{PathAnimalId}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        sink.Events.ShouldContain(e => e.MessageTemplate.Text.Contains("API key", StringComparison.Ordinal));
        AssertNoEventContainsThePathIdentifier();
    }

    [Fact]
    public async Task UnmatchedRoute_LogsNoRawPath()
    {
        await using var app = await StartAppAsync();

        var response = await AuthenticatedClient(app).GetAsync($"/unknown/{PathIdentifier}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        AssertRequestLoggedWithRouteTemplate("GET", LoggableRequestPath.UnmatchedRoute);
        AssertNoEventContainsThePathIdentifier();
    }

    private static HttpClient AuthenticatedClient(WebApplication app)
    {
        var client = app.GetAuthenticatedTestClient();
        client.DefaultRequestHeaders.Add(RequestHeaderNames.CorrelationId, CorrelationId);
        return client;
    }

    private static string Describe(LogEvent logEvent)
    {
        var text = new StringBuilder(logEvent.RenderMessage());
        foreach (var property in logEvent.Properties)
        {
            text.Append(' ').Append(property.Key).Append('=').Append(property.Value);
        }

        return text.Append(' ').Append(logEvent.Exception).ToString();
    }

    private void AssertRequestLoggedWithRouteTemplate(string method, string template)
    {
        var request = sink.Events.Where(e => e.Properties.ContainsKey("Elapsed")).ShouldHaveSingleItem();
        ((ScalarValue)request.Properties["RequestMethod"]).Value.ShouldBe(method);
        ((ScalarValue)request.Properties["RequestPath"]).Value.ShouldBe(template);
    }

    private void AssertNoEventContainsThePathIdentifier()
    {
        sink.Events.ShouldNotBeEmpty();
        sink.Events.ShouldAllBe(e => !Describe(e).Contains(PathIdentifier, StringComparison.OrdinalIgnoreCase));
        sink.Events.ShouldAllBe(e => !Describe(e).Contains(PathCph, StringComparison.Ordinal));
        sink.Events.ShouldAllBe(e => !Describe(e).Contains(PathAnimalId, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<WebApplication> StartAppAsync()
    {
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseTestServer();

        // Information and above, as in production, but without the overrides from appsettings, and everything from
        // this service. The overrides CdpLogging enforces in code still apply. The static Log.Logger is left alone, as
        // tests running in parallel would otherwise write to each other's sinks.
        builder.Services.AddHttpContextAccessor();
        builder.Host.UseSerilog(
            (context, services, configuration) =>
            {
                CdpLogging.Configuration(context, services, configuration);
                configuration.MinimumLevel.Information()
                    .MinimumLevel.Override("Defra", LogEventLevel.Verbose)
                    .WriteTo.Sink(sink);
            },
            preserveStaticLogger: true);

        builder.Services.AddRouting();
        builder.Services.AddTestServiceToServiceAuthentication();
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.AddTransient<CorrelationIdMiddleware>();
        builder.Services.AddKeyedSingleton<ISubmissionService, StubSubmissionService>(SubmissionInstallations.OffMovement);
        builder.Services.AddKeyedSingleton<ISubmissionService, StubSubmissionService>(SubmissionInstallations.OnMovement);
        builder.Services.AddHubTokenSubmissionUserKey();

        var app = builder.Build();
        app.UseCdpRequestLogging();
        app.UseExceptionHandler();
        app.UseRouting();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseTestServiceToServiceAuthentication();
        app.MapNamedSubmissionEndpoints(SubmissionInstallations.OffMovement, SubmissionInstallations.OffMovementRoutePrefix)
            .RequireServiceToServiceAuthorization()
            .RequireHubTokenUser();
        app.MapNamedSubmissionEndpoints(SubmissionInstallations.OnMovement, SubmissionInstallations.OnMovementRoutePrefix)
            .RequireServiceToServiceAuthorization()
            .RequireHubTokenUser();
        await app.StartAsync(TestContext.Current.CancellationToken);
        return app;
    }

    private sealed class StubSubmissionService
        : ISubmissionService
    {
        public Task<SubmissionResponse> GetDraftAsync(string cph, string userKey, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<SubmissionResponse> ReplaceDraftAsync(string cph, string userKey, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AnimalResponse> GetAnimalAsync(
            string cph,
            string userKey,
            string submissionId,
            string animalId,
            CancellationToken cancellationToken = default)
        {
            if (animalId == "unknown")
            {
                throw new NotFoundException("The animal was not found.");
            }

            return Task.FromResult(new AnimalResponse
            {
                AnimalId = animalId,
                Status = ItemStatus.Draft,
                Data = [],
            });
        }

        public Task<SubmissionResponse> GetSubmissionAsync(
            string cph,
            string userKey,
            string submissionId,
            CancellationToken cancellationToken = default) =>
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
            CancellationToken cancellationToken) =>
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

        public Task SubmitAsync(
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

    private sealed class CapturingSink : ILogEventSink
    {
        private readonly ConcurrentQueue<LogEvent> events = new();

        public IReadOnlyCollection<LogEvent> Events => events;

        public void Emit(LogEvent logEvent) => events.Enqueue(logEvent);
    }
}
