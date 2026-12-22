// <copyright file="DataEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Data;

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Authentication;
using Defra.Livestock.Be4Fe.Api.Middleware.Headers;
using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Be4Fe.Models.Lookups.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ServiceUnavailableException = Defra.Livestock.Be4Fe.CattleApi.ServiceUnavailableException;

/// <summary>
/// Runs the <c>/data</c> endpoints through the real pipeline with the cattle API and submission store stubbed.
/// </summary>
[SuppressMessage("SonarCloud", "S1172",  Justification = "interface implementation.")]
[SuppressMessage("SonarCloud", "S1144",  Justification = "interface implementation.")]
[SuppressMessage("SonarCloud", "S2325",  Justification = "interface implementation.")]
public sealed class DataEndpointsTest : IAsyncDisposable
{
    private const string Cph = "12/345/6789";
    private const string AnimalsUrl = "/data/12/345/6789/animals";
    private const string AnimalUrl = "/data/12/345/6789/animals/UK100000000001";
    private const string RegisteredUrl = "/data/animals/registered";

    private readonly DataFactory factory = new();
    private readonly HttpClient client;

    public DataEndpointsTest()
    {
        client = factory.CreateAuthenticatedClient();
    }

    public async ValueTask DisposeAsync()
    {
        client.Dispose();
        await factory.DisposeAsync();
    }

    [Fact]
    public async Task AnimalsShouldSearchTheHoldingWithoutFiltersAndReturnEveryAnimal()
    {
        factory.Cattle.Cattle =
        [
            Animal("UK100000000001", "Female", "AA", "Aberdeen Angus", new DateOnly(2020, 3, 1)),
            Animal("UK100000000002", "Male"),
        ];

        using var body = await GetJsonAsync(AnimalsUrl);

        var (cph, query) = factory.Cattle.Searches.ShouldHaveSingleItem();
        cph.ShouldBe(Cph);
        query.IsEmpty.ShouldBeTrue();
        body.RootElement.GetProperty("cph").GetString().ShouldBe(Cph);
        EartagsIn(body, "animals").ShouldBe(["UK100000000001", "UK100000000002"]);
        var first = body.RootElement.GetProperty("animals")[0];
        first.GetProperty("breed").GetString().ShouldBe("Aberdeen Angus");
        first.GetProperty("breed-code").GetString().ShouldBe("AA");
        first.GetProperty("date-of-birth").GetString().ShouldBe("2020-03-01");
        first.GetProperty("sex").GetString().ShouldBe("Female");
    }

