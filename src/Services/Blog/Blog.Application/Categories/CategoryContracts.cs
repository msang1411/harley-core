namespace Blog.Application.Categories;

public sealed record CategoryDto(Guid Id, string Name, string Slug, string? Description);

public sealed record SaveCategoryRequest(string Name, string? Description);