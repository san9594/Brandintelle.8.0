using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Brandintelle.Application.Interfaces.Services;
using Brandintelle.Infrastructure.Services;
using System.Reflection;

namespace Brandintelle.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Add AutoMapper for Infrastructure layer
        services.AddAutoMapper(Assembly.GetExecutingAssembly());

        // Register services
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPasswordHashingService, PasswordHashingService>();
        services.AddScoped<ICacheService, CacheService>();
        services.AddScoped<IApiMonitoringService, ApiMonitoringService>();

        // Register background services
        services.AddHostedService<MonitoringBackgroundService>();

        return services;
    }
}
