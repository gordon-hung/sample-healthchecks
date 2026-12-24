using System.Reflection;
using GHLearning.HealthChecksSample.WebApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace GHLearning.HealthChecksSample.WebApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class InfoController(IWebHostEnvironment env) : ControllerBase
{
    /// <summary>
    /// Gets this instance.
    /// </summary>
    /// <returns></returns>
    [HttpGet]
    public Infos Get()
    {
        // An IPv4 client on a dual-stack socket shows up as ::ffff:a.b.c.d. A real IPv6 client has no IPv4 address, so it is returned as is.
        var ip = HttpContext.Connection.RemoteIpAddress;
        if (ip is { IsIPv4MappedToIPv6: true })
        {
            ip = ip.MapToIPv4();
        }

        return new Infos
        {
            MachineName = Environment.MachineName,
            Environment = env.EnvironmentName,
            OsVersion = $"{Environment.OSVersion}",
            Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty,
            ProcessCount = Environment.ProcessorCount,
            ClientIP = ip?.ToString() ?? string.Empty
        };
    }
}
