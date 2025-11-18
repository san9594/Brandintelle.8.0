namespace Brandintelle.Application.DTOs.Auth;

public class Token
{
    public string access_token { get; set; } = string.Empty;
    public string expires_in { get; set; } = string.Empty;
}
