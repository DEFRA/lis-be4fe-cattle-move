// <copyright file="DataService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using System.Collections.Concurrent;
using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Be4Fe.Models.Data;
using Defra.Livestock.Be4Fe.Models.Lookups.Models;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Strategies.Exceptions;

/// <inheritdoc />
public sealed partial class DataService(
    ICattleHoldingClient cattleHoldingClient,
    ILogger<DataService> logger)
    : IDataService
{
    /// <summary>
    /// The most ear tags one national lookup takes.
    /// </summary>
    public const int MaxRegisteredEarTags = 500;

    // The cattle API has no batch lookup, so each ear tag is one call; this many run at once.
    private const int MaxConcurrentLookups = 8;

    public async Task<Animal> GetAnimalAsync(
        string cph,
        string animalId,
        CancellationToken cancellationToken = default)
    {
        var holdingAnimals = await GetAnimalsByQueryAsync(cph, new CattleSearchQuery(Eartag: animalId), cancellationToken);
        var key = CompareKey(animalId);

        return holdingAnimals.Animals.FirstOrDefault(animal => CompareKey(animal.EarTag) == key)

            // The exception is logged, so the message leaves out the eartag.
            ?? throw new NotFoundException($"The animal was not found on holding '{holdingAnimals.Cph}'.");
    }

    public async Task<RegisteredEarTagsResponse> FindRegisteredEarTagsAsync(
        IReadOnlyList<string>? eartags,
        CancellationToken cancellationToken = default)
    {
        if (eartags is null)
        {
            throw new BusinessRuleException("The ear tags to look up are required.");
        }

        if (eartags.Count > MaxRegisteredEarTags)
        {
            throw new BusinessRuleException($"At most {MaxRegisteredEarTags} ear tags can be looked up at once.");
        }

        var keys = eartags
            .Where(eartag => !string.IsNullOrWhiteSpace(eartag))
            .Select(CompareKey)
            .Distinct()
            .ToList();
        var registered = new ConcurrentDictionary<string, bool>();

        await Parallel.ForEachAsync(
            keys,
            new ParallelOptions { MaxDegreeOfParallelism = MaxConcurrentLookups, CancellationToken = cancellationToken },
            async (key, token) =>
            {
                var animal = await cattleHoldingClient.FindAnimalAsync(key, token);
                registered[key] = animal is { IsDead: false };
            });

        var found = keys.Where(key => registered.GetValueOrDefault(key)).ToList();

        LogFoundRegisteredEarTags(found.Count, keys.Count);

        return new RegisteredEarTagsResponse { Eartags = found };
    }

    public Task<HoldingAnimalsResponse> GetAnimalsAsync(
        string cph,
        CancellationToken cancellationToken = default) =>
        GetAnimalsByQueryAsync(cph, new CattleSearchQuery(), cancellationToken);

    private static string CompareKey(string eartag) =>
        string.Concat(eartag.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();

    private static Animal ToParentAnimal(CattleSummary cattle) => new()
    {
        EarTag = cattle.Eartag,
        Breed = cattle.BreedName ?? (string.IsNullOrWhiteSpace(cattle.Breed) ? null : cattle.Breed),
        BreedCode = cattle.BreedCode,
        DateOfBirth = cattle.DateOfBirth,
        Sex = string.IsNullOrWhiteSpace(cattle.Sex) ? null : cattle.Sex,
    };

    private async Task<HoldingAnimalsResponse> GetAnimalsByQueryAsync(
        string cph,
        CattleSearchQuery query,
        CancellationToken cancellationToken)
    {
        var normalisedCph = CphQueryParameter.Normalise(cph);
        var cattle = await cattleHoldingClient.SearchCattleAsync(
            normalisedCph,
            query,
            cancellationToken);

        var animals = cattle
            .Select(ToParentAnimal)
            .ToList();

        LogRetrievedAnimals(animals.Count, !query.IsEmpty, normalisedCph);

        return new HoldingAnimalsResponse
        {
            Cph = normalisedCph,
            Animals = animals,
        };
    }
}
