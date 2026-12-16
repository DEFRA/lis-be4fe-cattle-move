// <copyright file="OpenApiMetadata.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Endpoints.Data;

public static class OpenApiMetadata
{
    public const string Tag = nameof(RouteNames.Data);

    public static class GetAnimal
    {
        public const string Name = "GetAnimal";
        public const string Summary = "Gets an animal on a CPH by its eartag.";
        public const string Description = "Returns the animal on the holding whose eartag matches the animalId route parameter, sourced from the cattle API. The CPH is supplied as county, parish and holding route segments. 400 when the CPH is invalid, 404 when the holding is unknown or no animal on it has that eartag, 503 when the cattle API is unavailable.";
    }

    public static class GetAnimals
    {
        public const string Name = "GetAnimals";
        public const string Summary = "Gets the animals on a CPH.";
        public const string Description = "Returns the animals on the holding, sourced from the cattle API. The CPH is supplied as county, parish and holding route segments. 400 when the CPH is invalid, 404 when the holding is unknown, 503 when the cattle API is unavailable.";
    }

    public static class FindRegisteredEarTags
    {
        public const string Name = "FindRegisteredEarTags";
        public const string Summary = "Finds which ear tags are a live animal on any holding.";
        public const string Description = "The national existence check: takes a list of ear tags, however they are spaced or cased, and returns those the cattle API knows as a live animal on any holding, in capitals with no spaces, each once, in the order given. 400 when the list is missing or longer than 500, 503 when the cattle API is unavailable.";
    }
}
