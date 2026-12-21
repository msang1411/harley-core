namespace Blog.Tests;

[Collection(BlogCollection.Name)]
public sealed class AuthenticationTests(BlogApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Health_ReportsHealthy()
    {
        var response = await Client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutToken_ReturnsUnauthorized()
    {
        var response = await GetMeAsync(accessToken: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithValidToken_ReturnsTheCaller()
    {
        var userId = Guid.NewGuid();

        var me = await ReadMeAsync(await GetMeAsync(NewToken(userId, "Alice")));

        Assert.Equal(userId, me.UserId);
        Assert.Equal("Alice", me.DisplayName);
    }

    [Fact]
    public async Task Me_WithTokenForAnotherAudience_ReturnsUnauthorized()
    {
        var token = Factory.Tokens.CreateToken(Guid.NewGuid(), audience: "some-other-api");

        var response = await GetMeAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithExpiredToken_ReturnsUnauthorized()
    {
        var token = Factory.Tokens.CreateToken(Guid.NewGuid(), lifetime: TimeSpan.FromMinutes(-5));

        var response = await GetMeAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithTokenSignedByAnotherKey_ReturnsUnauthorized()
    {
        var token = Factory.Tokens.CreateToken(Guid.NewGuid(), signWithForeignKey: true);

        var response = await GetMeAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithTamperedSignature_ReturnsUnauthorized()
    {
        var parts = NewToken().Split('.');
        parts[2] = new string('A', parts[2].Length);

        var response = await GetMeAsync(string.Join('.', parts));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithTokenLackingADisplayName_ReturnsUnauthorized()
    {
        var response = await GetMeAsync(NewToken(displayName: null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}