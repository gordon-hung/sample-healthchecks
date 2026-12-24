using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using GHLearning.HealthChecksSample.WebApi.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Driver;

namespace GHLearning.HealthChecksSample.WebApiTests;

public class WebApiTests
{
    private static HttpClient CreateClient(IsolatedAppFactory factory)
        => factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private static async Task<(HttpStatusCode Code, string? Status, JsonElement Entries)> GetHealthAsync(IsolatedAppFactory factory)
    {
        using var client = CreateClient(factory);
        using var response = await client.GetAsync("/health");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (response.StatusCode, body.GetProperty("status").GetString(), body.GetProperty("entries"));
    }

    [Fact]
    public async Task Health_Reports_Every_Check()
    {
        using var factory = new IsolatedAppFactory();

        var (code, status, entries) = await GetHealthAsync(factory);

        Assert.Equal(HttpStatusCode.OK, code);
        Assert.Equal("Healthy", status);
        Assert.Equal(
            ["healthcheck-example-external-url", "healthcheck-example-memory", "healthcheck-example-mongodb", "healthcheck-example-postgres", "healthcheck-example-redis"],
            entries.EnumerateObject().Select(x => x.Name).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("healthcheck-example-postgres")]
    [InlineData("healthcheck-example-redis")]
    [InlineData("healthcheck-example-mongodb")]
    public async Task Losing_A_Database_Makes_The_App_Unhealthy(string name)
    {
        using var factory = new IsolatedAppFactory();
        factory.Databases[name] = HealthCheckResult.Unhealthy("down");

        var (code, status, entries) = await GetHealthAsync(factory);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, code);
        Assert.Equal("Unhealthy", status);
        Assert.Equal("Unhealthy", entries.GetProperty(name).GetProperty("status").GetString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Losing_The_External_Site_Only_Degrades_The_App(bool offline)
    {
        using var factory = new IsolatedAppFactory();
        factory.ExternalSite = () => offline ? throw new HttpRequestException("offline") : new HttpResponseMessage(HttpStatusCode.InternalServerError);

        var (code, status, _) = await GetHealthAsync(factory);

        Assert.Equal(HttpStatusCode.OK, code);
        Assert.Equal("Degraded", status);
    }

    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    [InlineData("2001:db8::1", "2001:db8::1")]
    [InlineData(null, "")]
    public async Task Info_Returns_The_Client_Address(string? address, string expected)
    {
        using var factory = new IsolatedAppFactory { ClientAddress = address is null ? null : IPAddress.Parse(address) };
        using var client = CreateClient(factory);

        var info = await client.GetFromJsonAsync<Infos>("/api/info");

        Assert.NotNull(info);
        Assert.Equal(expected, info.ClientIP);
        Assert.Equal("Development", info.Environment);
        Assert.Equal(Environment.MachineName, info.MachineName);
        Assert.Equal(Environment.ProcessorCount, info.ProcessCount);
        Assert.NotEmpty(info.Version);
        Assert.NotEmpty(info.OsVersion);
    }

    [Fact]
    public async Task Forwarded_Headers_Are_Applied_Before_The_Https_Redirect()
    {
        using var factory = new IsolatedAppFactory { ClientAddress = IPAddress.Loopback };
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.7");
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");

        var info = await client.GetFromJsonAsync<Infos>("/api/info");

        Assert.Equal("203.0.113.7", info!.ClientIP);
    }

    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task Swagger_Is_Only_Served_In_Development(string environment, HttpStatusCode expected)
    {
        using var factory = new IsolatedAppFactory { EnvironmentName = environment };
        using var client = CreateClient(factory);

        using var document = await client.GetAsync("/swagger/v1/swagger.json");
        using var page = await client.GetAsync("/swagger/index.html");

        Assert.Equal(expected, document.StatusCode);
        Assert.Equal(expected, page.StatusCode);
    }

    [Fact]
    public async Task Health_Ui_Is_Served()
    {
        using var factory = new IsolatedAppFactory();
        using var client = CreateClient(factory);

        Assert.Contains("<html", await client.GetStringAsync("/healthui"));
    }

    /// <summary>
    /// The dashboard loads these only when it polls, so a missing one leaves it empty without failing the page.
    /// </summary>
    [Fact]
    public void Health_Ui_Dependencies_Are_Deployed()
    {
        var references = typeof(global::HealthChecks.UI.Configuration.Settings).Assembly.GetReferencedAssemblies();

        Assert.All(references, x => Assert.NotNull(Assembly.Load(x)));
    }

    [Fact]
    public void Mongo_Client_Is_Shared_And_Uses_The_Connection_String()
    {
        using var factory = new IsolatedAppFactory();

        var client = factory.Services.GetRequiredService<IMongoClient>();

        Assert.Same(client, factory.Services.GetRequiredService<IMongoClient>());
        Assert.Equal("mongodb.invalid", client.Settings.Server.Host);
    }
}
