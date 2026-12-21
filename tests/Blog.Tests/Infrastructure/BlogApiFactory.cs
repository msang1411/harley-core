using Blog.Domain.Entities;
using Blog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Blog.Tests.Infrastructure;

public sealed class BlogApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly string[] OverriddenVariables =
    [
        "ConnectionStrings__Default",
        "Database__AutoMigrate",
        "Jwt__Issuer",
        "Jwt__Audience",
        "Jwt__MetadataAddress",
        "Jwt__RequireHttpsMetadata"
    ];

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:17")
        .Build();

    public TestJwtIssuer Tokens { get; } = new();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Environment variables because Program.cs reads configuration eagerly, before the test host can override it.
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", _postgres.GetConnectionString());
        Environment.SetEnvironmentVariable("Database__AutoMigrate", "true");
        Environment.SetEnvironmentVariable("Jwt__Issuer", TestJwtIssuer.Issuer);
        Environment.SetEnvironmentVariable("Jwt__Audience", TestJwtIssuer.Audience);
        Environment.SetEnvironmentVariable("Jwt__MetadataAddress", TestJwtIssuer.MetadataAddress);
        Environment.SetEnvironmentVariable("Jwt__RequireHttpsMetadata", "false");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
            services.Configure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme,
                options => options.BackchannelHttpHandler = Tokens.CreateBackchannelHandler()));
    }

    public async Task<AuthorProfile?> FindProfileAsync(Guid userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BlogDbContext>();
        return await db.AuthorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);
    }

    public async Task<int> CountProfilesAsync(Guid userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BlogDbContext>();
        return await db.AuthorProfiles.CountAsync(p => p.UserId == userId);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        Tokens.Dispose();

        foreach (var variable in OverriddenVariables)
        {
            Environment.SetEnvironmentVariable(variable, null);
        }
    }
}