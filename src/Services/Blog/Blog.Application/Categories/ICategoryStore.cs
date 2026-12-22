using Blog.Application.Common;
using Blog.Domain.Entities;

namespace Blog.Application.Categories;

public interface ICategoryStore
{
    Task<IReadOnlyList<Category>> ListAsync(CancellationToken ct = default);
    Task<WriteOutcome> AddAsync(Category category, CancellationToken ct = default);
    Task<WriteOutcome> UpdateAsync(
        Guid id, string name, string slug, string? description, DateTime nowUtc, CancellationToken ct = default);
    Task<WriteOutcome> DeleteAsync(Guid id, CancellationToken ct = default);
}