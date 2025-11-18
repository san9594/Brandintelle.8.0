using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Brandintelle.Persistence.Context;
using Brandintelle.Shared.Response;
using System.Reflection;
using System.Diagnostics;

namespace Brandintelle.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<HealthController> _logger;

    public HealthController(ApplicationDbContext context, ILogger<HealthController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetHealth()
    {
        try
        {
            var healthStatus = new
            {
                Status = "Healthy",
                Timestamp = DateTime.UtcNow,
                Version = GetVersion(),
                Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown",
                Uptime = GetUptime(),
                Checks = await PerformHealthChecks()
            };

            return Ok(CommonResponse<object>.SuccessResult(healthStatus, "Health check completed successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check failed");

            var unhealthyStatus = new
            {
                Status = "Unhealthy",
                Timestamp = DateTime.UtcNow,
                Version = GetVersion(),
                Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown",
                Error = ex.Message
            };

            return StatusCode(503, CommonResponse<object>.ErrorResult("Health check failed", 503));
        }
    }

    [HttpGet("ready")]
    [AllowAnonymous]
    public async Task<IActionResult> GetReadiness()
    {
        try
        {
            // Check if the application is ready to serve requests
            var readinessChecks = await PerformReadinessChecks();

            var allHealthy = readinessChecks.All(check => check.Value.ToString() == "Healthy");

            var readinessStatus = new
            {
                Status = allHealthy ? "Ready" : "Not Ready",
                Timestamp = DateTime.UtcNow,
                Checks = readinessChecks
            };

            if (allHealthy)
            {
                return Ok(CommonResponse<object>.SuccessResult(readinessStatus, "Application is ready"));
            }
            else
            {
                return StatusCode(503, CommonResponse<object>.ErrorResult("Application is not ready", 503));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Readiness check failed");
            return StatusCode(503, CommonResponse<object>.ErrorResult("Readiness check failed", 503));
        }
    }

    [HttpGet("live")]
    [AllowAnonymous]
    public IActionResult GetLiveness()
    {
        // Simple liveness check - if this endpoint responds, the application is alive
        var livenessStatus = new
        {
            Status = "Alive",
            Timestamp = DateTime.UtcNow,
            ProcessId = Environment.ProcessId,
            MachineName = Environment.MachineName
        };

        return Ok(CommonResponse<object>.SuccessResult(livenessStatus, "Application is alive"));
    }

    [HttpGet("detailed")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetDetailedHealth()
    {
        try
        {
            var detailedHealth = new
            {
                Application = new
                {
                    Status = "Healthy",
                    Version = GetVersion(),
                    Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown",
                    StartTime = GetStartTime(),
                    Uptime = GetUptime(),
                    ProcessId = Environment.ProcessId,
                    MachineName = Environment.MachineName,
                    WorkingSet = GC.GetTotalMemory(false),
                    GCCollections = new
                    {
                        Gen0 = GC.CollectionCount(0),
                        Gen1 = GC.CollectionCount(1),
                        Gen2 = GC.CollectionCount(2)
                    }
                },
                Dependencies = await PerformHealthChecks(),
                Timestamp = DateTime.UtcNow
            };

            return Ok(CommonResponse<object>.SuccessResult(detailedHealth, "Detailed health check completed"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Detailed health check failed");
            return StatusCode(500, CommonResponse<object>.ErrorResult("Detailed health check failed", 500));
        }
    }

    private async Task<Dictionary<string, object>> PerformHealthChecks()
    {
        var checks = new Dictionary<string, object>();

        // Database connectivity check
        try
        {
            var canConnect = await _context.Database.CanConnectAsync();
            checks["Database"] = canConnect ? "Healthy" : "Unhealthy";

            if (canConnect)
            {
                // Additional database checks
                var userCount = await _context.Sec_UserMaster.CountAsync();
                checks["DatabaseUserCount"] = userCount;
            }
        }
        catch (Exception ex)
        {
            checks["Database"] = $"Unhealthy: {ex.Message}";
        }

        // Memory check
        try
        {
            var totalMemory = GC.GetTotalMemory(false);
            checks["Memory"] = new
            {
                Status = totalMemory < 500_000_000 ? "Healthy" : "Warning", // 500MB threshold
                TotalMemoryBytes = totalMemory,
                TotalMemoryMB = Math.Round(totalMemory / 1024.0 / 1024.0, 2)
            };
        }
        catch (Exception ex)
        {
            checks["Memory"] = $"Unhealthy: {ex.Message}";
        }

        return checks;
    }

    private async Task<Dictionary<string, object>> PerformReadinessChecks()
    {
        var checks = new Dictionary<string, object>();

        // Database readiness
        try
        {
            var canConnect = await _context.Database.CanConnectAsync();
            if (canConnect)
            {
                // Try a simple query to ensure database is ready
                await _context.Sec_UserMaster.Take(1).ToListAsync();
                checks["Database"] = "Healthy";
            }
            else
            {
                checks["Database"] = "Unhealthy";
            }
        }
        catch (Exception ex)
        {
            checks["Database"] = $"Unhealthy: {ex.Message}";
        }

        // Add other readiness checks as needed
        checks["Configuration"] = "Healthy"; // Add actual configuration checks

        return checks;
    }

    private string GetVersion()
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version;
            return version?.ToString() ?? "Unknown";
        }
        catch
        {
            return "Unknown";
        }
    }

    private DateTime GetStartTime()
    {
        try
        {
            return Process.GetCurrentProcess().StartTime;
        }
        catch
        {
            return DateTime.UtcNow;
        }
    }

    private TimeSpan GetUptime()
    {
        try
        {
            return DateTime.UtcNow - GetStartTime();
        }
        catch
        {
            return TimeSpan.Zero;
        }
    }
}
