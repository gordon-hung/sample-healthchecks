using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddSwaggerGen(options =>
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "SampleHealthChecks", Version = "v1" }));

// One client for the whole app: the driver pools its connections.
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(GetConnectionString("mongodb")));

// Learn more at https://github.com/Xabaril/AspNetCore.Diagnostics.HealthChecks
builder.Services.AddHealthChecks()
    .AddProcessAllocatedMemoryHealthCheck(500, name: "healthcheck-example-memory")
    .AddNpgSql(GetConnectionString("postgres"), name: "healthcheck-example-postgres")
    .AddRedis(GetConnectionString("redis"), name: "healthcheck-example-redis")
    .AddMongoDb(name: "healthcheck-example-mongodb", timeout: TimeSpan.FromSeconds(5))
    // The site is outside our control, so losing it degrades the app instead of taking it down.
    .AddUrlGroup(
        builder.Configuration.GetValue<Uri>("ExternalUrl") ?? throw new InvalidOperationException("Setting 'ExternalUrl' is missing."),
        name: "healthcheck-example-external-url",
        failureStatus: HealthStatus.Degraded,
        timeout: TimeSpan.FromSeconds(5));

builder.Services
    .AddHealthChecksUI(setup =>
    {
        setup.AddHealthCheckEndpoint("Gordon Health Checks Example", "/health");
        setup.SetEvaluationTimeInSeconds(5);
        setup.MaximumHistoryEntriesPerEndpoint(10);
    })
    .AddInMemoryStorage();

var app = builder.Build();

// Must run first so that everything after it sees the original scheme and client address.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "SampleHealthChecks v1"));
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResultStatusCodes =
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status200OK,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    },
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapHealthChecksUI(setup => setup.UIPath = "/healthui");

await app.RunAsync().ConfigureAwait(false);

string GetConnectionString(string name)
    => builder.Configuration.GetConnectionString(name) ?? throw new InvalidOperationException($"Connection string '{name}' is missing.");
