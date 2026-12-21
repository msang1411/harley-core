using Blog.Application.Profiles;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence;

public sealed class AuthorProfileStore(BlogDbContext db) : IAuthorProfileStore
{
    /// <summary>
    /// Creates the profile on first use and refreshes the display name when it changed, in a single
    /// atomic upsert so concurrent first requests cannot collide. The WHERE clause makes it a no-op
    /// when the name is unchanged, so frequent calls do not cause writes.
    /// </summary>
    public async Task EnsureAsync(Guid userId, string displayName, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO blog."AuthorProfiles" ("UserId", "DisplayName", "CreatedAtUtc", "UpdatedAtUtc")
            VALUES ({userId}, {displayName}, {now}, {now})
            ON CONFLICT ("UserId") DO UPDATE
            SET "DisplayName" = EXCLUDED."DisplayName", "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc"
            WHERE blog."AuthorProfiles"."DisplayName" <> EXCLUDED."DisplayName"
            """, ct);
    }
}