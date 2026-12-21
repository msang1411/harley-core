namespace Blog.Tests.Infrastructure;

public abstract class ApiTestBase(BlogApiFactory factory)
{
    protected BlogApiFactory Factory { get; } = factory;
    protected HttpClient Client { get; } = factory.CreateClient();

    protected string NewToken(
        Guid? userId = null,
        string? displayName = "Test User",
        IEnumerable<string>? roles = null) =>
        Factory.Tokens.CreateToken(userId ?? Guid.NewGuid(), displayName, roles);

    protected Task<HttpResponseMessage> GetMeAsync(string? accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/me");
        if (accessToken is not null)
        {
            request.Headers.Authorization = new("Bearer", accessToken);
        }

        return Client.SendAsync(request);
    }

    protected static async Task<MeResponse> ReadMeAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<MeResponse>();
        Assert.NotNull(me);
        return me;
    }
}