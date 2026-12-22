namespace Blog.Tests;

[Collection(BlogCollection.Name)]
public sealed class CategoryTests(BlogApiFactory factory) : ApiTestBase(factory)
{
    public static TheoryData<string> InvalidNames => new() { "", "   ", new string('a', 51), "!!!" };

    public static TheoryData<string[], HttpStatusCode> WhoCanManage => new()
    {
        { Array.Empty<string>(), HttpStatusCode.Forbidden },
        { new[] { AppRoles.BlogMember }, HttpStatusCode.Forbidden },
        { new[] { AppRoles.BlogWriter }, HttpStatusCode.Forbidden },
        { new[] { AppRoles.BlogAdmin }, HttpStatusCode.Created },
        { new[] { AppRoles.SuperAdmin }, HttpStatusCode.Created }
    };

    [Fact]
    public async Task Create_AsAdmin_ReturnsTheCategoryWithAVietnameseAwareSlug()
    {
        var suffix = UniqueSuffix();

        var response = await SendAsync(HttpMethod.Post, "/categories", AdminToken(),
            new SaveCategoryRequest($"Công nghệ {suffix}", "  Bài viết về lập trình  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var category = await response.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.NotNull(category);
        Assert.Equal($"Công nghệ {suffix}", category.Name);
        Assert.Equal($"cong-nghe-{suffix}", category.Slug);
        Assert.Equal("Bài viết về lập trình", category.Description);
    }

    [Fact]
    public async Task Create_WithABlankDescription_StoresNull()
    {
        var category = await CreateCategoryAsync($"Cat {UniqueSuffix()}", "   ");

        Assert.Null(category.Description);
    }

    [Theory]
    [MemberData(nameof(WhoCanManage))]
    public async Task Create_IsRestrictedToModerators(string[] roles, HttpStatusCode expected)
    {
        var response = await SendAsync(HttpMethod.Post, "/categories", NewToken(roles: roles),
            new SaveCategoryRequest($"Cat {UniqueSuffix()}", null));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutToken_ReturnsUnauthorized_EvenForAnInvalidBody()
    {
        var response = await SendAsync(HttpMethod.Post, "/categories", accessToken: null,
            body: new SaveCategoryRequest("", null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(InvalidNames))]
    public async Task Create_WithAnInvalidName_ReturnsValidationProblem(string name)
    {
        var response = await SendAsync(HttpMethod.Post, "/categories", AdminToken(), new SaveCategoryRequest(name, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.True(json.GetProperty("errors").TryGetProperty("Name", out _));
    }

    [Fact]
    public async Task Create_WithADescriptionOver300Characters_ReturnsValidationProblem()
    {
        var response = await SendAsync(HttpMethod.Post, "/categories", AdminToken(),
            new SaveCategoryRequest($"Cat {UniqueSuffix()}", new string('d', 301)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.True(json.GetProperty("errors").TryGetProperty("Description", out _));
    }

    [Fact]
    public async Task Create_WithTheSameName_ReturnsConflict()
    {
        var name = $"Cat {UniqueSuffix()}";
        await CreateCategoryAsync(name);

        var response = await SendAsync(HttpMethod.Post, "/categories", AdminToken(), new SaveCategoryRequest(name, null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithANameDifferingOnlyByCaseAndDiacritics_ReturnsConflict()
    {
        var suffix = UniqueSuffix();
        await CreateCategoryAsync($"Công nghệ {suffix}");

        var response = await SendAsync(HttpMethod.Post, "/categories", AdminToken(),
            new SaveCategoryRequest($"CONG NGHE {suffix}", null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithConcurrentRequestsForTheSameName_OnlyOneSucceeds()
    {
        var name = $"Cat {UniqueSuffix()}";

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 6)
                .Select(_ => SendAsync(HttpMethod.Post, "/categories", AdminToken(), new SaveCategoryRequest(name, null)))
                .ToArray());

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task List_IsPublic_AndContainsCreatedCategories()
    {
        var category = await CreateCategoryAsync($"Cat {UniqueSuffix()}");

        var list = await Client.GetFromJsonAsync<List<CategoryDto>>("/categories");

        Assert.NotNull(list);
        Assert.Contains(list, c => c.Id == category.Id);
    }

    [Fact]
    public async Task List_WithAnInvalidToken_StillWorks()
    {
        var response = await SendAsync(HttpMethod.Get, "/categories", accessToken: "not-a-real-token");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task List_IsOrderedBySlug()
    {
        var suffix = UniqueSuffix();
        await CreateCategoryAsync($"b {suffix}");
        await CreateCategoryAsync($"a {suffix}");

        var list = await Client.GetFromJsonAsync<List<CategoryDto>>("/categories");

        Assert.NotNull(list);
        var a = list.FindIndex(c => c.Slug == $"a-{suffix}");
        var b = list.FindIndex(c => c.Slug == $"b-{suffix}");
        Assert.True(a >= 0 && b > a);
    }

    [Fact]
    public async Task Update_RenamesTheCategoryAndRegeneratesTheSlug()
    {
        var suffix = UniqueSuffix();
        var category = await CreateCategoryAsync($"Old {suffix}");

        var response = await SendAsync(HttpMethod.Put, $"/categories/{category.Id}", AdminToken(),
            new SaveCategoryRequest($"Đời sống {suffix}", "New description"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.NotNull(updated);
        Assert.Equal(category.Id, updated.Id);
        Assert.Equal($"doi-song-{suffix}", updated.Slug);
        Assert.Equal("New description", updated.Description);

        var list = await Client.GetFromJsonAsync<List<CategoryDto>>("/categories");
        Assert.NotNull(list);
        Assert.Contains(list, c => c.Id == category.Id && c.Slug == updated.Slug);
    }

    [Fact]
    public async Task Update_KeepingTheSameName_Succeeds()
    {
        var name = $"Cat {UniqueSuffix()}";
        var category = await CreateCategoryAsync(name);

        var response = await SendAsync(HttpMethod.Put, $"/categories/{category.Id}", AdminToken(),
            new SaveCategoryRequest(name, "Only the description changed"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Update_ToTheNameOfAnotherCategory_ReturnsConflict()
    {
        var suffix = UniqueSuffix();
        await CreateCategoryAsync($"First {suffix}");
        var second = await CreateCategoryAsync($"Second {suffix}");

        var response = await SendAsync(HttpMethod.Put, $"/categories/{second.Id}", AdminToken(),
            new SaveCategoryRequest($"first {suffix}", null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Update_UnknownCategory_ReturnsNotFound()
    {
        var response = await SendAsync(HttpMethod.Put, $"/categories/{Guid.NewGuid()}", AdminToken(),
            new SaveCategoryRequest("Anything", null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_AsWriter_ReturnsForbidden()
    {
        var category = await CreateCategoryAsync($"Cat {UniqueSuffix()}");

        var response = await SendAsync(HttpMethod.Put, $"/categories/{category.Id}", WriterToken(),
            new SaveCategoryRequest("Renamed", null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_RemovesTheCategory_AndASecondDeleteReturnsNotFound()
    {
        var category = await CreateCategoryAsync($"Cat {UniqueSuffix()}");

        var first = await SendAsync(HttpMethod.Delete, $"/categories/{category.Id}", AdminToken());
        var second = await SendAsync(HttpMethod.Delete, $"/categories/{category.Id}", AdminToken());

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        var list = await Client.GetFromJsonAsync<List<CategoryDto>>("/categories");
        Assert.NotNull(list);
        Assert.DoesNotContain(list, c => c.Id == category.Id);
    }

    [Fact]
    public async Task Delete_AsMember_ReturnsForbidden()
    {
        var category = await CreateCategoryAsync($"Cat {UniqueSuffix()}");

        var response = await SendAsync(HttpMethod.Delete, $"/categories/{category.Id}", MemberToken());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}