// <copyright file="OffMovementSubmissionTransfer.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Be4Fe.Models.Submission;

/// <summary>
/// Transfers a completed off-movement submission to the cattle API as a move bundle with direction "off".
/// </summary>
/// <param name="cattleMoveClient">The client that sends the move bundle to the cattle API.</param>
public sealed class OffMovementSubmissionTransfer(ICattleMoveClient cattleMoveClient)
    : MovementSubmissionTransfer(cattleMoveClient, MoveDirections.Off);
