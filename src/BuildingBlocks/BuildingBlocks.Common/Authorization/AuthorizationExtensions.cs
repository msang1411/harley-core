using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BuildingBlocks.Common.Authorization;

public static class AuthorizationExtensions
{
    /// <summary>
    /// Registers the handler that lets super-admin pass every policy.
    /// Safe to call more than once. AddJwtAuthentication calls it already.
    /// </summary>
    public static IServiceCollection AddSuperAdminBypass(this IServiceCollection services)
    {
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IAuthorizationHandler, SuperAdminAuthorizationHandler>());
        return services;
    }
}