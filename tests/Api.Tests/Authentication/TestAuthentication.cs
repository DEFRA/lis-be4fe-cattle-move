// <copyright file="TestAuthentication.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Authentication;

using Defra.Livestock.Be4Fe.Api.Authentication;
using Defra.Livestock.Be4Fe.Api.Middleware.Headers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Wires the service-to-service API key scheme into the minimal test hosts the endpoint tests build.
/// </summary>
internal static class TestAuthentication
{
    public const string ApiKey = "test-api-key";

    /// <summary>
    /// An unsigned hub token for iss <c>test-hub</c> and sub <c>test-user</c>. The API only decodes the token the spoke
    /// forwards, so no signature is needed.
    /// </summary>
    public const string HubToken = "eyJhbGciOiJub25lIiwidHlwIjoiSldUIn0.eyJpc3MiOiJ0ZXN0LWh1YiIsInN1YiI6InRlc3QtdXNlciJ9.sig";

    /// <summary>
    /// The user key the submissions package derives from <see cref="HubToken"/>: base64url SHA-256 of <c>test-hub:test-user</c>.
    /// </summary>
    public const string HubTokenUserKey = "Vfh6vLLV00ooxkIoVaRdqyGzCm7yWx7-d3TsnJNhEdY";

    public static IServiceCollection AddTestServiceToServiceAuthentication(this IServiceCollection services, params string[] keys)
    {
        var settings = (keys.Length == 0 ? [ApiKey] : keys)
            .Select((key, index) => new KeyValuePair<string, string?>($"{ApiKeyAuthenticationOptions.SectionName}:Keys:{index}", key));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        services.AddLogging();
        services.AddProblemDetails();
        return services.AddServiceToServiceAuthentication(configuration);
    }

    public static WebApplication UseTestServiceToServiceAuthentication(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    public static HttpClient GetAuthenticatedTestClient(this WebApplication app)
    {
        var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add(RequestHeaderNames.ApiKey, ApiKey);
        client.DefaultRequestHeaders.Add(Sdk.Submissions.Services.HubTokenUserKey.HeaderName, HubToken);
        return client;
    }
}
