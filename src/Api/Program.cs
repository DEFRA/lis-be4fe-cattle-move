// <copyright file="Program.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api;

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Authentication;
using Defra.Livestock.Be4Fe.Api.Endpoints.Data;
using Defra.Livestock.Be4Fe.Api.Endpoints.Health;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.MetaData;
using Defra.Livestock.Be4Fe.Api.Middleware;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Api.Utils;
using Defra.Livestock.Be4Fe.Api.Utils.Logging;
using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Sdk.Storage.Mongo;
using Defra.Livestock.Sdk.Strategies;
using Defra.Livestock.Sdk.Strategies.Operations.Http.Rest.Client;
using Defra.Livestock.Sdk.Submissions;
using Defra.Livestock.Sdk.Submissions.Endpoints;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Serilog;

public class Program
{
    protected Program()
    {
    }

    public static async Task Main(string[] args)
    {
        var app = CreateWebApplication(args);
        await app.RunAsync();
    }

    [ExcludeFromCodeCoverage]
    private static WebApplication CreateWebApplication(string[] args)
    {
        // CreateBuilder already loads appsettings.json, appsettings.{Environment}.json, environment variables and the
        // command line, in that order.
        var builder = WebApplication.CreateBuilder(args);

        ConfigureBuilder(builder, builder.Configuration);

        var app = builder.Build();
        return SetupApplication(app);
    }

    [ExcludeFromCodeCoverage]
    private static void ConfigureBuilder(
        WebApplicationBuilder builder,
        IConfigurationRoot configuration)
    {
        // Configure logging to use the CDP Platform standards.
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddHealthChecks();
        builder.Host.UseSerilog(CdpLogging.Configuration);
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.AddStrategyFramework();
        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
            options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
        });

        var services = builder.Services;

        // Trust material must be loaded before anything creates outbound connections.
        services.LoadCustomTrustStoreFromEnvironment();

        services.AddValidation();

        // Calls from the cattle-move UI: an API key for now, AWS STS later (LREG-560).
        services.AddServiceToServiceAuthentication(configuration);

        // Require x-cdp-request-id on every submission (/off/submission, /on/submission) and /data endpoint
        // (Correlation ID standard) and propagate it downstream.
        services.AddTransient<CorrelationIdMiddleware>();
        ConfigureHeaderPropagation(services, configuration);
        ConfigureExternalDependencies(services, configuration);
        ConfigureMongo(services, configuration);
        ConfigureOpenApi(services);
    }

    [ExcludeFromCodeCoverage]
    private static void ConfigureHeaderPropagation(IServiceCollection services, IConfiguration configuration)
    {
        var traceHeader = configuration.GetValue<string>("TraceHeader");

        services.AddHeaderPropagation(options =>
        {
            if (!string.IsNullOrWhiteSpace(traceHeader))
            {
                options.Headers.Add(traceHeader);
            }
        });
    }

    [ExcludeFromCodeCoverage]
    private static void ConfigureExternalDependencies(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        // Cattle API options are validated when first used, so the service boots (and answers /health)
        // before the base URL and API key are configured.
        services.AddOptions<CattleApiOptions>()
            .Bind(configuration.GetRequiredSection(CattleApiOptions.SectionName));
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<CattleApiOptions>>().Value);

        // Strategies SDK REST client, registered before the factory so it carries header propagation
        // (x-cdp-request-id) to the cattle API.
        services.AddHttpClient<IRestHttpClient, RestHttpClient>().AddHeaderPropagation();
        services.AddRestStrategyFactory<CattleHoldingRestClient>();
        services.AddScoped<CattleHoldingRestClient>();
        services.AddScoped<ICattleHoldingClient>(provider => provider.GetRequiredService<CattleHoldingRestClient>());
        services.AddScoped<ICattleMoveClient>(provider => provider.GetRequiredService<CattleHoldingRestClient>());

        // BFF framework submissions. Off-movements and on-movements are separate installations: each keeps its own
        // collection (off-movement-submissions, on-movement-submissions) and its transfer sends its own direction, so
        // the direction is the route and is not held on the submission. The transfer posts the completed submission to
        // the cattle API's v1/moves endpoint; when the cattle API cannot take it, the submission stays a draft and the
        // caller gets a 503. Scoped because it uses the scoped cattle API client.
        services.AddNamedSubmissions<OffMovementSubmissionTransfer>(SubmissionInstallations.OffMovement);
        services.AddNamedSubmissions<OnMovementSubmissionTransfer>(SubmissionInstallations.OnMovement);

        // Drafts belong to the user named in the hub token the spoke forwards (x-lis-jwt-assertion). Requests without a
        // readable token are refused with 401 by RequireHubTokenUser, before the submission endpoints run.
        services.AddHubTokenSubmissionUserKey();

        // Reference data for the UI: the animals on a holding, from the cattle API's cattle-on-holding search.
        services.AddScoped<IDataService, DataService>();
    }

    [ExcludeFromCodeCoverage]
    private static void ConfigureMongo(IServiceCollection services, IConfiguration configuration)
    {
        services.AddMongoDatabase(configuration);
        services.AddSingleton(provider => provider.GetRequiredService<IMongoDbClientFactory>().GetDatabase());
    }

    [ExcludeFromCodeCoverage]
    private static void ConfigureOpenApi(IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Cattle Move API",
                    Version = "v1",
                    Description = "BE4FE API surface for the cattle-move Node application: the BFF framework endpoints for move submissions and the reference data the UI's forms read.",
                };

                return Task.CompletedTask;
            });
            options.AddApiKeySecurity();
            options.AddCorrelationIdHeader();
        });
    }

    [ExcludeFromCodeCoverage]
    private static WebApplication SetupApplication(WebApplication app)
    {
        app.UseCdpRequestLogging();
        app.UseHeaderPropagation();
        app.UseExceptionHandler();
        app.UseRouting();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapOpenApi("/openapi/{documentName}.json").WithMetadata(new IgnoreCorrelationIdCheck());
        app.MapScalarApiReference().WithMetadata(new IgnoreCorrelationIdCheck());
        app.MapGet("/openapi", () => Results.Redirect("/openapi/v1.json"))
            .ExcludeFromDescription()
            .WithMetadata(new IgnoreCorrelationIdCheck());

        // Every submission (/off/submission, /on/submission) and /data endpoint requires AuthPolicies.ServiceToService
        // and x-cdp-request-id, and every submission endpoint a readable hub token; health and OpenAPI stay anonymous
        // and need no correlation header.
        app.UseHealthEndpoints();
        app.MapNamedSubmissionEndpoints(SubmissionInstallations.OffMovement, SubmissionInstallations.OffMovementRoutePrefix)
            .RequireServiceToServiceAuthorization()
            .RequireHubTokenUser();
        app.MapNamedSubmissionEndpoints(SubmissionInstallations.OnMovement, SubmissionInstallations.OnMovementRoutePrefix)
            .RequireServiceToServiceAuthorization()
            .RequireHubTokenUser();
        app.UseDataEndpoints();

        return app;
    }
}
