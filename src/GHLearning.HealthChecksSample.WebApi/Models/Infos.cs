namespace GHLearning.HealthChecksSample.WebApi.Models;

public record Infos
{
    /// <summary>
    /// The machine name
    /// </summary>
    public required string MachineName { get; init; }
    /// <summary>
    /// The environment
    /// </summary>
    public required string Environment { get; init; }
    /// <summary>
    /// The os version
    /// </summary>
    public required string OsVersion { get; init; }
    /// <summary>
    /// The version
    /// </summary>
    public required string Version { get; init; }
    /// <summary>
    /// The process count
    /// </summary>
    public required int ProcessCount { get; init; }
    /// <summary>
    /// The client ip
    /// </summary>
    public required string ClientIP { get; init; }
}
