// <copyright file="OnMovementSubmissionTransfer.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Be4Fe.Models.Submission;

/// <summary>
/// Transfers a completed on-movement submission to the cattle API as a move bundle with direction "on".
/// </summary>
/// <param name="cattleMoveClient">The client that sends the move bundle to the cattle API.</param>
public sealed class OnMovementSubmissionTransfer(ICattleMoveClient cattleMoveClient)
    : MovementSubmissionTransfer(cattleMoveClient, MoveDirections.On);
