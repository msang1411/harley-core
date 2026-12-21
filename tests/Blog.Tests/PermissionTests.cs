namespace Blog.Tests;

[Collection(BlogCollection.Name)]
public sealed class PermissionTests(BlogApiFactory factory) : ApiTestBase(factory)
{
    public static TheoryData<string[], bool, bool, bool> Matrix => new()
    {
        { Array.Empty<string>(), false, false, false },
        { new[] { AppRoles.BlogMember }, true, false, false },
        { new[] { AppRoles.BlogWriter }, true, true, false },
        { new[] { AppRoles.BlogAdmin }, true, true, true },
        { new[] { AppRoles.SuperAdmin }, true, true, true },
        { new[] { AppRoles.LazyFinanceMember, AppRoles.EnglishMember }, false, false, false },
        { new[] { AppRoles.BlogMember, AppRoles.EnglishMember }, true, false, false }
    };

    [Theory]
    [MemberData(nameof(Matrix))]
    public async Task Permissions_FollowTheRoleHierarchy(
        string[] roles, bool canComment, bool canWrite, bool canModerate)
    {
        var me = await ReadMeAsync(await GetMeAsync(NewToken(roles: roles)));

        Assert.Equal(canComment, me.Permissions.CanComment);
        Assert.Equal(canWrite, me.Permissions.CanWrite);
        Assert.Equal(canModerate, me.Permissions.CanModerate);
    }

    [Fact]
    public async Task Me_ListsTheRolesFromTheToken()
    {
        var me = await ReadMeAsync(await GetMeAsync(
            NewToken(roles: [AppRoles.BlogWriter, AppRoles.EnglishMember])));

        Assert.Equal([AppRoles.BlogWriter, AppRoles.EnglishMember], me.Roles.Order());
    }
}