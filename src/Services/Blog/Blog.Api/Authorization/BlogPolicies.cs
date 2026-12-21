using BuildingBlocks.Common.Authorization;

namespace Blog.Api.Authorization;

/// <summary>
/// Blog permissions expressed as policies. Higher roles inherit lower permissions
/// (writer can comment, admin can write), so users hold a single role. Super-admin passes
/// every policy through the shared bypass handler.
/// </summary>
public static class BlogPolicies
{
    public const string Comment = "blog.comment";
    public const string Write = "blog.write";
    public const string Moderate = "blog.moderate";

    public static IServiceCollection AddBlogAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(Comment, p => p.RequireRole(AppRoles.BlogMember, AppRoles.BlogWriter, AppRoles.BlogAdmin))
            .AddPolicy(Write, p => p.RequireRole(AppRoles.BlogWriter, AppRoles.BlogAdmin))
            .AddPolicy(Moderate, p => p.RequireRole(AppRoles.BlogAdmin));

        return services;
    }
}