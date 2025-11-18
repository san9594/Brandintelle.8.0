namespace Brandintelle.Application.DTOs.Monitoring;

public class MonitoringStatsRequest
{
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int? StatusCode { get; set; }
}

public class MonitoringCallsRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Endpoint { get; set; }
    public int? StatusCode { get; set; }
    public string? UserId { get; set; }
    public string? ErrorMessage { get; set; }
}

public class CleanupLogsRequest
{
    public int RetentionDays { get; set; } = 30;
}
