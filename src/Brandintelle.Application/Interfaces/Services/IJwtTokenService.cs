using System.Security.Claims;
using Brandintelle.Application.DTOs.Auth;

namespace Brandintelle.Application.Interfaces.Services;

public interface IJwtTokenService
{
    Task<string> GenerateTokenAsync(TokenGenerationRequest request);
    Task<string> GenerateRefreshTokenAsync();
    Task<bool> ValidateTokenAsync(string token);
    ClaimsPrincipal? GetPrincipalFromToken(string token);
    Dictionary<string, object> Decode(string token);
}
