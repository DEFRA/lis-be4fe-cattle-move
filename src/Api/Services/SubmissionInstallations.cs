// <copyright file="SubmissionInstallations.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

/// <summary>
/// The named submissions installations: one per movement direction, each with its own collection (name-submissions),
/// transfer and clean-up.
/// </summary>
public static class SubmissionInstallations
{
    /// <summary>The installation for off-movements.</summary>
    public const string OffMovement = "off-movement";

    /// <summary>The installation for on-movements.</summary>
    public const string OnMovement = "on-movement";

    /// <summary>The route prefix of the off-movement installation.</summary>
    public const string OffMovementRoutePrefix = "off/submission";

    /// <summary>The route prefix of the on-movement installation.</summary>
    public const string OnMovementRoutePrefix = "on/submission";
}
