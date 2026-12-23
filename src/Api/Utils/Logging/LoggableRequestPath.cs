// <copyright file="LoggableRequestPath.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Utils.Logging;

using Microsoft.AspNetCore.Diagnostics;

/// <summary>
/// The request path to write to the logs. The raw path carries identifiers, such as the CPH, submission id and ear tag in
/// <c>/off/submission/{county}/{parish}/{holding}/{submissionId}/{animalId}</c>, so the route template of the matched
/// endpoint is logged instead.
/// </summary>
public static class LoggableRequestPath
{
    /// <summary>The value logged when the request matched no route, as its raw path could still carry personal data.</summary>
    public const string UnmatchedRoute = "(unmatched route)";

    /// <summary>
    /// Returns the route template of the endpoint that matched the request, for example <c>/on/submission/{county}/{parish}/{holding}/{submissionId}/{animalId}</c>.
    /// </summary>
    /// <param name="context">The HTTP context of the request.</param>
    /// <returns>The route template, or <see cref="UnmatchedRoute"/> when no route matched.</returns>
    public static string For(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // The exception handler middleware clears the endpoint before its handlers run, but keeps it on the feature.
        var endpoint = context.GetEndpoint() ?? context.Features.Get<IExceptionHandlerFeature>()?.Endpoint;

        return endpoint is RouteEndpoint { RoutePattern.RawText: { Length: > 0 } template }
            ? template
            : UnmatchedRoute;
    }
}
