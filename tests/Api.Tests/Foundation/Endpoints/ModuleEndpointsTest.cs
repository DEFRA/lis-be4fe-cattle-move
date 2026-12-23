// <copyright file="ModuleEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Foundation.Endpoints;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Defra.Livestock.Be4Fe.Models.Health;

public class ModuleEndpointsTest : IClassFixture<ApiFactory>
{
    private readonly HttpClient client;

    public ModuleEndpointsTest(ApiFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealthShouldReturnHealthy()
    {
        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var health = await response.Content.ReadFromJsonAsync<HealthStatus>(TestContext.Current.CancellationToken);
        health.ShouldNotBeNull();
        health.Status.ShouldBe("Healthy");
    }

    [Fact]
    public async Task GetOpenApiDocumentShouldReturnDocumentedSpecification()
    {
        var response = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        await using var stream = await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: TestContext.Current.CancellationToken);

        document.RootElement.GetProperty("info").GetProperty("title").GetString().ShouldBe("Cattle Move API");
        document.RootElement.GetProperty("paths").TryGetProperty("/off/submission/{county}/{parish}/{holding}/start", out _).ShouldBeTrue();
        document.RootElement.GetProperty("paths").TryGetProperty("/on/submission/{county}/{parish}/{holding}/start", out _).ShouldBeTrue();
        document.RootElement.GetProperty("paths").TryGetProperty("/on/submission/{county}/{parish}/{holding}/{submissionId}/{animalId}", out _).ShouldBeTrue();
        document.RootElement.GetProperty("paths").EnumerateObject().ShouldNotContain(path => path.Name.StartsWith("/submission/", StringComparison.Ordinal));

        var offAnimalOperation = document.RootElement.GetProperty("paths").GetProperty("/off/submission/{county}/{parish}/{holding}/{submissionId}/{animalId}").GetProperty("get");
        offAnimalOperation.GetProperty("operationId").GetString().ShouldBe("off-movement.GetSubmissionAnimal");
        offAnimalOperation.GetProperty("summary").GetString().ShouldBe("Gets an animal's data.");
        offAnimalOperation.GetProperty("tags").EnumerateArray().Select(tag => tag.GetString()).ShouldContain("off-movement");
        offAnimalOperation.GetProperty("responses").TryGetProperty("404", out _).ShouldBeTrue();
        offAnimalOperation.GetProperty("responses").TryGetProperty("401", out _).ShouldBeTrue();
        offAnimalOperation.GetProperty("security")[0].TryGetProperty("ApiKey", out _).ShouldBeTrue();

        var onAnimalOperation = document.RootElement.GetProperty("paths").GetProperty("/on/submission/{county}/{parish}/{holding}/{submissionId}/{animalId}").GetProperty("get");
        onAnimalOperation.GetProperty("operationId").GetString().ShouldBe("on-movement.GetSubmissionAnimal");
        onAnimalOperation.GetProperty("summary").GetString().ShouldBe("Gets an animal's data.");
        onAnimalOperation.GetProperty("tags").EnumerateArray().Select(tag => tag.GetString()).ShouldContain("on-movement");
        onAnimalOperation.GetProperty("responses").TryGetProperty("404", out _).ShouldBeTrue();
        onAnimalOperation.GetProperty("responses").TryGetProperty("401", out _).ShouldBeTrue();
        onAnimalOperation.GetProperty("security")[0].TryGetProperty("ApiKey", out _).ShouldBeTrue();

        var dataAnimalOperation = document.RootElement.GetProperty("paths").GetProperty("/data/{county}/{parish}/{holding}/animals/{animalId}").GetProperty("get");
        dataAnimalOperation.GetProperty("operationId").GetString().ShouldBe("GetAnimal");
        dataAnimalOperation.GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json")
            .GetProperty("schema").GetProperty("$ref").GetString().ShouldEndWith("/Animal");
        dataAnimalOperation.GetProperty("responses").TryGetProperty("404", out _).ShouldBeTrue();

        var dataAnimalsOperation = document.RootElement.GetProperty("paths").GetProperty("/data/{county}/{parish}/{holding}/animals").GetProperty("get");
        dataAnimalsOperation.GetProperty("operationId").GetString().ShouldBe("GetAnimals");
        dataAnimalsOperation.GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json")
            .GetProperty("schema").GetProperty("$ref").GetString().ShouldEndWith("/HoldingAnimalsResponse");
        dataAnimalsOperation.GetProperty("responses").TryGetProperty("404", out _).ShouldBeTrue();

        var apiKey = document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("ApiKey");
        apiKey.GetProperty("type").GetString().ShouldBe("apiKey");
        apiKey.GetProperty("in").GetString().ShouldBe("header");
        apiKey.GetProperty("name").GetString().ShouldBe("x-api-key");

        var health = document.RootElement.GetProperty("paths").GetProperty("/health").GetProperty("get");
        health.TryGetProperty("security", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task GetScalarUiShouldReturnInteractiveDocumentation()
    {
        var response = await client.GetAsync("/scalar/v1", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        content.ShouldContain("Scalar API Reference");
    }
}
