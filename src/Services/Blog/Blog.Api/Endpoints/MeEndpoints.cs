using System.Security.Claims;
using Blog.Api.Authorization;
using Blog.Application.Profiles;
using BuildingBlocks.Common.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace Blog.Api.Endpoints;

public sealed record Permissions(bool CanComment, bool CanWrite, bool CanModerate);

public sealed record MeResponse(
    Guid UserId,
    string DisplayName,
    IReadOnlyList<string> Roles,
    Permissions Permissions);

public static class MeEndpoints
{
    public static IEndpointRouteBuilder MapMeEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/me", async (
                ClaimsPrincipal user,
                IAuthorizationService authorization,
                IAuthorProfileService profiles,
                CancellationToken ct) =>
            {
                var displayName = user.FindFirst(JwtClaimTypes.Name)?.Value;
                if (user.GetUserId() is not { } userId || string.IsNullOrWhiteSpace(displayName))
                {
                    return Results.Unauthorized();
                }

                var permissions = new Permissions(
                    await IsAllowedAsync(authorization, user, BlogPolicies.Comment),
                    await IsAllowedAsync(authorization, user, BlogPolicies.Write),
                    await IsAllowedAsync(authorization, user, BlogPolicies.Moderate));

                // Only users who activated the blog get a profile, so other apps' users leave no rows here.
                if (permissions.CanComment)
                {
                    await profiles.EnsureAsync(userId, displayName, ct);
                }

                var roles = user.FindAll(JwtClaimTypes.Role).Select(c => c.Value).ToList();
                return Results.Ok(new MeResponse(userId, displayName, roles, permissions));
            })
            .WithTags("Me")
            .RequireAuthorization();

        return app;
    }

    private static async Task<bool> IsAllowedAsync(
        IAuthorizationService authorization, ClaimsPrincipal user, string policy) =>
        (await authorization.AuthorizeAsync(user, policy)).Succeeded;
}