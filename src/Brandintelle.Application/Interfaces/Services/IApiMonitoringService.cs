using Brandintelle.Application.DTOs.Monitoring;

namespace Brandintelle.Application.Interfaces.Services;

public interface IApiMonitoringService
{
    Task LogApiCallAsync(ApiCallLogDto logEntry);
    Task<List<ApiCallLogDto>> GetApiCallLogsAsync(DateTime? fromDate = null, DateTime? toDate = null, int pageSize = 100, int pageNumber = 1);
    Task<object> GetApiMetricsAsync(DateTime? fromDate = null, DateTime? toDate = null);
    Task CleanupOldLogsAsync(int retentionDays = 30);
}