    [Fact]
    public async Task AnimalsShouldReturnAnEmptyListWhenTheHoldingHasNoCattle()
    {
        using var body = await GetJsonAsync(AnimalsUrl);

        body.RootElement.GetProperty("cph").GetString().ShouldBe(Cph);
        body.RootElement.GetProperty("animals").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task AnimalShouldSearchTheHoldingByEartagAndReturnTheAnimal()
    {
        factory.Cattle.Cattle = [Animal("UK100000000001", "Female", "AA", "Aberdeen Angus", new DateOnly(2020, 3, 1))];

        using var body = await GetJsonAsync(AnimalUrl);

        var (cph, query) = factory.Cattle.Searches.ShouldHaveSingleItem();
        cph.ShouldBe(Cph);
        query.Eartag.ShouldBe("UK100000000001");
        body.RootElement.GetProperty("eartag").GetString().ShouldBe("UK100000000001");
        body.RootElement.GetProperty("breed").GetString().ShouldBe("Aberdeen Angus");
        body.RootElement.GetProperty("breed-code").GetString().ShouldBe("AA");
        body.RootElement.GetProperty("date-of-birth").GetString().ShouldBe("2020-03-01");
        body.RootElement.GetProperty("sex").GetString().ShouldBe("Female");
    }

    [Fact]
    public async Task AnimalShouldReturnTheMatchingAnimalWhenTheCattleApiReturnsOthers()
    {
        factory.Cattle.Cattle =
        [
            Animal("UK100000000011", "Male"),
            Animal("uk 100000 000001", "Female"),
        ];

        using var body = await GetJsonAsync(AnimalUrl);

        body.RootElement.GetProperty("eartag").GetString().ShouldBe("uk 100000 000001");
    }

    [Fact]
    public async Task AnimalShouldReturn404WhenNoAnimalOnTheHoldingHasTheEartag()
    {
        factory.Cattle.Cattle = [Animal("UK100000000011", "Male")];

        var response = await client.GetAsync(AnimalUrl, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // The detail is the exception message, which is also logged, so it must not name the animal.
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        body.RootElement.GetProperty("detail").GetString()!.ShouldNotContain("UK100000000001");
    }

    [Theory]
    [InlineData("/data/1/2/3/animals")]
    [InlineData("/data/1/2/3/animals/UK100000000001")]
    public async Task EndpointsShouldRejectAnInvalidCph(string url)
    {
        var response = await client.GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        factory.Cattle.Searches.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(AnimalsUrl)]
    [InlineData(AnimalUrl)]
    public async Task CattleEndpointsShouldReturn404WhenTheHoldingIsUnknown(string url)
    {
        factory.Cattle.FailWith = new HoldingNotFoundException(Cph);

        var response = await client.GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(AnimalsUrl)]
    [InlineData(AnimalUrl)]
    public async Task CattleEndpointsShouldReturn503WhenTheCattleApiIsUnavailable(string url)
    {
        factory.Cattle.FailWith = new ServiceUnavailableException("down", new HttpRequestException());

        var response = await client.GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Theory]
    [InlineData(AnimalsUrl)]
    [InlineData(AnimalUrl)]
    public async Task EndpointsShouldRequireAnApiKey(string url)
    {
        using var anonymous = factory.CreateClient();
        anonymous.DefaultRequestHeaders.Add(RequestHeaderNames.CorrelationId, "corr-data-test");

        var response = await anonymous.GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(AnimalsUrl)]
    [InlineData(AnimalUrl)]
    public async Task EndpointsShouldRequireACorrelationId(string url)
    {
        using var noCorrelation = factory.CreateClient();
        noCorrelation.DefaultRequestHeaders.Add(RequestHeaderNames.ApiKey, DataFactory.ApiKey);

        var response = await noCorrelation.GetAsync(url, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RegisteredShouldReturnTheLiveAnimalsInTheOrderGivenEachOnceInCapitalsWithNoSpaces()
    {
        factory.Cattle.Registered["UK100000000001"] = false;
        factory.Cattle.Registered["UK100000000003"] = false;

        using var body = await PostJsonAsync(RegisteredUrl, new { eartags = new[] { "uk 100000 000003", "UK999999999999", "UK100000000001", "UK100000000003" } });

        EartagListIn(body).ShouldBe(["UK100000000003", "UK100000000001"]);
        factory.Cattle.Lookups.OrderBy(eartag => eartag).ShouldBe(["UK100000000001", "UK100000000003", "UK999999999999"]);
    }

    [Fact]
    public async Task RegisteredShouldLeaveOutADeadAnimal()
    {
        factory.Cattle.Registered["UK100000000001"] = true;

        using var body = await PostJsonAsync(RegisteredUrl, new { eartags = new[] { "UK100000000001" } });

        EartagListIn(body).ShouldBeEmpty();
    }

    [Fact]
    public async Task RegisteredShouldReturnNoneWithoutCallingTheCattleApiForAnEmptyOrBlankList()
    {
        using var body = await PostJsonAsync(RegisteredUrl, new { eartags = new[] { " ", string.Empty } });

        EartagListIn(body).ShouldBeEmpty();
        factory.Cattle.Lookups.ShouldBeEmpty();
    }

    [Fact]
    public async Task RegisteredShouldRejectAMissingList()
    {
        var response = await client.PostAsJsonAsync(RegisteredUrl, new { }, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RegisteredShouldRejectMoreThanTheMostEarTags()
    {
        var eartags = Enumerable.Range(1, 501).Select(number => $"UK{number:D12}").ToArray();

        var response = await client.PostAsJsonAsync(RegisteredUrl, new { eartags }, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        factory.Cattle.Lookups.ShouldBeEmpty();
    }

    [Fact]
    public async Task RegisteredShouldReturn503WhenTheCattleApiIsUnavailable()
    {
        factory.Cattle.FailWith = new ServiceUnavailableException("down", new HttpRequestException());

        var response = await client.PostAsJsonAsync(RegisteredUrl, new { eartags = new[] { "UK100000000001" } }, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task RegisteredShouldRequireAnApiKey()
    {
        using var anonymous = factory.CreateClient();
        anonymous.DefaultRequestHeaders.Add(RequestHeaderNames.CorrelationId, "corr-data-test");

        var response = await anonymous.PostAsJsonAsync(RegisteredUrl, new { eartags = new[] { "UK100000000001" } }, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static List<string?> EartagsIn(JsonDocument body, string property) =>
        body.RootElement.GetProperty(property).EnumerateArray().Select(item => item.GetProperty("eartag").GetString()).ToList();

    private static CattleSummary Animal(string eartag, string sex, string? breedCode = null, string? breedName = null, DateOnly? dateOfBirth = null) => new()
    {
        CattleId = eartag,
        Eartag = eartag,
        Breed = breedName ?? string.Empty,
        BreedCode = breedCode,
        BreedName = breedName,
        DateOfBirth = dateOfBirth,
        Sex = sex,
        Status = "Alive",
    };

    private static List<string?> EartagListIn(JsonDocument body) =>
        body.RootElement.GetProperty("eartags").EnumerateArray().Select(item => item.GetString()).ToList();

    private async Task<JsonDocument> PostJsonAsync(string url, object payload)
    {
        var response = await client.PostAsJsonAsync(url, payload, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private async Task<JsonDocument> GetJsonAsync(string url)
    {
        var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private sealed class DataFactory : ApiFactory
    {
        public const string ApiKey = "test-api-key";

        public StubCattleHoldingClient Cattle { get; } = new();

        public HttpClient CreateAuthenticatedClient()
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Add(RequestHeaderNames.ApiKey, ApiKey);
            client.DefaultRequestHeaders.Add(RequestHeaderNames.CorrelationId, "corr-data-test");
            return client;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting($"{ApiKeyAuthenticationOptions.SectionName}:Keys:0", ApiKey);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ICattleHoldingClient>();
                services.AddSingleton<ICattleHoldingClient>(Cattle);
            });
        }
    }

    private sealed class StubCattleHoldingClient : ICattleHoldingClient
    {
        public IReadOnlyCollection<CattleSummary> Cattle { get; set; } = [];

        public Exception? FailWith { get; set; }

        public List<(string Cph, CattleSearchQuery Query)> Searches { get; } = [];

        /// <summary>
        /// Gets the animals the cattle API knows nationally, by ear tag, each with whether it is dead.
        /// </summary>
        public Dictionary<string, bool> Registered { get; } = [];

        /// <summary>
        /// Gets the ear tags looked up nationally; lookups run concurrently, so in no set order.
        /// </summary>
        public ConcurrentBag<string> Lookups { get; } = [];

        public Task<IReadOnlyCollection<CattleSummary>> SearchCattleAsync(string cph, CattleSearchQuery query, CancellationToken cancellationToken = default)
        {
            Searches.Add((cph, query));

            if (FailWith is not null)
            {
                throw FailWith;
            }

            return Task.FromResult(Cattle);
        }

        public Task<RegisteredAnimal?> FindAnimalAsync(string earTag, CancellationToken cancellationToken = default)
        {
            Lookups.Add(earTag);

            if (FailWith is not null)
            {
                throw FailWith;
            }

            return Task.FromResult(Registered.TryGetValue(earTag, out var isDead)
                ? new RegisteredAnimal { Eartag = earTag, IsDead = isDead }
                : null);
        }
    }
}
