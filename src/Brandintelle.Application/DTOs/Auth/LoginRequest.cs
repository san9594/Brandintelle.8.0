using System.ComponentModel.DataAnnotations;

namespace Brandintelle.Application.DTOs.Auth;

public class LoginRequest
{
    [Required(ErrorMessage = "Username is required")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "AppCode is required")]
    public string AppCode { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = false;
    public string? AccessTakenBy { get; set; }
}
