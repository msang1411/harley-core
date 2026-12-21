using Blog.Application.Profiles;
using Blog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Blog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<BlogDbContext>(o => o.UseNpgsql(connectionString));
        services.AddScoped<IAuthorProfileStore, AuthorProfileStore>();
        return services;
    }
}