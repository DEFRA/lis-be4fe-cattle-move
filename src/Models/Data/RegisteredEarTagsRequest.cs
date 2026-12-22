// <copyright file="RegisteredEarTagsRequest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Models.Data;

using System.ComponentModel;
using System.Text.Json.Serialization;

/// <summary>
/// The body of <c>POST /data/animals/registered</c>: the ear tags to look up nationally.
/// </summary>
public sealed class RegisteredEarTagsRequest
{
    [Description("The ear tags to look up, however they are spaced or cased.")]
    [JsonPropertyName("eartags")]
    public IReadOnlyList<string>? Eartags { get; init; }
}
