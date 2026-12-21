namespace Blog.Application.Profiles;

public interface IAuthorProfileStore
{
    Task EnsureAsync(Guid userId, string displayName, CancellationToken ct = default);
}