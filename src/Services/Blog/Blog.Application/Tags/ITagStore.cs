using Blog.Application.Common;
using Blog.Domain.Entities;

namespace Blog.Application.Tags;

public interface ITagStore
{
    Task<IReadOnlyList<Tag>> SearchAsync(string? slugPrefix, int limit, CancellationToken ct = default);
    Task<Tag?> FindBySlugAsync(string slug, CancellationToken ct = default);
    Task<WriteOutcome> AddAsync(Tag tag, CancellationToken ct = default);
    Task<WriteOutcome> UpdateAsync(Guid id, string name, string slug, CancellationToken ct = default);
    Task<WriteOutcome> DeleteAsync(Guid id, CancellationToken ct = default);
}