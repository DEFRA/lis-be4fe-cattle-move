// <copyright file="CattleHoldingRestClient.logger.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.CattleApi;

using Microsoft.Extensions.Logging;

public partial class CattleHoldingRestClient
{
    [LoggerMessage(LogLevel.Information, "Retrieved {Count} cattle from the cattle API. Cph: {Cph}, Filtered: {Filtered}")]
    partial void LogRetrievedCattleForHolding(int count, string cph, bool filtered);

    [LoggerMessage(LogLevel.Warning, "The cattle API does not know the holding. Cph: {Cph}")]
    partial void LogHoldingNotFound(string cph);

    [LoggerMessage(LogLevel.Warning, "The cattle API could not be reached. Action: {Action}")]
    partial void LogCattleApiUnreachable(string action, Exception exception);

    [LoggerMessage(LogLevel.Warning, "The cattle API reported that it is temporarily unavailable. Action: {Action}")]
    partial void LogCattleApiUnavailable(string action, Exception exception);

    [LoggerMessage(LogLevel.Information, "The cattle API accepted the move bundle. BundleId: {BundleId}, ClientReference: {ClientReference}, Animals: {AnimalCount}")]
    partial void LogMoveBundleAccepted(Guid bundleId, string clientReference, int animalCount);

    [LoggerMessage(LogLevel.Warning, "The cattle API rejected the move bundle. ClientReference: {ClientReference}")]
    partial void LogMoveBundleRejected(string clientReference, Exception exception);
}
