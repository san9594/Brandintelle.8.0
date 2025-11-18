namespace Brandintelle.Application.DTOs.Auth;

public class MnetLoginParams
{
    public string AppCode { get; set; } = string.Empty;
    public string UserCode { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? access_taken_by { get; set; }
}
