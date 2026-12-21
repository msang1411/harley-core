namespace Blog.Tests.Infrastructure;

[CollectionDefinition(Name)]
public sealed class BlogCollection : ICollectionFixture<BlogApiFactory>
{
    public const string Name = "Blog API";
}