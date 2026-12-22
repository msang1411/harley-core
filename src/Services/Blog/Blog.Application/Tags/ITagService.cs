using BuildingBlocks.Common.Outcomes;

namespace Blog.Application.Tags;

public interface ITagService
{
    Task<IReadOnlyList<TagDto>> SearchAsync(string? query, int? limit, CancellationToken ct = default);
    Task<Result<GetOrCreateTagResult>> GetOrCreateAsync(SaveTagRequest request, CancellationToken ct = default);
    Task<Result<TagDto>> RenameAsync(Guid id, SaveTagRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken ct = default);
}