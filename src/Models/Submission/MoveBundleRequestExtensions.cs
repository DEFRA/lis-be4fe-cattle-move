// <copyright file="MoveBundleRequestExtensions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Models.Submission;

using Defra.Livestock.Sdk.Submissions.Exceptions;
using Defra.Livestock.Sdk.Submissions.Models;

public static class MoveBundleRequestExtensions
{
    public static MoveBundleRequest FromSubmissionTransferRequest(this SubmissionTransferRequest submission)
    {
        ArgumentNullException.ThrowIfNull(submission);

        // A missing direction throws the SDK's DataItemNotFoundException; one stored without a value throws its
        // NullDataItemException. Both are submission validation failures, which the API maps to 400.
        var direction = submission
            .Properties
            .GetDataItemValue(MoveDataItemKeys.Direction) ?? throw new NullDataItemException(MoveDataItemKeys.Direction);

        var request = new MoveBundleRequest
        {
            ClientReference = submission.SubmissionId,
            Holding = new HoldingRequest
            {
                Cph = submission.Cph,
            },
            Direction = direction,
            SubmittedBy = "system",
            Animals = [.. submission.Animals.Select(animal => animal.FromSubmissionTransferRequest())],
        };

        return request;
    }
}
