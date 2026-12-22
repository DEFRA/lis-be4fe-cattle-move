// <copyright file="DataService.logger.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

public partial class DataService
{
    [LoggerMessage(LogLevel.Information, "Retrieved {Count} animals. Filtered: {Filtered}, Cph: {Cph}")]
    partial void LogRetrievedAnimals(int count, bool filtered, string cph);

    [LoggerMessage(LogLevel.Information, "Found {Registered} of {Count} ear tags registered nationally.")]
    partial void LogFoundRegisteredEarTags(int registered, int count);
}
