// <copyright file="CattleApiMoveAccepted.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.CattleApi.Dto;

/// <summary>
/// The cattle API's answer to an accepted move bundle.
/// </summary>
public sealed class CattleApiMoveAccepted
{
    public Guid Id { get; init; }

    public string? ClientReference { get; init; }

    public string? Status { get; init; }
}
