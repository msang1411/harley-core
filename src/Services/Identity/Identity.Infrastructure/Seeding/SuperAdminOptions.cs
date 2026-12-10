namespace Identity.Infrastructure.Seeding;

/// <summary>
/// Credentials of the first super-admin. Provide them through user-secrets (local)
/// or environment variables (Docker). They are optional: when missing, no super-admin is created.
/// </summary>
public sealed class SuperAdminOptions
{
    public const string SectionName = "SuperAdmin";

    public string? Email { get; set; }
    public string? Password { get; set; }
    public string DisplayName { get; set; } = "Super Admin";
}