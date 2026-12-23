// <copyright file="FakeCattleMoveClient.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Submissions;

using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Be4Fe.Models.Submission;

internal sealed class FakeCattleMoveClient : ICattleMoveClient
{
    public List<MoveBundleRequest> Bundles { get; } = [];

    public Exception? Failure { get; set; }

    public Task<Guid> SubmitMoveBundleAsync(MoveBundleRequest bundle, CancellationToken cancellationToken = default)
    {
        if (Failure is not null)
        {
            return Task.FromException<Guid>(Failure);
        }

        Bundles.Add(bundle);
        return Task.FromResult(Guid.NewGuid());
    }
}
