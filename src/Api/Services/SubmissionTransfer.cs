// <copyright file="SubmissionTransfer.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Be4Fe.Models.Submission;
using Defra.Livestock.Sdk.Submissions.Models;
using Defra.Livestock.Sdk.Submissions.Services;
using CattleApiUnavailableException = Defra.Livestock.Be4Fe.CattleApi.ServiceUnavailableException;
using CoreServiceUnavailableException = Defra.Livestock.Sdk.Core.Exceptions.ServiceUnavailableException;

/// <summary>
/// Transfers a completed submission to the cattle API as a registration bundle. When the cattle API cannot take it,
/// throws the SDK's <see cref="CoreServiceUnavailableException"/> so the submission stays a draft and can be retried.
/// </summary>
public class SubmissionTransfer(ICattleMoveClient cattleMoveClient) : ISubmissionTransfer
{
    public async Task TransferAsync(
        SubmissionTransferRequest submission,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(submission);

        var request = submission.FromSubmissionTransferRequest();

        try
        {
            await cattleMoveClient.SubmitMoveBundleAsync(request, cancellationToken);
        }
        catch (CattleApiUnavailableException ex)
        {
            throw new CoreServiceUnavailableException(ex.Message, ex);
        }
    }
}
