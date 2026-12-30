using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MyProject.AccessDatas;
using MyProject.AccessDatas.Models;
using MyProject.Business.Helpers;
using MyProject.Business.Mappers;
using MyProject.Business.Services.DataAccess;
using MyProject.Business.Services.Other;
using MyProject.Models.AdapterModel;
using MyProject.Models.Others;
using MyProject.Models.Systems;

namespace MyProject.Tests;

/// <summary>專案監控設定服務（由 scripts/New-CrudModule.ps1 產生）：新增、修改、名稱重複、並行衝突、軟刪除、還原、永久刪除與稽核。</summary>
public sealed class ProjectSetupServiceTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly TestDbContextFactory factory;
    private readonly RecordingAuditLogService audit = new();
    private readonly CurrentUserService currentUser = new() { CurrentUser = new CurrentUser { Id = 1, Account = "support", IsAdmin = true } };

    public ProjectSetupServiceTests()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        factory = new TestDbContextFactory(connection);
        using var context = factory.CreateDbContext();
        context.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    private ProjectSetupService Service()
        => new(factory, NullLogger<ProjectSetupService>.Instance, audit, currentUser);

    private async Task<ProjectSetup> SingleAsync(int id)
    {
        await using var context = factory.CreateDbContext();
        return await context.ProjectSetup.IgnoreQueryFilters([ISoftDeletable.FilterName]).AsNoTracking().SingleAsync(x => x.Id == id);
    }

    private static ProjectSetupAdapterModel NewModel(string name, string env = "production") => new()
    {
        Env = env,
        Name = name,
        Client = $"LK · {env}",
        Url = "https://example.test/login",
        Server = "db.example.test,1433",
        Db = "Application",
        DbType = "SQL Server",
        Description = "說明",
    };

    private async Task<int> AddAsync(ProjectSetupService service, string name, string env = "production")
    {
        var model = NewModel(name, env);
        Assert.True((await service.AddAsync(model)).Success);
        return model.Id;
    }

    [Fact]
    public async Task AddAndUpdate_ShouldPersist_AndWriteAudit()
    {
        var service = Service();
        var id = await AddAsync(service, "  第一筆  ");
        var saved = await SingleAsync(id);
        Assert.Equal("第一筆", saved.Name);

        var edit = ProjectSetupMapper.ToModel(saved);
        edit.Description = "改過的說明";
        Assert.True((await service.UpdateAsync(edit)).Success);

        Assert.Equal("改過的說明", (await SingleAsync(id)).Description);
        Assert.Equal([AuditActions.ProjectSetup.Create, AuditActions.ProjectSetup.Update], audit.Entries.Select(x => x.Action));
    }

    [Fact]
    public async Task HttpOnlyApiTarget_ShouldPersistRequestSettingsWithoutDatabase()
    {
        var model = new ProjectSetupAdapterModel
        {
            Env = "staging",
            Name = "HongTu API",
            Client = "HongTu · Staging VPN",
            Url = "http://192.168.1.2/v1/api/person/list",
            HttpMethod = "POST",
            RequestBody = "{\"pageNum\":1,\"pageSize\":1}",
            UseHongtuSignature = true,
        };

        Assert.True((await Service().AddAsync(model)).Success);
        var saved = await SingleAsync(model.Id);

        Assert.Equal("POST", saved.HttpMethod);
        Assert.Equal(model.RequestBody, saved.RequestBody);
        Assert.True(saved.UseHongtuSignature);
        Assert.Empty(saved.DbType);
    }

    [Fact]
    public async Task DuplicateName_ShouldBeRejected_IgnoringCaseAndSpaces()
    {
        var service = Service();
        await AddAsync(service, "Alpha");

        Assert.False((await service.BeforeAddCheckAsync(NewModel(" alpha "))).Success);
        Assert.False((await service.AddAsync(NewModel("Alpha"))).Success);
    }

    [Fact]
    public async Task SameName_ShouldBeAllowedInDifferentEnvironments()
    {
        var service = Service();
        await AddAsync(service, "LK 雲考勤", "production");

        var result = await service.BeforeAddCheckAsync(NewModel("LK 雲考勤", "staging"));

        Assert.True(result.Success);
    }

    [Fact]
    public async Task Update_WithStaleStamp_ShouldBeRejected()
    {
        var service = Service();
        var id = await AddAsync(service, "原名");
        var opened = ProjectSetupMapper.ToModel(await SingleAsync(id));

        var first = opened.Clone();
        first.Name = "A 改的";
        var second = opened.Clone();
        second.Name = "B 改的";

        Assert.True((await service.UpdateAsync(first)).Success);
        var conflict = await service.UpdateAsync(second);

        Assert.False(conflict.Success);
        Assert.Equal(ConcurrencyStampHelper.ConflictMessage, conflict.Message);
        Assert.Equal("A 改的", (await SingleAsync(id)).Name);
    }

    [Fact]
    public async Task SetEnabled_ShouldOnlyChangeStatus_BumpStamp_AndAudit()
    {
        var service = Service();
        var id = await AddAsync(service, "要停用的");
        var opened = ProjectSetupMapper.ToModel(await SingleAsync(id));

        Assert.True((await service.SetEnabledAsync(id, false)).Success);
        Assert.True((await service.SetEnabledAsync(id, false)).Success); // 已經是目標值：成功、不再寫稽核

        var saved = await SingleAsync(id);
        Assert.False(saved.IsEnabled);
        Assert.Equal("要停用的", saved.Name);
        Assert.NotEqual(opened.ConcurrencyStamp, saved.ConcurrencyStamp);
        Assert.Equal([AuditActions.ProjectSetup.Create, AuditActions.ProjectSetup.Disable], audit.Entries.Select(x => x.Action));

        // 停用前就開著的修改窗存檔：並行衝突，不能把狀態蓋回「啟用」。
        Assert.Equal(ConcurrencyStampHelper.ConflictMessage, (await service.UpdateAsync(opened)).Message);
    }

    [Fact]
    public async Task Delete_Restore_Purge_ShouldFollowTheSoftDeleteRules()
    {
        var service = Service();
        var id = await AddAsync(service, "要刪的");

        Assert.False((await service.PurgeAsync(id)).Success);
        Assert.True((await service.DeleteAsync(id)).Success);
        Assert.Equal(0, (await service.GetAsync(new DataRequest { CurrentPage = 1, PageSize = 10 })).Count);
        var deleted = Assert.Single((await service.GetDeletedAsync(new DataRequest { CurrentPage = 1, PageSize = 10 })).Result);
        Assert.Equal("support", deleted.DeletedBy);

        Assert.True((await service.RestoreAsync(id)).Success);
        Assert.False((await SingleAsync(id)).IsDeleted);

        Assert.True((await service.DeleteAsync(id)).Success);
        Assert.True((await service.PurgeAsync(id)).Success);
        await using var context = factory.CreateDbContext();
        Assert.False(await context.ProjectSetup.IgnoreQueryFilters([ISoftDeletable.FilterName]).AnyAsync());
        Assert.Contains(audit.Entries, x => x.Action == AuditActions.ProjectSetup.Purge);
    }

    [Fact]
    public async Task Restore_ShouldBeRejected_WhenAnActiveRecordHasTheSameName()
    {
        var service = Service();
        var oldId = await AddAsync(service, "同名");
        Assert.True((await service.DeleteAsync(oldId)).Success);
        await AddAsync(service, "同名");

        var result = await service.RestoreAsync(oldId);

        Assert.False(result.Success);
        Assert.Contains("已有同名", result.Message);
    }

    [Fact]
    public async Task Search_ShouldMatchNameAndDescription()
    {
        var service = Service();
        await AddAsync(service, "蘋果");
        await AddAsync(service, "香蕉");

        var found = await service.GetAsync(new DataRequest { Search = "蘋", CurrentPage = 1, PageSize = 10 });

        Assert.Equal(["蘋果"], found.Result.Select(x => x.Name));
    }
}
