namespace Blog.Tests;

[Collection(BlogCollection.Name)]
public sealed class AuthorProfileTests(BlogApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Me_ForAMember_CreatesTheProfile()
    {
        var userId = Guid.NewGuid();

        await ReadMeAsync(await GetMeAsync(NewToken(userId, "Alice", [AppRoles.BlogMember])));

        var profile = await Factory.FindProfileAsync(userId);
        Assert.NotNull(profile);
        Assert.Equal("Alice", profile.DisplayName);
    }

    [Fact]
    public async Task Me_ForAUserWhoNeverActivatedTheBlog_CreatesNoProfile()
    {
        var userId = Guid.NewGuid();

        await ReadMeAsync(await GetMeAsync(NewToken(userId, "Alice", [AppRoles.LazyFinanceMember])));

        Assert.Equal(0, await Factory.CountProfilesAsync(userId));
    }

    [Fact]
    public async Task Me_WhenTheDisplayNameChanges_UpdatesTheProfile()
    {
        var userId = Guid.NewGuid();
        await ReadMeAsync(await GetMeAsync(NewToken(userId, "Alice", [AppRoles.BlogMember])));

        await ReadMeAsync(await GetMeAsync(NewToken(userId, "Alice Renamed", [AppRoles.BlogMember])));

        var profile = await Factory.FindProfileAsync(userId);
        Assert.NotNull(profile);
        Assert.Equal("Alice Renamed", profile.DisplayName);
    }

    [Fact]
    public async Task Me_WhenNothingChanged_DoesNotWriteAgain()
    {
        var userId = Guid.NewGuid();
        var token = NewToken(userId, "Alice", [AppRoles.BlogMember]);

        await ReadMeAsync(await GetMeAsync(token));
        var first = await Factory.FindProfileAsync(userId);
        await ReadMeAsync(await GetMeAsync(token));
        var second = await Factory.FindProfileAsync(userId);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(first.UpdatedAtUtc, second.UpdatedAtUtc);
    }

    [Fact]
    public async Task Me_WithConcurrentFirstRequests_CreatesExactlyOneProfile()
    {
        var userId = Guid.NewGuid();
        var token = NewToken(userId, "Alice", [AppRoles.BlogMember]);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => GetMeAsync(token)).ToArray());

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(1, await Factory.CountProfilesAsync(userId));
    }

    [Fact]
    public async Task Me_WithAVeryLongDisplayName_StoresATruncatedName()
    {
        var userId = Guid.NewGuid();

        await ReadMeAsync(await GetMeAsync(NewToken(userId, new string('a', 150), [AppRoles.BlogMember])));

        var profile = await Factory.FindProfileAsync(userId);
        Assert.NotNull(profile);
        Assert.Equal(100, profile.DisplayName.Length);
    }
}