// <copyright file="ApiFactory.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests;

using Defra.Livestock.Sdk.Submissions.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

/// <summary>
/// The base for every test host of the API. Config reload is turned off because each reloading config file holds a
/// file watcher, and on Linux each one uses an inotify instance. Test classes that start a host per test would otherwise
/// exhaust the default limit of 128 when they run in parallel. The submissions package's retention cleanup is removed
/// because it deletes from MongoDB, which these tests do not run: left in, it reaches whatever database the Development
/// settings point at. Each installation registers its cleanup through a factory from the submissions package, so the
/// hosted services whose factory comes from that package are removed.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("hostBuilder:reloadConfigOnChange", "false");
        builder.ConfigureServices(services =>
        {
            var cleanup = services
                .Where(descriptor => descriptor.ServiceType == typeof(IHostedService)
                    && descriptor.ImplementationFactory?.Method.DeclaringType?.Assembly == typeof(ISubmissionService).Assembly)
                .ToList();

            foreach (var descriptor in cleanup)
            {
                services.Remove(descriptor);
            }
        });
    }
}
