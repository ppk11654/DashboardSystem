using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyProject.AccessDatas;
using MyProject.AccessDatas.Models;
using MyProject.Business.Helpers;
using MyProject.Business.Services.Other;
using MyProject.Dtos.Admins;
using MyProject.Dtos.Auths;
using MyProject.Dtos.Commons;
using MyProject.Dtos.Models;
using MyProject.Share.Helpers;
using MyProject.Web.ProjectMonitor;

namespace MyProject.Tests;

/// <summary>
/// 專案監控設定的 Web API（由 scripts/New-CrudModule.ps1 產生）：WASM 頁面只用這組端點。
/// 新增、查看、修改、版本衝突、切換啟用、刪除、顯示已刪除、還原、永久刪除、重名、匯出，以及沒有權限時回 403；稽核每個動作只記一筆。
/// </summary>
[Collection(nameof(IntegrationHostCollection))]
public sealed class ProjectSetupApiTests : IClassFixture<ApiTestApplicationFactoryWithBrowsingAudit>
{
    private const string Password = "Passw0rd-1";
    private const string BaseUrl = "/api/v1/ProjectSetup";

    private readonly ApiTestApplicationFactoryWithBrowsingAudit factory;

    public ProjectSetupApiTests(ApiTestApplicationFactoryWithBrowsingAudit factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task FullLifecycle_ShouldWork_AndWriteEachAuditOnce()
    {
        var admin = await AddUserAsync(isAdmin: true);
        using var client = await SignedInClientAsync(admin);
        var name = Unique("項目");

        var created = await SendAsync<ProjectSetupDto>(client, HttpMethod.Post, BaseUrl, NewSetting(name));
        var id = created.Id!.Value;
        var fetched = await SendAsync<ProjectSetupDto>(client, HttpMethod.Get, $"{BaseUrl}/{id}");
        fetched.Description = "改過";
        await SendAsync<object>(client, HttpMethod.Put, $"{BaseUrl}/{id}", fetched);

        // 版本衝突：拿舊的版本號再存一次。
        var stale = await client.PutAsJsonAsync($"{BaseUrl}/{id}", fetched);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        await SendAsync<object>(client, HttpMethod.Put, $"{BaseUrl}/{id}/enabled", new SetEnabledRequestDto { Enabled = false });
        await SendAsync<object>(client, HttpMethod.Delete, $"{BaseUrl}/{id}");
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{BaseUrl}/{id}")).StatusCode);

        var deleted = await SendAsync<PagedResult<ProjectSetupDto>>(client, HttpMethod.Post, $"{BaseUrl}/search", new ProjectSetupSearchRequestDto { Keyword = name, Deleted = true });
        Assert.True(Assert.Single(deleted.Items).IsDeleted);

        await SendAsync<object>(client, HttpMethod.Post, $"{BaseUrl}/{id}/restore");
        await SendAsync<object>(client, HttpMethod.Delete, $"{BaseUrl}/{id}");
        await SendAsync<object>(client, HttpMethod.Delete, $"{BaseUrl}/{id}/purge");

        await using var context = await CreateContextAsync();
        var actions = await context.AuditLog
            .Where(x => x.TargetType == "ProjectSetup" && x.TargetId == id.ToString() && x.ActorUserId == admin.Id)
            .OrderBy(x => x.Id).Select(x => x.Action).ToListAsync();
        Assert.Equal(
            [
                AuditActions.ProjectSetup.Create, AuditActions.ProjectSetup.View, AuditActions.ProjectSetup.Update, AuditActions.ProjectSetup.Disable,
                AuditActions.ProjectSetup.Delete, AuditActions.ProjectSetup.Restore, AuditActions.ProjectSetup.Delete, AuditActions.ProjectSetup.Purge,
            ],
            actions);
    }

    [Fact]
    public async Task DuplicateName_ShouldReturn409_IgnoringCase()
    {
        using var client = await SignedInClientAsync(await AddUserAsync(isAdmin: true));
        var name = Unique("Dup");
        await SendAsync<ProjectSetupDto>(client, HttpMethod.Post, BaseUrl, NewSetting(name));

        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(BaseUrl, NewSetting(name.ToLowerInvariant()))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"{BaseUrl}/check", NewSetting(name))).StatusCode);
    }

    [Fact]
    public async Task Export_ShouldReturnAnXlsx()
    {
        using var client = await SignedInClientAsync(await AddUserAsync(isAdmin: true));
        await SendAsync<ProjectSetupDto>(client, HttpMethod.Post, BaseUrl, NewSetting(Unique("匯出")));

        var response = await client.PostAsJsonAsync($"{BaseUrl}/export", new ProjectSetupSearchRequestDto());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task WithoutPermission_WritesShouldReturn403()
    {
        // 管理員專屬：一般使用者連清單都不能看。
        using var client = await SignedInClientAsync(await AddUserAsync(isAdmin: false));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"{BaseUrl}/search", new ProjectSetupSearchRequestDto())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(BaseUrl, NewSetting(Unique("越權")))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"{BaseUrl}/check", NewSetting(Unique("探名")))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"{BaseUrl}/search", new ProjectSetupSearchRequestDto { Deleted = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"{BaseUrl}/1")).StatusCode);
    }

    // spectra-scenario: project-setup / Reject invalid website URL
    [Fact]
    public async Task InvalidWebsiteUrl_ShouldReturn400_AndNotPersist()
    {
        using var client = await SignedInClientAsync(await AddUserAsync(isAdmin: true));
        var setting = NewSetting(Unique("錯誤網址"));
        setting.Url = "not a valid website";

        var response = await client.PostAsJsonAsync(BaseUrl, setting);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var search = await SendAsync<PagedResult<ProjectSetupDto>>(client, HttpMethod.Post, $"{BaseUrl}/search", new ProjectSetupSearchRequestDto { Keyword = setting.Name });
        Assert.Empty(search.Items);
    }

    // spectra-scenario: project-setup / Reject missing required values
    [Fact]
    public async Task MissingRequiredValues_ShouldReturn400_AndNotPersist()
    {
        using var client = await SignedInClientAsync(await AddUserAsync(isAdmin: true));
        var name = Unique("缺欄位");

        var response = await client.PostAsJsonAsync(BaseUrl, new ProjectSetupCreateUpdateDto { Id = 0, Name = name });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var search = await SendAsync<PagedResult<ProjectSetupDto>>(client, HttpMethod.Post, $"{BaseUrl}/search", new ProjectSetupSearchRequestDto { Keyword = name });
        Assert.Empty(search.Items);
    }

    [Fact]
    public async Task HttpOnlySignedPostTarget_ShouldSaveWithoutDatabaseFields()
    {
        using var client = await SignedInClientAsync(await AddUserAsync(isAdmin: true));
        var target = NewSetting(Unique("HongTu API"), "staging");
        target.Url = "http://192.168.1.2/v1/api/person/list";
        target.Server = string.Empty;
        target.Db = string.Empty;
        target.DbType = string.Empty;
        target.HttpMethod = "POST";
        target.RequestBody = "{\"pageNum\":1,\"pageSize\":1}";
        target.UseHongtuSignature = true;

        var saved = await SendAsync<ProjectSetupDto>(client, HttpMethod.Post, BaseUrl, target);

        Assert.Equal("POST", saved.HttpMethod);
        Assert.Equal(target.RequestBody, saved.RequestBody);
        Assert.True(saved.UseHongtuSignature);
        Assert.Empty(saved.DbType);
        Assert.Contains(await ReadMonitorProjectsAsync(), x => x.Name == target.Name && !x.DbIsConfigured);
    }

    [Fact]
    public async Task InvalidJsonRequestBody_ShouldReturn400()
    {
        using var client = await SignedInClientAsync(await AddUserAsync(isAdmin: true));
        var target = NewSetting(Unique("錯誤 JSON"));
        target.HttpMethod = "POST";
        target.RequestBody = "{bad json";

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(BaseUrl, target)).StatusCode);
    }

    // spectra-scenario: project-setup / Use saved project settings for monitoring
    // spectra-scenario: project-setup / Exclude disabled settings from monitoring
    [Fact]
    public async Task SavedSettings_ShouldDriveMonitorListUntilDeleted()
    {
        using var client = await SignedInClientAsync(await AddUserAsync(isAdmin: true));
        var setting = NewSetting(Unique("監控目標"), "staging");
        var created = await SendAsync<ProjectSetupDto>(client, HttpMethod.Post, BaseUrl, setting);

        var initial = await ReadMonitorProjectsAsync();
        var saved = Assert.Single(initial, x => x.Name == setting.Name);
        Assert.Equal(setting.Url, saved.Url);
        Assert.Equal(setting.Server, saved.Server);
        Assert.Equal(setting.Db, saved.Db);

        created.Url = "https://updated.example.test/login";
        created.Server = "updated-db.example.test,20629";
        created.Db = "UpdatedDatabase";
        await SendAsync<object>(client, HttpMethod.Put, $"{BaseUrl}/{created.Id}", created);

        var updated = Assert.Single(await ReadMonitorProjectsAsync(), x => x.Name == setting.Name);
        Assert.Equal(created.Url, updated.Url);
        Assert.Equal(created.Server, updated.Server);
        Assert.Equal(created.Db, updated.Db);

        await SendAsync<object>(client, HttpMethod.Put, $"{BaseUrl}/{created.Id}/enabled", new SetEnabledRequestDto { Enabled = false });
        Assert.DoesNotContain(await ReadMonitorProjectsAsync(), x => x.Name == setting.Name);
        await SendAsync<object>(client, HttpMethod.Put, $"{BaseUrl}/{created.Id}/enabled", new SetEnabledRequestDto { Enabled = true });
        Assert.Contains(await ReadMonitorProjectsAsync(), x => x.Name == setting.Name);

        await SendAsync<object>(client, HttpMethod.Delete, $"{BaseUrl}/{created.Id}");
        Assert.DoesNotContain(await ReadMonitorProjectsAsync(), x => x.Name == setting.Name);
    }

    private static ProjectSetupCreateUpdateDto NewSetting(string name, string env = "production") => new()
    {
        Id = 0,
        Env = env,
        Name = name,
        Client = "LK · Production",
        Url = "https://example.test/login",
        Server = "db.example.test,1433",
        Db = "Application",
        DbType = "SQL Server",
    };

    private async Task<IReadOnlyList<ProjectMonitorItemDto>> ReadMonitorProjectsAsync()
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IProjectMonitorService>().GetProjectsAsync();
    }

    private static string Unique(string prefix) => $"{prefix}{Guid.NewGuid():N}"[..(prefix.Length + 10)];

    private static async Task<T> SendAsync<T>(HttpClient client, HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{method} {url} → {(int)response.StatusCode} {text}");
        return JsonSerializer.Deserialize<ApiResult<T>>(text, new JsonSerializerOptions(JsonSerializerDefaults.Web))!.Data!;
    }

    private async Task<HttpClient> SignedInClientAsync(MyUser user)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login", new LoginRequestDto { Account = user.Account, Password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var tokens = (await login.Content.ReadFromJsonAsync<ApiResult<TokenResponseDto>>())!.Data!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        return client;
    }

    /// <summary>新增使用者；給了 <paramref name="permissions"/> 就另建一個只有這些權限鍵的角色，否則用預設角色。</summary>
    private async Task<MyUser> AddUserAsync(bool isAdmin, string[]? permissions = null)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<BackendDBContext>();
        var writer = scope.ServiceProvider.GetRequiredService<IRbacWriteService>();

        RoleView role;
        if (permissions is null)
        {
            role = await context.RoleView.FirstAsync(x => x.Name == MagicObjectHelper.預設角色);
        }
        else
        {
            role = new RoleView { Name = Unique("角色"), TabViewJson = JsonSerializer.Serialize(permissions) };
            context.RoleView.Add(role);
            await context.SaveChangesAsync();
            await writer.SyncRolePermissionsAsync(role.Id, permissions);
        }

        var account = Unique("gen-");
        var user = new MyUser
        {
            Account = account,
            Name = account,
            Password = SecurePasswordHasher.HashPassword(Password),
            Status = true,
            IsAdmin = isAdmin,
            RoleViewId = role.Id,
            PasswordChangedAtUtc = DateTime.UtcNow,
        };
        context.MyUser.Add(user);
        await context.SaveChangesAsync();
        await writer.SyncUserRolesAsync(user.Id, [role.Id]);
        return user;
    }

    private Task<BackendDBContext> CreateContextAsync()
        => factory.Services.GetRequiredService<IDbContextFactory<BackendDBContext>>().CreateDbContextAsync();
}
