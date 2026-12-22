namespace Blog.Domain.Entities;

public class Tag
{
    public const int MaxNameLength = 30;

    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}