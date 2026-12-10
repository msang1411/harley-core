using Microsoft.AspNetCore.Authorization;

namespace BuildingBlocks.Common.Authorization;

/// <summary>
/// Lets a super-admin satisfy every authorization requirement of every policy, so individual
/// policies do not each have to remember to include the super-admin role.
/// It cannot override an explicit context.Fail() from another handler.
/// Ownership checks written by hand in code are NOT covered; use IsSuperAdmin() there.
/// </summary>
public sealed class SuperAdminAuthorizationHandler : IAuthorizationHandler
{
    public Task HandleAsync(AuthorizationHandlerContext context)
    {
        if (context.User.IsInRole(AppRoles.SuperAdmin))
        {
            foreach (var requirement in context.PendingRequirements.ToList())
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}