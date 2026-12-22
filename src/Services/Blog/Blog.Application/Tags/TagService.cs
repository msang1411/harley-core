using Blog.Application.Common;
using Blog.Domain.Entities;
using Blog.Domain.Slugs;
using BuildingBlocks.Common.Outcomes;

namespace Blog.Application.Tags;

public sealed class TagService(ITagStore store) : ITagService
{
    private const int DefaultLimit = 50;
    private const int MaxLimit = 100;

    private static readonly Error NotFound =
        new(ErrorType.NotFound, "TagNotFound", "Tag not found.");

    private static readonly Error AlreadyExists =
        new(ErrorType.Conflict, "TagExists", "A tag with the same name already exists.");

    public async Task<IReadOnlyList<TagDto>> SearchAsync(string? query, int? limit, CancellationToken ct = default)
    {
        string? prefix = null;
        if (!string.IsNullOrWhiteSpace(query))
        {
            prefix = SlugGenerator.Generate(query);
            if (prefix.Length == 0)
            {
                return [];
            }
        }

        var take = Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit);
        return (await store.SearchAsync(prefix, take, ct)).Select(ToDto).ToList();
    }

    /// <summary>
    /// Returns the tag that already has the same slug, or creates it. Safe under concurrent calls:
    /// the unique slug index picks a single winner and the losers return the winner's tag.
    /// </summary>
    public async Task<Result<GetOrCreateTagResult>> GetOrCreateAsync(SaveTagRequest request, CancellationToken ct = default)
    {
        var normalized = Normalize(request);
        if (!normalized.IsSuccess)
        {
            return Result<GetOrCreateTagResult>.Failure(normalized.Errors);
        }

        var (name, slug) = normalized.Value!;

        var existing = await store.FindBySlugAsync(slug, ct);
        if (existing is not null)
        {
            return Result<GetOrCreateTagResult>.Success(new GetOrCreateTagResult(ToDto(existing), false));
        }

        var tag = new Tag { Id = Guid.CreateVersion7(), Name = name, Slug = slug, CreatedAtUtc = DateTime.UtcNow };
        if (await store.AddAsync(tag, ct) == WriteOutcome.Success)
        {
            return Result<GetOrCreateTagResult>.Success(new GetOrCreateTagResult(ToDto(tag), true));
        }

        existing = await store.FindBySlugAsync(slug, ct);
        return existing is null
            ? Result<GetOrCreateTagResult>.Failure(AlreadyExists)
            : Result<GetOrCreateTagResult>.Success(new GetOrCreateTagResult(ToDto(existing), false));
    }

    public async Task<Result<TagDto>> RenameAsync(Guid id, SaveTagRequest request, CancellationToken ct = default)
    {
        var normalized = Normalize(request);
        if (!normalized.IsSuccess)
        {
            return Result<TagDto>.Failure(normalized.Errors);
        }

        var (name, slug) = normalized.Value!;
        var outcome = await store.UpdateAsync(id, name, slug, ct);

        return outcome switch
        {
            WriteOutcome.Success => Result<TagDto>.Success(new TagDto(id, name, slug)),
            WriteOutcome.NotFound => Result<TagDto>.Failure(NotFound),
            _ => Result<TagDto>.Failure(AlreadyExists)
        };
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct = default) =>
        await store.DeleteAsync(id, ct) == WriteOutcome.Success
            ? Result.Success()
            : Result.Failure(NotFound);

    private static Result<Fields> Normalize(SaveTagRequest request)
    {
        var name = request.Name.Trim();
        var slug = SlugGenerator.Generate(name);

        return slug.Length == 0
            ? Result<Fields>.Failure(
                new Error(ErrorType.Validation, "Name", "Name must contain at least one letter or digit."))
            : Result<Fields>.Success(new Fields(name, slug));
    }

    private static TagDto ToDto(Tag t) => new(t.Id, t.Name, t.Slug);

    private sealed record Fields(string Name, string Slug);
}