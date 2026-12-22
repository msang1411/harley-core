namespace Blog.Domain.Entities;

public class Category
{
    public const int MaxNameLength = 50;
    public const int MaxDescriptionLength = 300;

    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}