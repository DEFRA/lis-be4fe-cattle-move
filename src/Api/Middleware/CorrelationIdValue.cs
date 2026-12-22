// <copyright file="CorrelationIdValue.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Middleware;

using Microsoft.Extensions.Primitives;

/// <summary>
/// Normalises and validates the value of the x-cdp-request-id header.
/// </summary>
public static class CorrelationIdValue
{
    /// <summary>The longest correlation ID accepted.</summary>
    public const int MaxLength = 128;

    /// <summary>
    /// Removes surrounding white space and quotes.
    /// </summary>
    /// <param name="values">The header values.</param>
    /// <returns>The normalised value, or <see langword="null"/> when there is not exactly one or it is empty.</returns>
    public static string? Normalise(StringValues values)
    {
        if (values.Count != 1)
        {
            return null;
        }

        // Empty quotes count as missing: "", '' (and also values with spaces like "  ").
        var trimmed = values.ToString().Trim().Trim('\"', '\'').Trim();

        return trimmed.Length == 0 ? null : trimmed;
    }

    /// <summary>
    /// Checks that a normalised value is printable ASCII of a sensible length, so it is safe to send in a header.
    /// </summary>
    /// <param name="value">The normalised value.</param>
    /// <returns><see langword="true"/> when the value is valid.</returns>
    public static bool IsValid(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return value.Length <= MaxLength && value.All(c => c is >= ' ' and <= '~');
    }

    /// <summary>
    /// Returns the normalised value when it is valid.
    /// </summary>
    /// <param name="values">The header values.</param>
    /// <returns>The normalised value, or <see langword="null"/> when it is missing or invalid.</returns>
    public static string? GetValidOrDefault(StringValues values) =>
        Normalise(values) is { } value && IsValid(value) ? value : null;
}
