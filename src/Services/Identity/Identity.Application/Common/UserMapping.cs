using Identity.Application.Auth;
using Identity.Domain.Entities;

namespace Identity.Application.Common;

internal static class UserMapping
{
    public static UserDto ToDto(this ApplicationUser user, IEnumerable<string> roles) =>
        new(user.Id, user.Email!, user.DisplayName, roles.ToList());
}