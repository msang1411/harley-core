using Npgsql;

namespace Blog.Infrastructure.Persistence;

internal static class PostgresErrors
{
    // SaveChanges wraps the PostgreSQL error in DbUpdateException while bulk updates may throw it
    // directly, so both shapes are checked.
    public static bool IsUniqueViolation(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
        || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}