// <copyright file="MoveDirections.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Models.Submission;

/// <summary>
/// The values of <see cref="MoveBundleRequest.Direction"/> the cattle API takes.
/// </summary>
public static class MoveDirections
{
    /// <summary>A move off the holding.</summary>
    public const string Off = "off";

    /// <summary>A move on to the holding.</summary>
    public const string On = "on";
}
