// <copyright file="DataAnimalEndpoints.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Endpoints.Data;

using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Models.Data;
using Defra.Livestock.Be4Fe.Models.Route;

/// <summary>
/// Reference data the cattle-register UI reads to populate its forms, under the <c>/data</c> root.
/// </summary>
public static class DataAnimalEndpoints
{
    public static IEndpointRouteBuilder UseDataAnimalEndpoints(this IEndpointRouteBuilder app, RouteGroupBuilder group)
    {
        group.MapPost("/animals/registered", FindRegisteredEarTags)
            .WithName(OpenApiMetadata.FindRegisteredEarTags.Name)
            .WithSummary(OpenApiMetadata.FindRegisteredEarTags.Summary)
            .WithDescription(OpenApiMetadata.FindRegisteredEarTags.Description)
            .Accepts<RegisteredEarTagsRequest>("application/json")
            .Produces<RegisteredEarTagsResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("/{county}/{parish}/{holding}/animals", GetAnimals)
            .WithName(OpenApiMetadata.GetAnimals.Name)
            .WithSummary(OpenApiMetadata.GetAnimals.Summary)
            .WithDescription(OpenApiMetadata.GetAnimals.Description)
            .Produces<HoldingAnimalsResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("/{county}/{parish}/{holding}/animals/{animalId}", GetAnimal)
            .WithName(OpenApiMetadata.GetAnimal.Name)
            .WithSummary(OpenApiMetadata.GetAnimal.Summary)
            .WithDescription(OpenApiMetadata.GetAnimal.Description)
            .Produces<Animal>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<IResult> GetAnimals(
        [AsParameters] CphRoute cph,
        IDataService dataService,
        CancellationToken cancellationToken)
    {
        return TypedResults.Ok(await dataService.GetAnimalsAsync(
            cph.ToString(),
            cancellationToken));
    }

    private static async Task<IResult> GetAnimal(
        [AsParameters] CphRoute cph,
        string animalId,
        IDataService dataService,
        CancellationToken cancellationToken)
    {
        return TypedResults.Ok(await dataService.GetAnimalAsync(
            cph.ToString(),
            animalId,
            cancellationToken));
    }

    private static async Task<IResult> FindRegisteredEarTags(
        RegisteredEarTagsRequest request,
        IDataService dataService,
        CancellationToken cancellationToken)
    {
        return TypedResults.Ok(await dataService.FindRegisteredEarTagsAsync(
            request.Eartags,
            cancellationToken));
    }
}
