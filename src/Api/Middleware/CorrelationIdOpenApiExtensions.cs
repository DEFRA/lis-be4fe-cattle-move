// <copyright file="CorrelationIdOpenApiExtensions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Middleware;

using System.Text.Json.Nodes;
using Defra.Livestock.Be4Fe.Api.MetaData;
using Defra.Livestock.Be4Fe.Api.Middleware.Headers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

/// <summary>
/// Describes the x-cdp-request-id header in the OpenAPI document so clients such as Scalar send it.
/// </summary>
public static class CorrelationIdOpenApiExtensions
{
    /// <summary>
    /// Declares the required x-cdp-request-id header on every operation that <see cref="CorrelationIdMiddleware"/>
    /// enforces, with an example value so Scalar pre-fills it.
    /// </summary>
    /// <param name="options">The OpenAPI options.</param>
    /// <returns>The supplied options.</returns>
    public static OpenApiOptions AddCorrelationIdHeader(this OpenApiOptions options)
    {
        options.AddOperationTransformer((operation, context, _) =>
        {
            var ignored = context.Description.ActionDescriptor.EndpointMetadata
                .OfType<IgnoreCorrelationIdCheck>()
                .Any();
            if (ignored)
            {
                return Task.CompletedTask;
            }

            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = RequestHeaderNames.CorrelationId,
                In = ParameterLocation.Header,
                Required = true,
                Description = "Correlation ID (CDP standard). Echoed on the response and propagated downstream.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" },
                Example = JsonValue.Create(Guid.NewGuid().ToString()),
            });

            return Task.CompletedTask;
        });

        return options;
    }
}
