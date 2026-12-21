namespace Blog.Application.Profiles;

public interface IAuthorProfileService
{
    Task EnsureAsync(Guid userId, string displayName, CancellationToken ct = default);
}