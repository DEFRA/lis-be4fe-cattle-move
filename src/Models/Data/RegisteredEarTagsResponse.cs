// <copyright file="RegisteredEarTagsResponse.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Models.Data;

using System.ComponentModel;
using System.Text.Json.Serialization;

/// <summary>
/// The result of <c>POST /data/animals/registered</c>.
/// </summary>
public sealed class RegisteredEarTagsResponse
{
    [Description("Those of the ear tags that are a live animal on any holding: in capitals with no spaces, each once, in the order given.")]
    [JsonPropertyName("eartags")]
    public required IReadOnlyList<string> Eartags { get; init; }
}
