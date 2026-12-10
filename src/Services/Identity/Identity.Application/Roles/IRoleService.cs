using Identity.Application.Auth;
using Identity.Application.Common;

namespace Identity.Application.Roles;

public interface IRoleService
{
    Task<Result<UserDto>> ActivateAppAsync(Guid userId, string app);

    Task<Result<UserDto>> FindUserByEmailAsync(string email);
    Task<Result<UserDto>> AddRoleAsync(Guid actorId, Guid targetUserId, string role);
    Task<Result<UserDto>> RemoveRoleAsync(Guid actorId, Guid targetUserId, string role);
}