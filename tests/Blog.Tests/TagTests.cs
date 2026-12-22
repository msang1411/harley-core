namespace Blog.Tests;

[Collection(BlogCollection.Name)]
public sealed class TagTests(BlogApiFactory factory) : ApiTestBase(factory)
{
    public static TheoryData<string> InvalidNames => new() { "", "   ", new string('a', 31), "!!!" };

    public static TheoryData<string[], HttpStatusCode> WhoCanCreate => new()
    {
        { Array.Empty<string>(), HttpStatusCode.Forbidden },
        { new[] { AppRoles.BlogMember }, HttpStatusCode.Forbidden },
        { new[] { AppRoles.BlogWriter }, HttpStatusCode.Created },
        { new[] { AppRoles.BlogAdmin }, HttpStatusCode.Created },
        { new[] { AppRoles.SuperAdmin }, HttpStatusCode.Created }
    };

    [Theory]
    [MemberData(nameof(WhoCanCreate))]
    public async Task Create_IsRestrictedToWriters(string[] roles, HttpStatusCode expected)
    {
        var response = await SendAsync(HttpMethod.Post, "/tags", NewToken(roles: roles),
            new SaveTagRequest($"Tag {UniqueSuffix()}"));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutToken_ReturnsUnauthorized()
    {
        var response = await SendAsync(HttpMethod.Post, "/tags", accessToken: null, body: new SaveTagRequest("Tag"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(InvalidNames))]
    public async Task Create_WithAnInvalidName_ReturnsValidationProblem(string name)
    {
        var response = await SendAsync(HttpMethod.Post, "/tags", WriterToken(), new SaveTagRequest(name));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.True(json.GetProperty("errors").TryGetProperty("Name", out _));
    }

    [Fact]
    public async Task Create_ReturnsCreatedFirst_ThenTheSameTagWithOk()
    {
        var name = $"Lập trình {UniqueSuffix()}";

        var first = await SendAsync(HttpMethod.Post, "/tags", WriterToken(), new SaveTagRequest(name));
        var second = await SendAsync(HttpMethod.Post, "/tags", WriterToken(), new SaveTagRequest(name));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var a = await first.Content.ReadFromJsonAsync<TagDto>();
        var b = await second.Content.ReadFromJsonAsync<TagDto>();
        Assert.NotNull(a);
        Assert.NotNull(b);
        Assert.Equal(a.Id, b.Id);
    }

    [Fact]
    public async Task Create_WithACaseAndDiacriticVariant_ReturnsTheExistingTagUnchanged()
    {
        var suffix = UniqueSuffix();
        var original = await CreateTagAsync($"Lập trình {suffix}");

        var response = await SendAsync(HttpMethod.Post, "/tags", WriterToken(), new SaveTagRequest($"LAP TRINH {suffix}"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tag = await response.Content.ReadFromJsonAsync<TagDto>();
        Assert.NotNull(tag);
        Assert.Equal(original.Id, tag.Id);
        Assert.Equal(original.Name, tag.Name);
    }

    [Fact]
    public async Task Create_WithConcurrentRequestsForTheSameName_CreatesOneTag()
    {
        var name = $"Tag {UniqueSuffix()}";

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 6)
                .Select(_ => SendAsync(HttpMethod.Post, "/tags", WriterToken(), new SaveTagRequest(name)))
                .ToArray());

        Assert.All(responses, r => Assert.True(r.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK));
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        var ids = await Task.WhenAll(responses.Select(async r => (await r.Content.ReadFromJsonAsync<TagDto>())!.Id));
        Assert.Single(ids.Distinct());
    }

    [Fact]
    public async Task Search_IsPublic_AndMatchesWithOrWithoutDiacritics()
    {
        var suffix = UniqueSuffix();
        var tag = await CreateTagAsync($"Lập trình {suffix}");

        foreach (var q in new[] { $"lập trình {suffix}", $"LAP TRINH {suffix[..6]}", $"lap-trinh-{suffix}" })
        {
            var tags = await Client.GetFromJsonAsync<List<TagDto>>($"/tags?q={Uri.EscapeDataString(q)}");

            Assert.NotNull(tags);
            Assert.Contains(tags, t => t.Id == tag.Id);
        }
    }

    [Theory]
    [InlineData("!!!")]
    [InlineData("zzz-no-such-tag")]
    public async Task Search_WithoutAMatch_ReturnsAnEmptyList(string query)
    {
        var tags = await Client.GetFromJsonAsync<List<TagDto>>($"/tags?q={Uri.EscapeDataString(query)}");

        Assert.NotNull(tags);
        Assert.Empty(tags);
    }

    [Fact]
    public async Task Search_RespectsTheLimit_AndOrdersBySlug()
    {
        var prefix = $"px{UniqueSuffix()}";
        foreach (var n in new[] { 3, 1, 2 })
        {
            await CreateTagAsync($"{prefix} {n}");
        }

        var limited = await Client.GetFromJsonAsync<List<TagDto>>($"/tags?q={prefix}&limit=2");
        var nonPositive = await Client.GetFromJsonAsync<List<TagDto>>($"/tags?q={prefix}&limit=-5");

        Assert.NotNull(limited);
        Assert.Equal([$"{prefix} 1", $"{prefix} 2"], limited.Select(t => t.Name));
        Assert.NotNull(nonPositive);
        Assert.Single(nonPositive);
    }

    [Fact]
    public async Task Rename_AsAdmin_UpdatesTheNameAndSlug()
    {
        var suffix = UniqueSuffix();
        var tag = await CreateTagAsync($"Old {suffix}");

        var response = await SendAsync(HttpMethod.Put, $"/tags/{tag.Id}", AdminToken(), new SaveTagRequest($"Đời sống {suffix}"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var renamed = await response.Content.ReadFromJsonAsync<TagDto>();
        Assert.NotNull(renamed);
        Assert.Equal(tag.Id, renamed.Id);
        Assert.Equal($"doi-song-{suffix}", renamed.Slug);
    }

    [Fact]
    public async Task Rename_ToTheNameOfAnotherTag_ReturnsConflict()
    {
        var suffix = UniqueSuffix();
        await CreateTagAsync($"First {suffix}");
        var second = await CreateTagAsync($"Second {suffix}");

        var response = await SendAsync(HttpMethod.Put, $"/tags/{second.Id}", AdminToken(), new SaveTagRequest($"first {suffix}"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Rename_UnknownTag_ReturnsNotFound()
    {
        var response = await SendAsync(HttpMethod.Put, $"/tags/{Guid.NewGuid()}", AdminToken(), new SaveTagRequest("Anything"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Rename_AsWriter_ReturnsForbidden()
    {
        var tag = await CreateTagAsync($"Tag {UniqueSuffix()}");

        var response = await SendAsync(HttpMethod.Put, $"/tags/{tag.Id}", WriterToken(), new SaveTagRequest("Renamed"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_AsAdmin_RemovesTheTag_AndASecondDeleteReturnsNotFound()
    {
        var tag = await CreateTagAsync($"Tag {UniqueSuffix()}");

        var first = await SendAsync(HttpMethod.Delete, $"/tags/{tag.Id}", AdminToken());
        var second = await SendAsync(HttpMethod.Delete, $"/tags/{tag.Id}", AdminToken());

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    [Fact]
    public async Task Delete_AsWriter_ReturnsForbidden()
    {
        var tag = await CreateTagAsync($"Tag {UniqueSuffix()}");

        var response = await SendAsync(HttpMethod.Delete, $"/tags/{tag.Id}", WriterToken());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}