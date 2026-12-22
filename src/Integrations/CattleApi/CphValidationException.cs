// <copyright file="CphValidationException.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.CattleApi;

/// <summary>
/// The caller supplied a CPH that is missing, malformed or rejected by the cattle API. Mapped to 400, unlike any other
/// <see cref="ArgumentException"/>, which signals a fault in this service.
/// </summary>
public sealed class CphValidationException(string message, string paramName, Exception? innerException = null)
    : ArgumentException(message, paramName, innerException);
