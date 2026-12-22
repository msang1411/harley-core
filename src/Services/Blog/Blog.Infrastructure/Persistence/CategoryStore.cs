using Blog.Application.Categories;
using Blog.Application.Common;
using Blog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence;

public sealed class CategoryStore(BlogDbContext db) : ICategoryStore
{
    public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken ct = default) =>
        await db.Categories.AsNoTracking().OrderBy(c => c.Slug).ToListAsync(ct);

    public async Task<WriteOutcome> AddAsync(Category category, CancellationToken ct = default)
    {
        db.Categories.Add(category);
        try
        {
            await db.SaveChangesAsync(ct);
            return WriteOutcome.Success;
        }
        catch (Exception ex) when (PostgresErrors.IsUniqueViolation(ex))
        {
            db.Entry(category).State = EntityState.Detached;
            return WriteOutcome.Conflict;
        }
    }

    public async Task<WriteOutcome> UpdateAsync(
        Guid id, string name, string slug, string? description, DateTime nowUtc, CancellationToken ct = default)
    {
        try
        {
            var rows = await db.Categories
                .Where(c => c.Id == id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(c => c.Name, name)
                    .SetProperty(c => c.Slug, slug)
                    .SetProperty(c => c.Description, description)
                    .SetProperty(c => c.UpdatedAtUtc, nowUtc), ct);

            return rows == 1 ? WriteOutcome.Success : WriteOutcome.NotFound;
        }
        catch (Exception ex) when (PostgresErrors.IsUniqueViolation(ex))
        {
            return WriteOutcome.Conflict;
        }
    }

    public async Task<WriteOutcome> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var rows = await db.Categories.Where(c => c.Id == id).ExecuteDeleteAsync(ct);
        return rows == 1 ? WriteOutcome.Success : WriteOutcome.NotFound;
    }
}