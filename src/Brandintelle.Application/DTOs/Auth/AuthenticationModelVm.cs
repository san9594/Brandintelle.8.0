namespace Brandintelle.Application.DTOs.Auth;

public class AuthenticationModelVm
{
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string AppCode { get; set; } = string.Empty;
    public string UserCode { get; set; } = string.Empty;
    public int UserID { get; set; }
    public string? accessTakenBy { get; set; }
    public bool confidentialSettingUpdate { get; set; }
    public bool allowVendorConfidentialUpload { get; set; }
}
