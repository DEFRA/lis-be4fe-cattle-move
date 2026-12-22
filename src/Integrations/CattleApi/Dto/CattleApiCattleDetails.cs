// <copyright file="CattleApiCattleDetails.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.CattleApi.Dto;

using System.Text.Json.Nodes;

/// <summary>
/// The parts of the cattle API's <c>GET v1/cattle/{earTag}</c> answer the BE4FE reads: the animal's ear tag, and
/// where it died, which is null while it is alive.
/// </summary>
public sealed record CattleApiCattleDetails(
    string? EarTag,
    JsonNode? DeathLocation);
