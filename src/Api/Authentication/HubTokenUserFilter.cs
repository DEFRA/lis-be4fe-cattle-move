// <copyright file="HubTokenUserFilter.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Authentication;

using Defra.Livestock.Be4Fe.Api.Utils.Logging;
using Defra.Livestock.Sdk.Submissions.Services;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Refuses a submission request with 401 unless it carries a readable hub token (<see cref="HubTokenUserKey.HeaderName"/>),
/// which the submissions package needs to tell whose drafts the request may see. The spoke forwards the token it has
/// already verified, so the token is only decoded here, never verified, and nothing from it is logged.
/// </summary>
public sealed partial class HubTokenUserFilter(ILogger<HubTokenUserFilter> logger) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        if (HubTokenUserKey.TryRead(httpContext, out _))
        {
            return await next(context);
        }

        var reason = httpContext.Request.Headers.ContainsKey(HubTokenUserKey.HeaderName) ? "unreadable" : "missing";
        LogHubTokenRejected(logger, reason, httpContext.Request.Method, LoggableRequestPath.For(httpContext));

        return TypedResults.Problem(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Unauthorized",
            Type = "https://httpstatuses.com/401",
            Detail = $"A readable {HubTokenUserKey.HeaderName} header is required.",
        });
    }

    [LoggerMessage(LogLevel.Warning, "Rejected submission request with {Reason} hub token for {Method} {Path}")]
    private static partial void LogHubTokenRejected(ILogger logger, string reason, string method, string path);
}
