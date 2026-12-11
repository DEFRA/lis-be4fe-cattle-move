// <copyright file="AnimalMoveRequest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Models.Submission;

/// <summary>
/// Represents the request payload for moving an individual animal within a cattle move bundle.
/// </summary>
public class AnimalMoveRequest
{
    /// <summary>
    /// Gets or sets the unique ear tag identifier of the animal.
    /// </summary>
    public required string EarTag { get; set; }

    /// <summary>
    /// Gets or sets the date of the move.
    /// </summary>
    public required DateOnly DateOfMove { get; set; }
}
