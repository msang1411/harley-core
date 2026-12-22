using Blog.Domain.Entities;
using Blog.Domain.Slugs;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence;

public class BlogDbContext(DbContextOptions<BlogDbContext> options) : DbContext(options)
{
    public DbSet<AuthorProfile> AuthorProfiles => Set<AuthorProfile>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Tag> Tags => Set<Tag>();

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

        builder.Entity<Category>(e =>
        {
            e.ToTable("Categories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(Category.MaxNameLength).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(SlugGenerator.MaxLength).IsRequired();
            e.Property(x => x.Description).HasMaxLength(Category.MaxDescriptionLength);
            e.HasIndex(x => x.Slug).IsUnique();
        });

        builder.Entity<Tag>(e =>
        {
            e.ToTable("Tags");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(Tag.MaxNameLength).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(SlugGenerator.MaxLength).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
        });
    }
}