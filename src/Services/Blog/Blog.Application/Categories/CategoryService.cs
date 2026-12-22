using Blog.Application.Common;
using Blog.Domain.Entities;
using Blog.Domain.Slugs;
using BuildingBlocks.Common.Outcomes;

namespace Blog.Application.Categories;

public sealed class CategoryService(ICategoryStore store) : ICategoryService
{
    private static readonly Error NotFound =
        new(ErrorType.NotFound, "CategoryNotFound", "Category not found.");

    private static readonly Error AlreadyExists =
        new(ErrorType.Conflict, "CategoryExists", "A category with the same name already exists.");

    public async Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken ct = default) =>
        (await store.ListAsync(ct)).Select(ToDto).ToList();

    public async Task<Result<CategoryDto>> CreateAsync(SaveCategoryRequest request, CancellationToken ct = default)
    {
        var normalized = Normalize(request);
        if (!normalized.IsSuccess)
        {
            return Result<CategoryDto>.Failure(normalized.Errors);
        }

        var (name, slug, description) = normalized.Value!;
        var now = DateTime.UtcNow;
        var category = new Category
        {
            Id = Guid.CreateVersion7(),
            Name = name,
            Slug = slug,
            Description = description,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        return await store.AddAsync(category, ct) == WriteOutcome.Success
            ? Result<CategoryDto>.Success(ToDto(category))
            : Result<CategoryDto>.Failure(AlreadyExists);
    }

    public async Task<Result<CategoryDto>> UpdateAsync(Guid id, SaveCategoryRequest request, CancellationToken ct = default)
    {
        var normalized = Normalize(request);
        if (!normalized.IsSuccess)
        {
            return Result<CategoryDto>.Failure(normalized.Errors);
        }

        var (name, slug, description) = normalized.Value!;
        var outcome = await store.UpdateAsync(id, name, slug, description, DateTime.UtcNow, ct);

        return outcome switch
        {
            WriteOutcome.Success => Result<CategoryDto>.Success(new CategoryDto(id, name, slug, description)),
            WriteOutcome.NotFound => Result<CategoryDto>.Failure(NotFound),
            _ => Result<CategoryDto>.Failure(AlreadyExists)
        };
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct = default) =>
        await store.DeleteAsync(id, ct) == WriteOutcome.Success
            ? Result.Success()
            : Result.Failure(NotFound);

    private static Result<Fields> Normalize(SaveCategoryRequest request)
    {
        var name = request.Name.Trim();
        var slug = SlugGenerator.Generate(name);
        if (slug.Length == 0)
        {
            return Result<Fields>.Failure(
                new Error(ErrorType.Validation, "Name", "Name must contain at least one letter or digit."));
        }

        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        return Result<Fields>.Success(new Fields(name, slug, description));
    }

    private static CategoryDto ToDto(Category c) => new(c.Id, c.Name, c.Slug, c.Description);

    private sealed record Fields(string Name, string Slug, string? Description);
}