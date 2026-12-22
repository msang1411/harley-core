using Blog.Application.Categories;
using Blog.Application.Profiles;
using Blog.Application.Tags;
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
        services.AddScoped<ICategoryStore, CategoryStore>();
        services.AddScoped<ITagStore, TagStore>();
        return services;
    }
}