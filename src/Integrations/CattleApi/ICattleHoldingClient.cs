// <copyright file="ICattleHoldingClient.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.CattleApi;

using Defra.Livestock.Be4Fe.Models.Lookups.Models;

/// <summary>
/// Cattle-on-holding lookups passed through to the cattle API. Every member throws
/// <see cref="ServiceUnavailableException"/> when the cattle API cannot be reached (connection refused, DNS failure or
/// timeout) or answers 429, 502, 503 or 504, so callers can retry.
/// </summary>
public interface ICattleHoldingClient
{
    /// <exception cref="CphValidationException">The CPH is not three segments, or the cattle API rejected it.</exception>
    /// <exception cref="HoldingNotFoundException">The cattle API does not know the holding.</exception>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task<IReadOnlyCollection<CattleSummary>> SearchCattleAsync(string cph, CattleSearchQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds an animal nationally, on any holding, by its ear tag.
    /// </summary>
    /// <param name="earTag">The ear tag, however it is spaced or cased: the cattle API normalises it.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The animal, or null when the cattle API knows no animal with that ear tag.</returns>
    Task<RegisteredAnimal?> FindAnimalAsync(string earTag, CancellationToken cancellationToken = default);
}
