// <copyright file="CorrelationIdMiddleware.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Middleware;

using Defra.Livestock.Be4Fe.Api.MetaData;
using Defra.Livestock.Be4Fe.Api.Middleware.Headers;
using Defra.Livestock.Be4Fe.Api.Utils.Logging;
using Serilog.Context;

/// <summary>
/// Requires a single valid x-cdp-request-id header on every endpoint not marked with <see cref="IgnoreCorrelationIdCheck"/>
/// (Correlation ID standard), rejecting the request with 400 otherwise. The normalised value replaces the request header, is stored in
/// <see cref="CorrelationIdContext"/>, added to every log line as <c>CorrelationId</c> and echoed on the response.
/// Must run after routing so the endpoint metadata is available, and before header propagation captures the header.
/// </summary>
public partial class CorrelationIdMiddleware(ILogger<CorrelationIdMiddleware> logger) : JsonErrorMiddleware
{
    public override async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        // check if this maps to an endpoint. If not, just call the next middleware.
        var endpoint = context.GetEndpoint();
        if (endpoint == null)
        {
            await next(context);
            return;
        }

        // check if the endpoint has the IgnoreCorrelationIdCheck metadata. If so, skip the correlation ID check.
        var ignoreCorrelationIdCheck = endpoint.Metadata.GetMetadata<IgnoreCorrelationIdCheck>() is not null;
        if (ignoreCorrelationIdCheck)
        {
            await next(context);
            return;
        }

        try
        {
            var correlationId = CorrelationIdValue.Normalise(context.Request.Headers[RequestHeaderNames.CorrelationId]);
            if (correlationId is null)
            {
                LogMissingCorrelationId(logger, context.Request.Method, LoggableRequestPath.For(context));
                await WriteJsonErrorAsync(
                    context,
                    statusCode: StatusCodes.Status400BadRequest,
                    code: "missing_header",
                    message: $"A single {RequestHeaderNames.CorrelationId} header is required.",
                    details: new { header = $"{RequestHeaderNames.CorrelationId}" });
                return;
            }

            if (!CorrelationIdValue.IsValid(correlationId))
            {
                LogInvalidCorrelationId(logger, context.Request.Method, LoggableRequestPath.For(context));
                await WriteJsonErrorAsync(
                    context,
                    statusCode: StatusCodes.Status400BadRequest,
                    code: "invalid_header",
                    message: $"The {RequestHeaderNames.CorrelationId} header must be printable ASCII of at most {CorrelationIdValue.MaxLength} characters.",
                    details: new { header = $"{RequestHeaderNames.CorrelationId}" });
                return;
            }

            // Everything that reads the header later, including header propagation, must see the same ID.
            context.Request.Headers[RequestHeaderNames.CorrelationId] = correlationId;
            CorrelationIdContext.Value = correlationId;
            context.Response.Headers[RequestHeaderNames.CorrelationId] = correlationId;

            using (LogContext.PushProperty("CorrelationId", correlationId))
            {
                await next(context);
            }
        }
        catch (Exception ex)
        {
            LogErrorInMiddleware(logger, nameof(CorrelationIdMiddleware), ex);
            throw;
        }
    }
}
