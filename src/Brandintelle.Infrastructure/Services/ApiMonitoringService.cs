using Microsoft.Extensions.Logging;
using AutoMapper;
using Brandintelle.Application.Interfaces.Services;
using Brandintelle.Application.Interfaces.Repositories;
using Brandintelle.Application.DTOs.Monitoring;
using Brandintelle.Persistence.Entities;

namespace Brandintelle.Infrastructure.Services;

public class ApiMonitoringService : IApiMonitoringService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<ApiMonitoringService> _logger;

    public ApiMonitoringService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<ApiMonitoringService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task LogApiCallAsync(ApiCallLogDto logEntry)
    {
        try
        {
            var entity = _mapper.Map<ApiCallLog>(logEntry);
            await _unitOfWork.Repository<ApiCallLog>().AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging API call");
        }
    }

    public async Task<List<ApiCallLogDto>> GetApiCallLogsAsync(DateTime? fromDate = null, DateTime? toDate = null, int pageSize = 100, int pageNumber = 1)
    {
        try
        {
            var repository = _unitOfWork.Repository<ApiCallLog>();
            var logs = await repository.GetAllAsync();
            
            if (fromDate.HasValue)
                logs = logs.Where(x => x.Timestamp >= fromDate.Value);
            
            if (toDate.HasValue)
                logs = logs.Where(x => x.Timestamp <= toDate.Value);

            var pagedLogs = logs
                .OrderByDescending(x => x.Timestamp)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return _mapper.Map<List<ApiCallLogDto>>(pagedLogs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting API call logs");
            return new List<ApiCallLogDto>();
        }
    }

    public async Task<object> GetApiMetricsAsync(DateTime? fromDate = null, DateTime? toDate = null)
    {
        try
        {
            var repository = _unitOfWork.Repository<ApiCallLog>();
            var logs = await repository.GetAllAsync();
            
            if (fromDate.HasValue)
                logs = logs.Where(x => x.Timestamp >= fromDate.Value);
            
            if (toDate.HasValue)
                logs = logs.Where(x => x.Timestamp <= toDate.Value);

            var metrics = new
            {
                TotalCalls = logs.Count(),
                AverageResponseTime = logs.Any() ? logs.Average(x => x.ResponseTimeMs) : 0,
                ErrorRate = logs.Any() ? (double)logs.Count(x => x.StatusCode >= 400) / logs.Count() * 100 : 0,
                TopEndpoints = logs.GroupBy(x => x.Endpoint)
                    .Select(g => new { Endpoint = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(10)
                    .ToList()
            };

            return metrics;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting API metrics");
            return new { };
        }
    }

    public async Task CleanupOldLogsAsync(int retentionDays = 30)
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);
            var repository = _unitOfWork.Repository<ApiCallLog>();
            var oldLogs = await repository.FindAsync(x => x.Timestamp < cutoffDate);
            
            repository.RemoveRange(oldLogs);
            await _unitOfWork.SaveChangesAsync();
            
            _logger.LogInformation("Cleaned up {Count} old API logs", oldLogs.Count());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up old API logs");
        }
    }
}
