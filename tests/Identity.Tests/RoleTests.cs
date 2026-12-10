using Identity.Domain.Entities;
using Identity.Infrastructure.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Tests;

[Collection(ApiCollection.Name)]
public sealed class RoleTests(IdentityApiFactory factory) : ApiTestBase(factory)
{
    // ---------- Seeding ----------

    [Fact]
    public async Task Seeding_CreatesEveryRole()
    {
        using var scope = Factory.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        foreach (var role in AppRoles.All)
        {
            Assert.True(await roleManager.RoleExistsAsync(role), $"Role '{role}' was not seeded.");
        }
    }

    [Fact]
    public async Task Seeding_CreatesTheSuperAdminWithTheRoleInTheToken()
    {
        var admin = await LoginSuperAdminAsync();

        var me = await GetUserAsync(admin.AccessToken);

        Assert.Contains(AppRoles.SuperAdmin, me.Roles);
        Assert.Contains(AppRoles.SuperAdmin, RolesInToken(admin.AccessToken));
    }

    [Fact]
    public async Task Seeding_RunTwice_DoesNotCreateASecondSuperAdmin()
    {
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().SeedAsync();
        await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().SeedAsync();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var superAdmins = await userManager.GetUsersInRoleAsync(AppRoles.SuperAdmin);

        Assert.Single(superAdmins);
    }

    // ---------- Activation ----------

    [Fact]
    public async Task NewUser_HasNoRoles()
    {
        var (auth, _) = await RegisterNewUserAsync();

        var me = await GetUserAsync(auth.AccessToken);

        Assert.Empty(me.Roles);
    }

