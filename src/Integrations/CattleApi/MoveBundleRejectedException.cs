// <copyright file="MoveBundleRejectedException.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.CattleApi;

/// <summary>
/// The cattle API rejected a move bundle as invalid (HTTP 400). The bundle is built from the caller's submission, so
/// this is mapped to 400, unlike any other <see cref="ArgumentException"/>, which signals a fault in this service.
/// </summary>
public sealed class MoveBundleRejectedException(string message, string paramName, Exception? innerException = null)
    : ArgumentException(message, paramName, innerException);
