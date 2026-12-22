using BuildingBlocks.Common.Authorization;
using Identity.Application.Auth;
using Identity.Application.Common;
using Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using BuildingBlocks.Common.Outcomes;

namespace Identity.Application.Roles;

public sealed class RoleService(UserManager<ApplicationUser> userManager, ILogger<RoleService> logger)
    : IRoleService
{
    private static readonly Error UserNotFound =
        new(ErrorType.NotFound, "UserNotFound", "User not found.");

    public async Task<Result<UserDto>> ActivateAppAsync(Guid userId, string app)
    {
        if (!AppRoles.MemberRoleByApp.TryGetValue(app, out var memberRole))
        {
            return Result<UserDto>.Failure(new Error(ErrorType.NotFound, "UnknownApp", "Unknown app."));
        }

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result<UserDto>.Failure(UserNotFound);
        }

        if (!await userManager.IsInRoleAsync(user, memberRole))
        {
            var added = await userManager.AddToRoleAsync(user, memberRole);
            if (!added.Succeeded)
            {
                return Result<UserDto>.Failure(ToErrors(added));
            }

            logger.LogInformation("User {UserId} activated app {App} with role {Role}", user.Id, app, memberRole);
        }

        return Result<UserDto>.Success(await ToDtoAsync(user));
    }

    public async Task<Result<UserDto>> FindUserByEmailAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        return user is null
            ? Result<UserDto>.Failure(UserNotFound)
            : Result<UserDto>.Success(await ToDtoAsync(user));
    }

    public async Task<Result<UserDto>> AddRoleAsync(Guid actorId, Guid targetUserId, string role)
    {
        var invalid = ValidateManagedRole(role);
        if (invalid is not null)
        {
            return Result<UserDto>.Failure(invalid);
        }

        var user = await userManager.FindByIdAsync(targetUserId.ToString());
        if (user is null)
        {
            return Result<UserDto>.Failure(UserNotFound);
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var added = await userManager.AddToRoleAsync(user, role);
            if (!added.Succeeded)
            {
                return Result<UserDto>.Failure(ToErrors(added));
            }

            logger.LogWarning("AUDIT: role {Role} granted to user {TargetUserId} by {ActorUserId}",
                role, targetUserId, actorId);
        }

        return Result<UserDto>.Success(await ToDtoAsync(user));
    }

    public async Task<Result<UserDto>> RemoveRoleAsync(Guid actorId, Guid targetUserId, string role)
    {
        var invalid = ValidateManagedRole(role);
        if (invalid is not null)
        {
            return Result<UserDto>.Failure(invalid);
        }

        var user = await userManager.FindByIdAsync(targetUserId.ToString());
        if (user is null)
        {
            return Result<UserDto>.Failure(UserNotFound);
        }

        if (await userManager.IsInRoleAsync(user, role))
        {
            var removed = await userManager.RemoveFromRoleAsync(user, role);
            if (!removed.Succeeded)
            {
                return Result<UserDto>.Failure(ToErrors(removed));
            }

            logger.LogWarning("AUDIT: role {Role} removed from user {TargetUserId} by {ActorUserId}",
                role, targetUserId, actorId);
        }

        return Result<UserDto>.Success(await ToDtoAsync(user));
    }

    private static Error? ValidateManagedRole(string role)
    {
        if (role == AppRoles.SuperAdmin)
        {
            return new Error(ErrorType.Validation, "ProtectedRole",
                "The super-admin role cannot be changed through the API.");
        }

        return AppRoles.All.Contains(role)
            ? null
            : new Error(ErrorType.Validation, "UnknownRole", "Unknown role.");
    }

    private async Task<UserDto> ToDtoAsync(ApplicationUser user) =>
        user.ToDto(await userManager.GetRolesAsync(user));

    private static IEnumerable<Error> ToErrors(IdentityResult result) =>
        result.Errors.Select(e => new Error(ErrorType.Validation, e.Code, e.Description));
}