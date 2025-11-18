namespace Brandintelle.Application.DTOs.Auth;

public class TokenGenerationRequest
{
    public string UserCode { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string AgencyGroupID { get; set; } = string.Empty;
    public string ProfileName { get; set; } = string.Empty;
    public bool AllowConfidential { get; set; } = false;
    public bool AllowVendorConfidentialUpload { get; set; } = false;
    public List<string> Roles { get; set; } = new();
}
