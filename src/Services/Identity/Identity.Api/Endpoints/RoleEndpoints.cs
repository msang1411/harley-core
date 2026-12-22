using System.Security.Claims;
using BuildingBlocks.Common.Authentication;
using BuildingBlocks.Common.Authorization;
using Identity.Api.Authorization;
using BuildingBlocks.Common.Http;
using Identity.Application.Roles;

namespace Identity.Api.Endpoints;

public static class RoleEndpoints
{
    public static IEndpointRouteBuilder MapRoleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/auth/apps/{appKey}/activate",
                async (string appKey, ClaimsPrincipal principal, IRoleService roles) =>
                {
                    if (principal.GetUserId() is not { } userId)
                    {
                        return Results.Unauthorized();
                    }

                    var result = await roles.ActivateAppAsync(userId, appKey);
                    return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
                })
            .WithTags("Roles")
            .RequireAuthorization();

        var admin = endpoints.MapGroup("/auth")
            .WithTags("Role management")
            .RequireAuthorization(AuthPolicies.SuperAdmin);

        admin.MapGet("/roles", () => Results.Ok(AppRoles.All));

        admin.MapGet("/users", async (string email, IRoleService roles) =>
        {
            var result = await roles.FindUserByEmailAsync(email);
            return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
        });

        admin.MapPut("/users/{userId:guid}/roles/{role}",
            async (Guid userId, string role, ClaimsPrincipal principal, IRoleService roles) =>
            {
                if (principal.GetUserId() is not { } actorId)
                {
                    return Results.Unauthorized();
                }

                var result = await roles.AddRoleAsync(actorId, userId, role);
                return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
            });

        admin.MapDelete("/users/{userId:guid}/roles/{role}",
            async (Guid userId, string role, ClaimsPrincipal principal, IRoleService roles) =>
            {
                if (principal.GetUserId() is not { } actorId)
                {
                    return Results.Unauthorized();
                }

                var result = await roles.RemoveRoleAsync(actorId, userId, role);
                return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
            });

        return endpoints;
    }
}