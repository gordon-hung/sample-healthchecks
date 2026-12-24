using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using NSubstitute;

namespace GHLearning.HealthChecksSample.WebApiTests;

/// <summary>
/// Hosts the real startup pipeline in memory. The database checks are substituted, the external site is answered by a
/// stub handler, and the services that would poll the health endpoint are removed.
/// </summary>
public sealed class IsolatedAppFactory : WebApplicationFactory<Program>
{
    public const string ExternalUrlCheck = "healthcheck-example-external-url";

    public string EnvironmentName { get; init; } = "Development";

    public IPAddress? ClientAddress { get; init; }

    /// <summary>Answers for the external site.</summary>
    public Func<HttpResponseMessage> ExternalSite { get; set; } = () => new HttpResponseMessage(HttpStatusCode.OK);

    /// <summary>Results of the substituted database checks, by check name.</summary>
    public Dictionary<string, HealthCheckResult> Databases { get; } = new()
    {
        ["healthcheck-example-postgres"] = HealthCheckResult.Healthy(),
        ["healthcheck-example-redis"] = HealthCheckResult.Healthy(),
        ["healthcheck-example-mongodb"] = HealthCheckResult.Healthy()
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder
            .UseEnvironment(EnvironmentName)
            .UseSetting("ConnectionStrings:postgres", "Server=postgres.invalid")
            .UseSetting("ConnectionStrings:redis", "redis.invalid,abortConnect=false")
            .UseSetting("ConnectionStrings:mongodb", "mongodb://mongodb.invalid")
            .UseSetting("ExternalUrl", "https://external.invalid/")
            .ConfigureTestServices(services =>
            {
                foreach (var descriptor in services
                    .Where(x => x.ServiceType == typeof(IHostedService) && x.ImplementationType?.Assembly.GetName().Name?.StartsWith("HealthChecks.UI", StringComparison.Ordinal) == true)
                    .ToArray())
                {
                    services.Remove(descriptor);
                }

                services.PostConfigure<HealthCheckServiceOptions>(options =>
                {
                    foreach (var registration in options.Registrations.Where(x => Databases.ContainsKey(x.Name)))
                    {
                        var check = Substitute.For<IHealthCheck>();
                        check.CheckHealthAsync(Arg.Any<HealthCheckContext>(), Arg.Any<CancellationToken>()).Returns(_ => Databases[registration.Name]);
                        registration.Factory = _ => check;
                    }
                });
                services.AddHttpClient(ExternalUrlCheck).ConfigurePrimaryHttpMessageHandler(() => new StubHandler(() => ExternalSite()));
                services.AddSingleton<IStartupFilter>(new ClientAddressFilter(ClientAddress));
            });

    private sealed class StubHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(respond());
    }

    /// <summary>The in-memory server has no socket, so the client address is set here.</summary>
    private sealed class ClientAddressFilter(IPAddress? address) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, proceed) =>
            {
                context.Connection.RemoteIpAddress = address;
                return proceed(context);
            });
            next(app);
        };
    }
}
