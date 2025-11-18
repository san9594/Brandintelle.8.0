using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Brandintelle.Application.Interfaces.Services;

namespace Brandintelle.Infrastructure.Services;

public class MonitoringBackgroundService : BackgroundService
{
    private readonly ILogger<MonitoringBackgroundService> _logger;
    private readonly IServiceProvider _serviceProvider;

    public MonitoringBackgroundService(ILogger<MonitoringBackgroundService> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var monitoringService = scope.ServiceProvider.GetRequiredService<IApiMonitoringService>();
                
                // Clean up old logs every 24 hours
                await monitoringService.CleanupOldLogsAsync(30);
                
                _logger.LogInformation("Monitoring cleanup completed at: {Time}", DateTimeOffset.Now);
                
                // Wait for 24 hours before next cleanup
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in monitoring background service");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); // Wait 5 minutes before retry
            }
        }
    }
}
