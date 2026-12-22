using Blog.Application.Common;
using Blog.Application.Tags;
using Blog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence;

public sealed class TagStore(BlogDbContext db) : ITagStore
{
    public async Task<IReadOnlyList<Tag>> SearchAsync(string? slugPrefix, int limit, CancellationToken ct = default)
    {
        var query = db.Tags.AsNoTracking();
        if (slugPrefix is not null)
        {
            query = query.Where(t => t.Slug.StartsWith(slugPrefix));
        }

        return await query.OrderBy(t => t.Slug).Take(limit).ToListAsync(ct);
    }

    public Task<Tag?> FindBySlugAsync(string slug, CancellationToken ct = default) =>
        db.Tags.AsNoTracking().FirstOrDefaultAsync(t => t.Slug == slug, ct);

    public async Task<WriteOutcome> AddAsync(Tag tag, CancellationToken ct = default)
    {
        db.Tags.Add(tag);
        try
        {
            await db.SaveChangesAsync(ct);
            return WriteOutcome.Success;
        }
        catch (Exception ex) when (PostgresErrors.IsUniqueViolation(ex))
        {
            db.Entry(tag).State = EntityState.Detached;
            return WriteOutcome.Conflict;
        }
    }

    public async Task<WriteOutcome> UpdateAsync(Guid id, string name, string slug, CancellationToken ct = default)
    {
        try
        {
            var rows = await db.Tags
                .Where(t => t.Id == id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.Name, name)
                    .SetProperty(t => t.Slug, slug), ct);

            return rows == 1 ? WriteOutcome.Success : WriteOutcome.NotFound;
        }
        catch (Exception ex) when (PostgresErrors.IsUniqueViolation(ex))
        {
            return WriteOutcome.Conflict;
        }
    }

    public async Task<WriteOutcome> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var rows = await db.Tags.Where(t => t.Id == id).ExecuteDeleteAsync(ct);
        return rows == 1 ? WriteOutcome.Success : WriteOutcome.NotFound;
    }
}