namespace BuildingBlocks.Common.Authorization;

/// <summary>
/// Keys of the apps in the platform. The same key is used in public paths
/// (/api/lazy-finance), in the activation endpoint and in role names.
/// </summary>
public static class AppKeys
{
    public const string Blog = "blog";
    public const string LazyFinance = "lazy-finance";
    public const string English = "english";
}

/// <summary>
/// Single source of truth for role names. Identity assigns roles; every other service only reads them.
/// </summary>
public static class AppRoles
{
    public const string SuperAdmin = "super-admin";

    public const string BlogMember = "blog-member";
    public const string BlogWriter = "blog-writer";
    public const string BlogAdmin = "blog-admin";

    public const string LazyFinanceMember = "lazy-finance-member";
    public const string EnglishMember = "english-member";

    public static readonly IReadOnlyList<string> All =
    [
        SuperAdmin,
        BlogMember, BlogWriter, BlogAdmin,
        LazyFinanceMember,
        EnglishMember
    ];

    public static readonly IReadOnlyDictionary<string, string> MemberRoleByApp =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [AppKeys.Blog] = BlogMember,
            [AppKeys.LazyFinance] = LazyFinanceMember,
            [AppKeys.English] = EnglishMember
        };
}