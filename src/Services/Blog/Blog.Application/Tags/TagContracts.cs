namespace Blog.Application.Tags;

public sealed record TagDto(Guid Id, string Name, string Slug);

public sealed record SaveTagRequest(string Name);

public sealed record GetOrCreateTagResult(TagDto Tag, bool Created);