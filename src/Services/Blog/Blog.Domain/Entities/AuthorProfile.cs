namespace Blog.Domain.Entities;

public class AuthorProfile
{
    public const int MaxDisplayNameLength = 100;

    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}