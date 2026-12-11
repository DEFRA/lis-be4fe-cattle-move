// <copyright file="SubmissionTransferTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Submissions;

using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Be4Fe.Models.Submission;
using Defra.Livestock.Sdk.Submissions.Exceptions;
using Defra.Livestock.Sdk.Submissions.Models;
using CattleApiUnavailableException = Defra.Livestock.Be4Fe.CattleApi.ServiceUnavailableException;
using CoreServiceUnavailableException = Defra.Livestock.Sdk.Core.Exceptions.ServiceUnavailableException;

public sealed class SubmissionTransferTest
{
    private const string DirectionKey = "movementType";

    private readonly FakeCattleMoveClient client = new();

    [Fact]
    public async Task TransferShouldSendTheSubmissionAsAMoveBundle()
    {
        var transfer = new SubmissionTransfer(client);

        await transfer.TransferAsync(CreateSubmission(Direction("off")), TestContext.Current.CancellationToken);

        var bundle = client.Bundles.ShouldHaveSingleItem();
        bundle.ClientReference.ShouldBe("ABC-DEF-GHJ");
        bundle.Holding.Cph.ShouldBe("22/001/0001");
        bundle.Direction.ShouldBe("off");
        var animal = bundle.Animals.ShouldHaveSingleItem();
        animal.EarTag.ShouldBe("UK200000000001");
        animal.DateOfMove.ShouldBe(new DateOnly(2026, 12, 1));
    }

    [Fact]
    public async Task TransferShouldRejectASubmissionWithoutADirection()
    {
        var transfer = new SubmissionTransfer(client);

        await Should.ThrowAsync<DataItemNotFoundException>(
            () => transfer.TransferAsync(CreateSubmission(), TestContext.Current.CancellationToken));

        client.Bundles.ShouldBeEmpty();
    }

    [Fact]
    public async Task TransferShouldRejectASubmissionWithAnEmptyDirection()
    {
        var transfer = new SubmissionTransfer(client);

        await Should.ThrowAsync<NullDataItemException>(
            () => transfer.TransferAsync(CreateSubmission(Direction(null)), TestContext.Current.CancellationToken));

        client.Bundles.ShouldBeEmpty();
    }

    [Fact]
    public async Task TransferShouldLetARejectedBundleThroughForTheHostToMapTo400()
    {
        client.Failure = new MoveBundleRejectedException("rejected", "bundle");
        var transfer = new SubmissionTransfer(client);

        await Should.ThrowAsync<MoveBundleRejectedException>(
            () => transfer.TransferAsync(CreateSubmission(Direction("off")), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TransferShouldTurnAnUnavailableCattleApiIntoTheSdkException()
    {
        client.Failure = new CattleApiUnavailableException("try again later", new HttpRequestException());
        var transfer = new SubmissionTransfer(client);

        var exception = await Should.ThrowAsync<CoreServiceUnavailableException>(
            () => transfer.TransferAsync(CreateSubmission(Direction("off")), TestContext.Current.CancellationToken));

        exception.InnerException.ShouldBe(client.Failure);
    }

    private static DataItem Direction(string? value) =>
        new() { Key = DirectionKey, Type = PropertyTypes.String, Value = value! };

    private static SubmissionTransferRequest CreateSubmission(params DataItem[] properties) => new()
    {
        SubmissionId = "ABC-DEF-GHJ",
        Cph = "22/001/0001",
        CreatedDate = DateTimeOffset.UtcNow,
        Properties = properties,
        Animals =
        [
            new AnimalResponse
            {
                AnimalId = "1",
                Status = ItemStatus.Complete,
                Data =
                [
                    new DataItem { Key = "earTagNumber", Type = PropertyTypes.String, Value = "UK200000000001" },
                    new DataItem { Key = "movementDate", Type = PropertyTypes.DateOnly, Value = "2026-12-01" },
                ],
            },
        ],
    };

    private sealed class FakeCattleMoveClient : ICattleMoveClient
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
}
