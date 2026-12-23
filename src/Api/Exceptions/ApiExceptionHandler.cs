// <copyright file="ApiExceptionHandler.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Exceptions;

using Defra.Livestock.Be4Fe.Api.Middleware;
using Defra.Livestock.Be4Fe.Api.Middleware.Headers;
using Defra.Livestock.Be4Fe.Api.Utils.Logging;
using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Defra.Livestock.Sdk.Submissions.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Serilog.Context;
using CattleApiUnavailableException = Defra.Livestock.Be4Fe.CattleApi.ServiceUnavailableException;
using CoreServiceUnavailableException = Defra.Livestock.Sdk.Core.Exceptions.ServiceUnavailableException;

public sealed partial class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    private const string UnexpectedErrorDetail = "An unexpected error occurred.";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, type) = exception switch
        {
            NotFoundException or HoldingNotFoundException
                => (StatusCodes.Status404NotFound, "Not Found", "https://httpstatuses.com/404"),
            ConflictException or SubmissionConflictException => (StatusCodes.Status409Conflict, "Conflict", "https://httpstatuses.com/409"),

            // A body that cannot be bound. ASP.NET throws this rather than answering 400 itself in Development.
            BadHttpRequestException or BusinessRuleException => (StatusCodes.Status400BadRequest, "Bad Request", "https://httpstatuses.com/400"),

            // Only validation failures are the caller's fault. Any other ArgumentException, such as one from the framework
            // or the MongoDB driver, is a fault in this service and stays a 500.
            CphValidationException or MoveBundleRejectedException => (StatusCodes.Status400BadRequest, "Bad Request", "https://httpstatuses.com/400"),
            ArgumentException when IsSubmissionValidationException(exception) => (StatusCodes.Status400BadRequest, "Bad Request", "https://httpstatuses.com/400"),
            UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "Forbidden", "https://httpstatuses.com/403"),
            CoreServiceUnavailableException or CattleApiUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Service Unavailable", "https://httpstatuses.com/503"),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", "https://httpstatuses.com/500"),
        };

        // Put useful values into the Serilog LogContext (works with Enrich.FromLogContext()). The correlation
        // middleware's scope has already unwound here, so the ID is read from the header it enforced. Endpoints it skips
        // can still carry an invalid value, which must not be echoed: Kestrel throws on it.
        var correlationId = CorrelationIdValue.GetValidOrDefault(httpContext.Request.Headers[RequestHeaderNames.CorrelationId]) ?? string.Empty;

        // The route template, not the raw path: the path can carry identifiers, such as the CPH, submission id and ear tag.
        var path = LoggableRequestPath.For(httpContext);
        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("TraceId", httpContext.TraceIdentifier))
        using (LogContext.PushProperty("Path", path))
        using (LogContext.PushProperty("StatusCode", statusCode))
        {
            if (statusCode >= 500)
            {
                LogUnhandledExceptionWhileProcessingRequestMethodPath(httpContext.Request.Method, path, exception);
            }
            else
            {
                LogRequestFailedWithStatusCodeTitleForMethodPath(statusCode, title, httpContext.Request.Method, path, exception);
            }
        }

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Type = type,

            // The message of an unexpected exception can name hosts or settings, so it is only logged.
            Detail = statusCode == StatusCodes.Status500InternalServerError ? UnexpectedErrorDetail : exception.Message,
            Instance = httpContext.Request.Path,
            Extensions =
            {
                ["traceId"] = httpContext.TraceIdentifier,
                ["correlationId"] = correlationId,
            },
        };

        httpContext.Response.StatusCode = statusCode;

        // The exception handler clears response headers, so echo the correlation ID again.
        if (!string.IsNullOrEmpty(correlationId))
        {
            httpContext.Response.Headers[RequestHeaderNames.CorrelationId] = correlationId;
        }

        await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);

        return true; // exception handled
    }

    // The submissions SDK's validation exceptions share no base class other than ArgumentException.
    private static bool IsSubmissionValidationException(Exception exception) =>
        exception.GetType().Assembly == typeof(InvalidCphException).Assembly;
}
