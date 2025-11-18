using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Brandintelle.Application.Interfaces.Services;
using Brandintelle.Application.DTOs.Monitoring;
using Brandintelle.Shared.Response;

namespace Brandintelle.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MonitoringController : ControllerBase
{
    private readonly IApiMonitoringService _monitoringService;
    private readonly ILogger<MonitoringController> _logger;

    public MonitoringController(
        IApiMonitoringService monitoringService,
        ILogger<MonitoringController> logger)
    {
        _monitoringService = monitoringService;
        _logger = logger;
    }

    [HttpPost("api-calls")]
    public async Task<IActionResult> GetApiCalls([FromBody] MonitoringCallsRequest request)
    {
        try
        {
            var result = await _monitoringService.GetApiCallLogsAsync(
                request.StartDate ?? DateTime.UtcNow.AddDays(-7),
                request.EndDate ?? DateTime.UtcNow,
                request.PageSize,
                request.Page);

            return Ok(CommonResponse<IEnumerable<ApiCallLogDto>>.SuccessResult(result, "API calls retrieved successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving API call logs");
            return StatusCode(500, CommonResponse<IEnumerable<ApiCallLogDto>>.ErrorResult("An error occurred while retrieving API calls", 500));
        }
    }

    [HttpPost("metrics")]
    public async Task<IActionResult> GetMetrics([FromBody] MonitoringStatsRequest request)
    {
        try
        {
            var metrics = await _monitoringService.GetApiMetricsAsync(
                request.StartDate ?? DateTime.UtcNow.AddDays(-1),
                request.EndDate ?? DateTime.UtcNow);

            return Ok(CommonResponse<object>.SuccessResult(metrics, "Metrics retrieved successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving metrics");
            return StatusCode(500, CommonResponse<object>.ErrorResult("An error occurred while retrieving metrics", 500));
        }
    }

    [HttpGet("dashboard-ui")]
    [AllowAnonymous]
    public IActionResult GetDashboardUI()
    {
        var html = GetDashboardHtml();
        return Content(html, "text/html");
    }

    private string GetDashboardHtml()
    {
        return """
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>BrandIntelle API - Monitoring Dashboard</title>
    <style>
        * { margin: 0; padding: 0; box-sizing: border-box; }
        body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background: #f5f5f5; }
        .header { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 20px; text-align: center; }
        .container { max-width: 1200px; margin: 20px auto; padding: 0 20px; }
        .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(250px, 1fr)); gap: 20px; margin-bottom: 30px; }
        .stat-card { background: white; padding: 20px; border-radius: 10px; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }
        .stat-value { font-size: 2em; font-weight: bold; color: #667eea; }
        .stat-label { color: #666; margin-top: 5px; }
        .chart-container { background: white; padding: 20px; border-radius: 10px; box-shadow: 0 2px 10px rgba(0,0,0,0.1); margin-bottom: 20px; }
        .logs-table { width: 100%; border-collapse: collapse; margin-top: 10px; }
        .logs-table th, .logs-table td { padding: 10px; text-align: left; border-bottom: 1px solid #ddd; }
        .logs-table th { background: #f8f9fa; }
        .status-success { color: #28a745; }
        .status-error { color: #dc3545; }
        .refresh-btn { background: #667eea; color: white; border: none; padding: 10px 20px; border-radius: 5px; cursor: pointer; margin-bottom: 20px; }
        .refresh-btn:hover { background: #5a6fd8; }
    </style>
</head>
<body>
    <div class="header">
        <h1>🚀 BrandIntelle API Monitoring Dashboard</h1>
        <p>Real-time API Performance & Analytics</p>
    </div>
    
    <div class="container">
        <button class="refresh-btn" onclick="refreshData()">🔄 Refresh Data</button>
        
        <div class="stats-grid" id="statsGrid">
            <div class="stat-card">
                <div class="stat-value" id="totalCalls">Loading...</div>
                <div class="stat-label">Total API Calls</div>
            </div>
            <div class="stat-card">
                <div class="stat-value" id="avgResponseTime">Loading...</div>
                <div class="stat-label">Avg Response Time (ms)</div>
            </div>
            <div class="stat-card">
                <div class="stat-value" id="successRate">Loading...</div>
                <div class="stat-label">Success Rate (%)</div>
            </div>
            <div class="stat-card">
                <div class="stat-value" id="errorCount">Loading...</div>
                <div class="stat-label">Errors (24h)</div>
            </div>
        </div>
        
        <div class="chart-container">
            <h3>📊 Recent API Calls</h3>
            <table class="logs-table" id="recentCalls">
                <thead>
                    <tr>
                        <th>Time</th>
                        <th>Method</th>
                        <th>Endpoint</th>
                        <th>Status</th>
                        <th>Response Time</th>
                        <th>User</th>
                    </tr>
                </thead>
                <tbody id="callsTableBody">
                    <tr><td colspan="6">Loading...</td></tr>
                </tbody>
            </table>
        </div>
    </div>

    <script>
        async function fetchStats() {
            try {
                const response = await fetch('/api/monitoring/stats');
                const data = await response.json();
                return data.data || {};
            } catch (error) {
                console.error('Error fetching stats:', error);
                return {};
            }
        }

        async function fetchRecentCalls() {
            try {
                const response = await fetch('/api/monitoring/calls?pageSize=20');
                const data = await response.json();
                return data.data || [];
            } catch (error) {
                console.error('Error fetching calls:', error);
                return [];
            }
        }

        function updateStats(stats) {
            document.getElementById('totalCalls').textContent = stats.totalCalls || '0';
            document.getElementById('avgResponseTime').textContent = Math.round(stats.avgResponseTime || 0);
            document.getElementById('successRate').textContent = Math.round(stats.successRate || 0);
            document.getElementById('errorCount').textContent = stats.errorCount || '0';
        }

        function updateRecentCalls(calls) {
            const tbody = document.getElementById('callsTableBody');
            if (!calls || calls.length === 0) {
                tbody.innerHTML = '<tr><td colspan="6">No recent calls</td></tr>';
                return;
            }

            tbody.innerHTML = calls.map(call => {
                const statusClass = call.statusCode >= 200 && call.statusCode < 300 ? 'status-success' : 'status-error';
                const time = new Date(call.timestamp).toLocaleTimeString();
                return `
                    <tr>
                        <td>${time}</td>
                        <td>${call.method}</td>
                        <td>${call.endpoint}</td>
                        <td class="${statusClass}">${call.statusCode}</td>
                        <td>${call.responseTimeMs}ms</td>
                        <td>${call.userId || 'Anonymous'}</td>
                    </tr>
                `;
            }).join('');
        }

        async function refreshData() {
            document.querySelector('.refresh-btn').textContent = '🔄 Refreshing...';
            
            const [stats, calls] = await Promise.all([
                fetchStats(),
                fetchRecentCalls()
            ]);
            
            updateStats(stats);
            updateRecentCalls(calls);
            
            document.querySelector('.refresh-btn').textContent = '🔄 Refresh Data';
        }

        // Initial load and auto-refresh
        refreshData();
        setInterval(refreshData, 30000); // Refresh every 30 seconds
    </script>
</body>
</html>
""";
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        try
        {
            var stats = await _monitoringService.GetApiMetricsAsync();
            return Ok(CommonResponse<object>.SuccessResult(stats, "Statistics retrieved successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving statistics");
            return StatusCode(500, CommonResponse<object>.ErrorResult("An error occurred while retrieving statistics", 500));
        }
    }

    /// <summary>
    /// Get API call logs with filtering and pagination
    /// </summary>
    /// <param name="request">Request parameters for filtering calls</param>
    /// <returns>Paginated list of API calls</returns>
    [HttpPost("calls")]
    public async Task<IActionResult> GetCalls([FromBody] MonitoringCallsRequest request)
    {
        try
        {
            var calls = await _monitoringService.GetApiCallLogsAsync(
                request.StartDate ?? DateTime.UtcNow.AddDays(-1),
                request.EndDate ?? DateTime.UtcNow,
                request.PageSize,
                request.Page);

            return Ok(CommonResponse<IEnumerable<ApiCallLogDto>>.SuccessResult(calls, "API calls retrieved successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving API calls");
            return StatusCode(500, CommonResponse<IEnumerable<ApiCallLogDto>>.ErrorResult("An error occurred while retrieving API calls", 500));
        }
    }

    /// <summary>
    /// Get API error logs with filtering and pagination
    /// </summary>
    /// <param name="request">Request parameters for filtering errors</param>
    /// <returns>Paginated list of API errors</returns>
    [HttpPost("errors")]
    public async Task<IActionResult> GetErrors([FromBody] MonitoringCallsRequest request)
    {
        try
        {
            // Get calls with error status codes (400+)
            var allCalls = await _monitoringService.GetApiCallLogsAsync(
                request.StartDate ?? DateTime.UtcNow.AddDays(-1),
                request.EndDate ?? DateTime.UtcNow,
                1000, // Get more to filter
                1);

            var errorCalls = allCalls.Where(c => c.StatusCode >= 400);

            // Apply error message filter if provided
            if (!string.IsNullOrEmpty(request.ErrorMessage))
            {
                errorCalls = errorCalls.Where(c => c.ErrorMessage != null &&
                    c.ErrorMessage.Contains(request.ErrorMessage, StringComparison.OrdinalIgnoreCase));
            }

            var pagedErrors = errorCalls.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize);

            return Ok(CommonResponse<IEnumerable<ApiCallLogDto>>.SuccessResult(pagedErrors, "Error logs retrieved successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving error logs");
            return StatusCode(500, CommonResponse<IEnumerable<ApiCallLogDto>>.ErrorResult("An error occurred while retrieving error logs", 500));
        }
    }

    /// <summary>
    /// Cleanup old API logs based on retention policy
    /// </summary>
    /// <param name="request">Cleanup request with retention days</param>
    /// <returns>Cleanup result</returns>
    [HttpPost("cleanup")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CleanupOldLogs([FromBody] CleanupLogsRequest request)
    {
        try
        {
            await _monitoringService.CleanupOldLogsAsync(request.RetentionDays);
            return Ok(CommonResponse<string>.SuccessResult("Success", $"Cleanup completed. Logs older than {request.RetentionDays} days have been removed."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during log cleanup");
            return StatusCode(500, CommonResponse<string>.ErrorResult("An error occurred during log cleanup", 500));
        }
    }
}
