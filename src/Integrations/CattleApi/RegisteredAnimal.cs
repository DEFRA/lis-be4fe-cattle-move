// <copyright file="RegisteredAnimal.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.CattleApi;

/// <summary>
/// An animal the cattle API knows nationally, by its ear tag.
/// </summary>
public sealed class RegisteredAnimal
{
    /// <summary>
    /// Gets the ear tag as the cattle API holds it.
    /// </summary>
    public required string Eartag { get; init; }

    /// <summary>
    /// Gets a value indicating whether the cattle API records the animal's death.
    /// </summary>
    public required bool IsDead { get; init; }
}
