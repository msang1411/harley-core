using Blog.Domain.Entities;

namespace Blog.Application.Profiles;

public sealed class AuthorProfileService(IAuthorProfileStore store) : IAuthorProfileService
{
    public Task EnsureAsync(Guid userId, string displayName, CancellationToken ct = default)
    {
        var name = displayName.Trim();
        if (name.Length > AuthorProfile.MaxDisplayNameLength)
        {
            name = name[..AuthorProfile.MaxDisplayNameLength];
        }

        return store.EnsureAsync(userId, name, ct);
    }
}