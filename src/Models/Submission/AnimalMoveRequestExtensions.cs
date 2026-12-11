// <copyright file="AnimalMoveRequestExtensions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Models.Submission;

using Defra.Livestock.Sdk.Submissions.Models;

internal static class AnimalMoveRequestExtensions
{
    internal static AnimalMoveRequest FromSubmissionTransferRequest(this AnimalResponse animal)
    {
        ArgumentNullException.ThrowIfNull(animal);

        return new AnimalMoveRequest
        {
            EarTag = animal.Data.GetDataItemValue(MoveDataItemKeys.EarTagNumber) ?? string.Empty,
            DateOfMove = animal.Data.GetDataItemValue<DateOnly>(MoveDataItemKeys.DateOfMove),
        };
    }
}
