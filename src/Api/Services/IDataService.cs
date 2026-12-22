// <copyright file="IDataService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.Models.Data;

/// <summary>
/// Reference data the cattle-register UI reads to populate its forms.
/// </summary>
public interface IDataService
{
    /// <summary>
    /// Gets the animals on the holding.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="Defra.Livestock.Be4Fe.CattleApi.CphValidationException">The CPH is missing or invalid.</exception>
    /// <returns>The animals on the holding.</returns>
    Task<HoldingAnimalsResponse> GetAnimalsAsync(string cph, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the animal on the holding whose eartag matches the animal id.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="animalId">The animal's eartag.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="Defra.Livestock.Be4Fe.CattleApi.CphValidationException">The CPH is missing or invalid.</exception>
    /// <exception cref="Defra.Livestock.Sdk.Core.Exceptions.NotFoundException">No animal on the holding has that eartag.</exception>
    /// <returns>The animal.</returns>
    Task<Animal> GetAnimalAsync(string cph, string animalId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The national existence check: which of the ear tags are a live animal on any holding, in one call for the whole list.
    /// </summary>
    /// <param name="eartags">The ear tags, however they are spaced or cased.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="Defra.Livestock.Sdk.Strategies.Exceptions.BusinessRuleException">No list, or more than <see cref="DataService.MaxRegisteredEarTags"/> ear tags.</exception>
    /// <returns>Those that are, in capitals with no spaces, each once, in the order given.</returns>
    Task<RegisteredEarTagsResponse> FindRegisteredEarTagsAsync(IReadOnlyList<string>? eartags, CancellationToken cancellationToken = default);
}
