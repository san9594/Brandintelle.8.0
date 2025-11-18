using Brandintelle.Application.DTOs.Auth;

namespace Brandintelle.Application.Interfaces.Services;

public interface IAuthenticationService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<bool> ValidateTokenAsync(string token);
    Task<LoginResponse> RefreshTokenAsync(string refreshToken);
    Task<bool> LogoutAsync(string userId);
    Task<bool> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
    Task<Dictionary<string, object>> AuthenticateAsync(AuthenticationModelVm authentication, bool authenticateWithModuleRights);
}
