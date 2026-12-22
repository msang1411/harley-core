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

    protected string AdminToken() => NewToken(roles: [AppRoles.BlogAdmin]);
    protected string WriterToken() => NewToken(roles: [AppRoles.BlogWriter]);
    protected string MemberToken() => NewToken(roles: [AppRoles.BlogMember]);

    protected static string UniqueSuffix() => Guid.NewGuid().ToString("N")[..12];

    protected Task<HttpResponseMessage> GetMeAsync(string? accessToken) =>
        SendAsync(HttpMethod.Get, "/me", accessToken);

    protected async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string url, string? accessToken = null, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (accessToken is not null)
        {
            request.Headers.Authorization = new("Bearer", accessToken);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Client.SendAsync(request);
    }

    protected async Task<CategoryDto> CreateCategoryAsync(string name, string? description = null)
    {
        var response = await SendAsync(HttpMethod.Post, "/categories", AdminToken(), new SaveCategoryRequest(name, description));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var category = await response.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.NotNull(category);
        return category;
    }

    protected async Task<TagDto> CreateTagAsync(string name)
    {
        var response = await SendAsync(HttpMethod.Post, "/tags", WriterToken(), new SaveTagRequest(name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var tag = await response.Content.ReadFromJsonAsync<TagDto>();
        Assert.NotNull(tag);
        return tag;
    }

    protected static async Task<MeResponse> ReadMeAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<MeResponse>();
        Assert.NotNull(me);
        return me;
    }

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(text);
        return document.RootElement.Clone();
    }
}