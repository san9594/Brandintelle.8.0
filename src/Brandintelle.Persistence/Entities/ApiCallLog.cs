using Brandintelle.Shared;

namespace Brandintelle.Persistence.Entities;

public class ApiCallLog : BaseEntity
{
    public string Endpoint { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public long ResponseTimeMs { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string? UserAgent { get; set; }
    public string? IpAddress { get; set; }
    public string? UserId { get; set; }
    public string? RequestBody { get; set; }
    public string? ResponseBody { get; set; }
    public string? ErrorMessage { get; set; }
}
