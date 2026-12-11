// <copyright file="MoveBundleRequest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Models.Submission;

/// <summary>
/// Represents the request payload for submitting a cattle registration bundle.
/// </summary>
public class MoveBundleRequest
{
    /// <summary>
    /// Gets or sets the client reference identifier for the registration bundle.
    /// </summary>
    public required string ClientReference { get; set; }

    /// <summary>
    /// Gets or sets the holding information where the animals are being registered.
    /// </summary>
    public required HoldingRequest Holding { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the user or system submitting the bundle.
    /// </summary>
    public required string SubmittedBy { get; set; }

    /// <summary>
    /// Gets or sets the list of animal move included in the bundle.
    /// </summary>
    public List<AnimalMoveRequest> Animals { get; set; } = [];

    /// <summary>
    /// Gets or sets the direction of the move.
    /// </summary>
    public required string Direction { get; set; }
}
