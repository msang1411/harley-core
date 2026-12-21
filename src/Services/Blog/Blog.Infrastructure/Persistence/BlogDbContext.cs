using Blog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence;

public class BlogDbContext(DbContextOptions<BlogDbContext> options) : DbContext(options)
{
    public DbSet<AuthorProfile> AuthorProfiles => Set<AuthorProfile>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("blog");

        builder.Entity<AuthorProfile>(e =>
        {
            e.ToTable("AuthorProfiles");
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).ValueGeneratedNever();
            e.Property(x => x.DisplayName).HasMaxLength(AuthorProfile.MaxDisplayNameLength).IsRequired();
        });
    }
}