    [Theory]
    [InlineData(AppKeys.Blog, AppRoles.BlogMember)]
    [InlineData(AppKeys.LazyFinance, AppRoles.LazyFinanceMember)]
    [InlineData(AppKeys.English, AppRoles.EnglishMember)]
    public async Task Activate_AssignsTheMemberRoleOfThatApp(string app, string expectedRole)
    {
        var (auth, _) = await RegisterNewUserAsync();

        var response = await SendAsync(HttpMethod.Post, $"/auth/apps/{app}/activate", auth.AccessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Single(user.Roles);
        Assert.Equal(expectedRole, user.Roles[0]);
    }

    [Fact]
    public async Task Activate_Twice_IsIdempotent()
    {
        var (auth, _) = await RegisterNewUserAsync();

        await SendAsync(HttpMethod.Post, "/auth/apps/blog/activate", auth.AccessToken);
        var second = await SendAsync(HttpMethod.Post, "/auth/apps/blog/activate", auth.AccessToken);

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var user = await second.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Single(user.Roles);
    }

    [Fact]
    public async Task Activate_RoleAppearsInTheTokenOnlyAfterRefresh()
    {
        var (auth, _) = await RegisterNewUserAsync();
        await SendAsync(HttpMethod.Post, "/auth/apps/blog/activate", auth.AccessToken);

        // A JWT that was already issued never changes.
        Assert.DoesNotContain(AppRoles.BlogMember, RolesInToken(auth.AccessToken));

        var refreshed = await ReadAuthAsync(await RefreshAsync(auth.RefreshToken));
        Assert.Contains(AppRoles.BlogMember, RolesInToken(refreshed.AccessToken));
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("BLOG")]
    [InlineData(AppRoles.BlogWriter)]
    [InlineData(AppRoles.BlogAdmin)]
    [InlineData(AppRoles.SuperAdmin)]
    public async Task Activate_CannotBeUsedToObtainAnythingButAMemberRole(string app)
    {
        // Role names passed as an "app" must not be accepted: nobody can promote themselves.
        var (auth, _) = await RegisterNewUserAsync();

        var response = await SendAsync(HttpMethod.Post, $"/auth/apps/{app}/activate", auth.AccessToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var me = await GetUserAsync(auth.AccessToken);
        Assert.Empty(me.Roles);
    }

    [Fact]
    public async Task Activate_WithoutToken_ReturnsUnauthorized()
    {
        var response = await SendAsync(HttpMethod.Post, "/auth/apps/blog/activate", accessToken: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Role management (super-admin only) ----------

    [Fact]
    public async Task RoleManagement_WithoutToken_ReturnsUnauthorized()
    {
        var response = await SendAsync(HttpMethod.Get, "/auth/roles", accessToken: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RoleManagement_AsRegularUser_ReturnsForbidden()
    {
        var (auth, _) = await RegisterNewUserAsync();

        var response = await SendAsync(HttpMethod.Get, "/auth/roles", auth.AccessToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RoleManagement_AsBlogAdmin_ReturnsForbidden()
    {
        // The highest Blog role is still not super-admin.
        var (auth, _) = await RegisterNewUserAsync();
        var user = await GetUserAsync(auth.AccessToken);
        await GrantRoleAsync(user.Id, AppRoles.BlogAdmin);
        var refreshed = await ReadAuthAsync(await RefreshAsync(auth.RefreshToken));

        var response = await SendAsync(HttpMethod.Get, "/auth/roles", refreshed.AccessToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RoleManagement_AsSuperAdmin_CanListRoles()
    {
        var admin = await LoginSuperAdminAsync();

        var response = await SendAsync(HttpMethod.Get, "/auth/roles", admin.AccessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var roles = await response.Content.ReadFromJsonAsync<string[]>();
        Assert.NotNull(roles);
        Assert.Equal(AppRoles.All.Count, roles.Length);
    }

    [Fact]
    public async Task SuperAdmin_CanFindAUserByEmail()
    {
        var admin = await LoginSuperAdminAsync();
        var (_, email) = await RegisterNewUserAsync();

        var response = await SendAsync(
            HttpMethod.Get, $"/auth/users?email={Uri.EscapeDataString(email)}", admin.AccessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal(email, user.Email);
    }

    [Fact]
    public async Task SuperAdmin_CanGrantARole_AndItReachesTheTokenAfterRefresh()
    {
        var admin = await LoginSuperAdminAsync();
        var (auth, _) = await RegisterNewUserAsync();
        var target = await GetUserAsync(auth.AccessToken);

        var response = await SendAsync(
            HttpMethod.Put, $"/auth/users/{target.Id}/roles/{AppRoles.BlogWriter}", admin.AccessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(updated);
        Assert.Contains(AppRoles.BlogWriter, updated.Roles);

        var refreshed = await ReadAuthAsync(await RefreshAsync(auth.RefreshToken));
        Assert.Contains(AppRoles.BlogWriter, RolesInToken(refreshed.AccessToken));
    }

    [Fact]
    public async Task SuperAdmin_CanRemoveARole_AndRemovingTwiceIsIdempotent()
    {
        var admin = await LoginSuperAdminAsync();
        var (auth, _) = await RegisterNewUserAsync();
        var target = await GetUserAsync(auth.AccessToken);
        await GrantRoleAsync(target.Id, AppRoles.BlogWriter);

        var first = await SendAsync(
            HttpMethod.Delete, $"/auth/users/{target.Id}/roles/{AppRoles.BlogWriter}", admin.AccessToken);
        var second = await SendAsync(
            HttpMethod.Delete, $"/auth/users/{target.Id}/roles/{AppRoles.BlogWriter}", admin.AccessToken);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var user = await second.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Empty(user.Roles);
    }

    [Fact]
    public async Task SuperAdminRole_CannotBeGrantedThroughTheApi()
    {
        var admin = await LoginSuperAdminAsync();
        var (auth, _) = await RegisterNewUserAsync();
        var target = await GetUserAsync(auth.AccessToken);

        var response = await SendAsync(
            HttpMethod.Put, $"/auth/users/{target.Id}/roles/{AppRoles.SuperAdmin}", admin.AccessToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var me = await GetUserAsync(auth.AccessToken);
        Assert.DoesNotContain(AppRoles.SuperAdmin, me.Roles);
    }

    [Fact]
    public async Task SuperAdminRole_CannotBeRemovedThroughTheApi()
    {
        var admin = await LoginSuperAdminAsync();
        var adminUser = await GetUserAsync(admin.AccessToken);

        var response = await SendAsync(
            HttpMethod.Delete, $"/auth/users/{adminUser.Id}/roles/{AppRoles.SuperAdmin}", admin.AccessToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var stillAdmin = await GetUserAsync(admin.AccessToken);
        Assert.Contains(AppRoles.SuperAdmin, stillAdmin.Roles);
    }

    [Fact]
    public async Task GrantingAnUnknownRole_ReturnsBadRequest()
    {
        var admin = await LoginSuperAdminAsync();
        var (auth, _) = await RegisterNewUserAsync();
        var target = await GetUserAsync(auth.AccessToken);

        var response = await SendAsync(
            HttpMethod.Put, $"/auth/users/{target.Id}/roles/not-a-role", admin.AccessToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GrantingARoleToAnUnknownUser_ReturnsNotFound()
    {
        var admin = await LoginSuperAdminAsync();

        var response = await SendAsync(
            HttpMethod.Put, $"/auth/users/{Guid.NewGuid()}/roles/{AppRoles.BlogWriter}", admin.AccessToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}