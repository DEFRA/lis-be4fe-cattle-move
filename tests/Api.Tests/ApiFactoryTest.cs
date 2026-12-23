// <copyright file="ApiFactoryTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public sealed class ApiFactoryTest : IClassFixture<ApiFactory>
{
    private readonly ApiFactory factory;

    public ApiFactoryTest(ApiFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public void TestHostShouldLoadConfigFilesWithoutWatchingThem()
    {
        var configuration = (IConfigurationRoot)factory.Services.GetRequiredService<IConfiguration>();

        var files = configuration.Providers.OfType<FileConfigurationProvider>().ToList();

        files.ShouldNotBeEmpty();
        files.ShouldAllBe(provider => !provider.Source.ReloadOnChange);
    }

    [Fact]
    public void TestHostShouldNotRunAnySubmissionCleanup()
    {
        var hostedServices = factory.Services.GetServices<IHostedService>();

        hostedServices.ShouldNotContain(service => service.GetType().Name == "SubmissionCleanupService");
    }
}
