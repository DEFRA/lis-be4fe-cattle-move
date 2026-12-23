// <copyright file="MoveBundleRequestExtensions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Models.Submission;

using Defra.Livestock.Sdk.Submissions.Models;

public static class MoveBundleRequestExtensions
{
    public static MoveBundleRequest FromSubmissionTransferRequest(this SubmissionTransferRequest submission, string direction)
    {
        ArgumentNullException.ThrowIfNull(submission);
        ArgumentException.ThrowIfNullOrWhiteSpace(direction);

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
