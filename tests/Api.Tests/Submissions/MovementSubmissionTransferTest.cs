// <copyright file="MovementSubmissionTransferTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Submissions;

using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Sdk.Submissions.Models;
using CattleApiUnavailableException = Defra.Livestock.Be4Fe.CattleApi.ServiceUnavailableException;
using CoreServiceUnavailableException = Defra.Livestock.Sdk.Core.Exceptions.ServiceUnavailableException;

public sealed class MovementSubmissionTransferTest
{
    private readonly FakeCattleMoveClient client = new();

    public static TheoryData<string> Directions => ["off", "on"];

    [Fact]
    public async Task OffTransferShouldSendTheSubmissionAsAnOffMoveBundle()
    {
        var transfer = new OffMovementSubmissionTransfer(client);

        await transfer.TransferAsync(CreateSubmission(), TestContext.Current.CancellationToken);

        ShouldHaveSentOneBundle("off");
    }

    [Fact]
    public async Task OnTransferShouldSendTheSubmissionAsAnOnMoveBundle()
    {
        var transfer = new OnMovementSubmissionTransfer(client);

        await transfer.TransferAsync(CreateSubmission(), TestContext.Current.CancellationToken);

        ShouldHaveSentOneBundle("on");
    }

    [Fact]
    public async Task TransferShouldIgnoreAMovementTypeHeldOnTheSubmission()
    {
        var transfer = new OffMovementSubmissionTransfer(client);
        var movementType = new DataItem { Key = "movementType", Type = PropertyTypes.String, Value = "on" };

        await transfer.TransferAsync(CreateSubmission(movementType), TestContext.Current.CancellationToken);

        client.Bundles.ShouldHaveSingleItem().Direction.ShouldBe("off");
    }

    [Theory]
    [MemberData(nameof(Directions))]
    public async Task TransferShouldLetARejectedBundleThroughForTheHostToMapTo400(string direction)
    {
        client.Failure = CreateRejection();
        var transfer = CreateTransfer(direction);

        await Should.ThrowAsync<MoveBundleRejectedException>(
            () => transfer.TransferAsync(CreateSubmission(), TestContext.Current.CancellationToken));
    }

    [Theory]
    [MemberData(nameof(Directions))]
    public async Task TransferShouldTurnAnUnavailableCattleApiIntoTheSdkException(string direction)
    {
        client.Failure = new CattleApiUnavailableException("try again later", new HttpRequestException());
        var transfer = CreateTransfer(direction);

        var exception = await Should.ThrowAsync<CoreServiceUnavailableException>(
            () => transfer.TransferAsync(CreateSubmission(), TestContext.Current.CancellationToken));

        exception.InnerException.ShouldBe(client.Failure);
    }

    [Fact]
    public async Task TransferShouldRejectANullSubmission()
    {
        var transfer = new OffMovementSubmissionTransfer(client);

        await Should.ThrowAsync<ArgumentNullException>(
            () => transfer.TransferAsync(null!, TestContext.Current.CancellationToken));

        client.Bundles.ShouldBeEmpty();
    }

    private static MoveBundleRejectedException CreateRejection() => new("rejected", "bundle");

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

    private MovementSubmissionTransfer CreateTransfer(string direction) =>
        direction == "off" ? new OffMovementSubmissionTransfer(client) : new OnMovementSubmissionTransfer(client);

    private void ShouldHaveSentOneBundle(string direction)
    {
        var bundle = client.Bundles.ShouldHaveSingleItem();
        bundle.ClientReference.ShouldBe("ABC-DEF-GHJ");
        bundle.Holding.Cph.ShouldBe("22/001/0001");
        bundle.Direction.ShouldBe(direction);
        var animal = bundle.Animals.ShouldHaveSingleItem();
        animal.EarTag.ShouldBe("UK200000000001");
        animal.DateOfMove.ShouldBe(new DateOnly(2026, 12, 1));
    }
}
