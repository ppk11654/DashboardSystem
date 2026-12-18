using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyProject.AccessDatas;
using MyProject.AccessDatas.Models;
using MyProject.Business.Factories;
using MyProject.Business.Helpers;
using MyProject.Business.Mappers;
using MyProject.Business.Services.Other;
using MyProject.Models.AdapterModel;
using MyProject.Models.Systems;

namespace MyProject.Business.Services.DataAccess;

/// <summary>
/// 專案監控設定的資料服務（由 scripts/New-CrudModule.ps1 產生）：WASM 頁面經 ProjectSetupController 呼叫，Web API 與畫面共用同一套規則與稽核。
/// 失敗結果帶種類（NotFound／Conflict／Invalid／Error），Controller 依它回 404／409／400／500。
/// ⚠️ 注入 IDbContextFactory、每個方法用完即棄（DataAccessServiceLifetimeTests 守門）。
/// 刪除＝軟刪除，可在「顯示已刪除」還原或永久刪除；修改以 ConcurrencyStamp 比對（別人先改過就不覆蓋）。
/// </summary>
public class ProjectSetupService : IProjectSetupMonitorReader
{
    private readonly IDbContextFactory<BackendDBContext> contextFactory;
    private readonly IAuditLogService auditLogService;
    private readonly CurrentUserService currentUserService;

    public ILogger<ProjectSetupService> Logger { get; }

    public ProjectSetupService(
        IDbContextFactory<BackendDBContext> contextFactory,
        ILogger<ProjectSetupService> logger,
        IAuditLogService auditLogService,
        CurrentUserService currentUserService)
    {
        this.contextFactory = contextFactory;
        Logger = logger;
        this.auditLogService = auditLogService;
        this.currentUserService = currentUserService;
    }

    public async Task<IReadOnlyList<ProjectSetupAdapterModel>> GetMonitorTargetsAsync()
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var items = await context.ProjectSetup.AsNoTracking()
            .Where(x => x.IsEnabled)
            .OrderBy(x => x.Env)
            .ThenBy(x => x.Name)
            .ToListAsync();

        Logger.LogDebug("ProjectSetup monitor targets loaded. Count={Count}", items.Count);
        return ProjectSetupMapper.ToModels(items);
    }

    /// <summary>寫一筆稽核。操作者取自 <see cref="CurrentUserService"/>（Web API 由 ApiActorMiddleware 依存取 Token 填入）；Controller 不再另寫稽核。</summary>
    private Task WriteAuditAsync(string action, int targetId, string detail, string? content = null)
    {
        var user = currentUserService.CurrentUser;
        return auditLogService.WriteAsync(
            action,
            success: true,
            actorUserId: user.Id > 0 ? user.Id : null,
            actorAccount: user.Id > 0 ? user.Account : null,
            targetType: "ProjectSetup",
            targetId: targetId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            detail: detail,
            content: content);
    }

    private static IQueryable<ProjectSetup> ApplySearch(IQueryable<ProjectSetup> source, string? search)
        => string.IsNullOrWhiteSpace(search)
            ? source
            : source.Where(x => x.Name.Contains(search) || (x.Description != null && x.Description.Contains(search)));

    /// <param name="isEnabled">只看啟用（true）或停用（false）的；null 不篩選（Web API 的 IsEnabled 條件）。</param>
    public async Task<DataRequestResult<ProjectSetupAdapterModel>> GetAsync(DataRequest dataRequest, bool? isEnabled = null)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        IQueryable<ProjectSetup> dataSource = ApplySearch(context.ProjectSetup.AsNoTracking(), dataRequest.Search);
        if (isEnabled is { } enabledOnly)
        {
            dataSource = dataSource.Where(x => x.IsEnabled == enabledOnly);
        }

        IOrderedQueryable<ProjectSetup>? sorted = null;
        if (dataRequest.SortDescending is { } descending)
        {
            sorted = dataRequest.SortField switch
            {
                nameof(ProjectSetupAdapterModel.Name) => descending ? dataSource.OrderByDescending(x => x.Name).ThenByDescending(x => x.Id) : dataSource.OrderBy(x => x.Name).ThenBy(x => x.Id),
                nameof(ProjectSetupAdapterModel.IsEnabled) => descending ? dataSource.OrderByDescending(x => x.IsEnabled).ThenByDescending(x => x.Id) : dataSource.OrderBy(x => x.IsEnabled).ThenBy(x => x.Id),
                nameof(ProjectSetupAdapterModel.CreatedAt) => descending ? dataSource.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id) : dataSource.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id),
                nameof(ProjectSetupAdapterModel.UpdatedAt) => descending ? dataSource.OrderByDescending(x => x.UpdatedAt).ThenByDescending(x => x.Id) : dataSource.OrderBy(x => x.UpdatedAt).ThenBy(x => x.Id),
                _ => null,
            };
        }

        // Skip/Take 一定要搭配 OrderBy：未指定、不認得的欄位或方向為 null 時退回預設排序。
        dataSource = sorted ?? dataSource.OrderByDescending(x => x.UpdatedAt).ThenByDescending(x => x.Id);

        var result = new DataRequestResult<ProjectSetupAdapterModel> { Count = await dataSource.CountAsync() };
        dataSource = dataSource.Skip((dataRequest.CurrentPage - 1) * dataRequest.PageSize);
        if (dataRequest.Take != 0)
        {
            dataSource = dataSource.Take(dataRequest.PageSize);
        }

        result.Result = ProjectSetupMapper.ToModels(await dataSource.ToListAsync());
        Logger.LogDebug("Loaded projectSetup records. Count={Count}", result.Count);
        return result;
    }

    /// <summary>已刪除的資料（「顯示已刪除」清單），固定依刪除時間由新到舊。</summary>
    public async Task<DataRequestResult<ProjectSetupAdapterModel>> GetDeletedAsync(DataRequest dataRequest)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        IQueryable<ProjectSetup> dataSource = ApplySearch(
            context.ProjectSetup.IgnoreQueryFilters([ISoftDeletable.FilterName]).AsNoTracking().Where(x => x.IsDeleted),
            dataRequest.Search);
        dataSource = dataSource.OrderByDescending(x => x.DeletedAt).ThenByDescending(x => x.Id);

        var result = new DataRequestResult<ProjectSetupAdapterModel> { Count = await dataSource.CountAsync() };
        dataSource = dataSource.Skip((dataRequest.CurrentPage - 1) * dataRequest.PageSize);
        if (dataRequest.Take != 0)
        {
            dataSource = dataSource.Take(dataRequest.PageSize);
        }

        result.Result = ProjectSetupMapper.ToModels(await dataSource.ToListAsync());
        return result;
    }

    /// <summary>單筆（Web API 的 GET {id}）；找不到或不在團隊範圍內時回 Id 為 0 的空資料。</summary>
    public async Task<ProjectSetupAdapterModel> GetAsync(int id)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var item = await context.ProjectSetup.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (item is null)
        {
            return new ProjectSetupAdapterModel();
        }

        return ProjectSetupMapper.ToModel(item);
    }

    public async Task<VerifyRecordResult> AddAsync(ProjectSetupAdapterModel paraObject)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        try
        {
            var item = ProjectSetupMapper.ToEntity(paraObject);
            item.ConcurrencyStamp = ConcurrencyStampHelper.New();
            item.CreatedAt = DateTime.Now;
            item.UpdatedAt = DateTime.Now;

            await context.ProjectSetup.AddAsync(item);
            await context.SaveChangesAsync();
            // 回填新的 Id 與版本號：Web API 新增後要回傳這一筆。
            paraObject.Id = item.Id;
            paraObject.ConcurrencyStamp = item.ConcurrencyStamp;

            Logger.LogInformation("ProjectSetup created. ProjectSetupId={ProjectSetupId}", item.Id);
            await WriteAuditAsync(AuditActions.ProjectSetup.Create, item.Id, $"name={item.Name}");
            return VerifyRecordResultFactory.Build(true);
        }
        catch (Exception ex)
        {
            // 前置檢查與寫入不在同一個交易裡，唯一索引是最後一道防線；名稱重複是使用者情境，記 Information。
            if (UniqueConstraintHelper.TryGetFriendlyMessage(ex, out var conflictMessage))
            {
                Logger.LogInformation("ProjectSetup create rejected by unique constraint.");
                return VerifyRecordResultFactory.Conflict(conflictMessage, ex);
            }

            Logger.LogError(ex, "Failed to create projectSetup.");
            return VerifyRecordResultFactory.Error("新增專案監控設定失敗。", ex);
        }
    }

    public async Task<VerifyRecordResult> UpdateAsync(ProjectSetupAdapterModel paraObject)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        try
        {
            var item = await context.ProjectSetup.AsNoTracking().FirstOrDefaultAsync(x => x.Id == paraObject.Id);
            if (item == null)
            {
                return VerifyRecordResultFactory.NotFound("找不到要修改的專案監控設定資料。");
            }

            var itemData = ProjectSetupMapper.ToEntity(paraObject);
            itemData.CreatedAt = item.CreatedAt;
            itemData.UpdatedAt = DateTime.Now;

            // 修改前後差異寫進稽核的詳細內容檔；item 是 AsNoTracking 讀出的修改前資料。
            var diff = AuditDiff.Compare(item, itemData).Render($"專案監控設定 #{itemData.Id}（{item.Name}）修改");

            var entry = context.Entry(itemData);
            entry.State = EntityState.Modified;
            ConcurrencyStampHelper.Apply(entry, paraObject.ConcurrencyStamp);
            SoftDeleteHelper.ProtectFlags(entry);
            await context.SaveChangesAsync();

            Logger.LogInformation("ProjectSetup updated. ProjectSetupId={ProjectSetupId}", itemData.Id);
            await WriteAuditAsync(AuditActions.ProjectSetup.Update, itemData.Id, $"name={itemData.Name}", diff);
            return VerifyRecordResultFactory.Build(true);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // 別人在這段期間先存過或刪除了這筆：使用者情境而非系統錯誤，記 Information、不帶例外物件。
            Logger.LogWarning("ProjectSetup update rejected by concurrency conflict. ProjectSetupId={ProjectSetupId}", paraObject.Id);
            return VerifyRecordResultFactory.Conflict(ConcurrencyStampHelper.ConflictMessage, ex);
        }
        catch (Exception ex)
        {
            if (UniqueConstraintHelper.TryGetFriendlyMessage(ex, out var conflictMessage))
            {
                Logger.LogInformation("ProjectSetup update rejected by unique constraint. ProjectSetupId={ProjectSetupId}", paraObject.Id);
                return VerifyRecordResultFactory.Conflict(conflictMessage, ex);
            }

            Logger.LogError(ex, "Failed to update projectSetup. ProjectSetupId={ProjectSetupId}", paraObject.Id);
            return VerifyRecordResultFactory.Error("修改專案監控設定失敗。", ex);
        }
    }

    /// <summary>
    /// 清單上點狀態標籤切換啟用／停用：只改 IsEnabled，不走整筆覆寫的 UpdateAsync。參數是目標值；已經是目標值時回成功、不寫稽核。
    /// 換版本號：別人開著這筆的修改窗存檔時會得到並行衝突，而不是把狀態蓋回去。
    /// </summary>
    public async Task<VerifyRecordResult> SetEnabledAsync(int id, bool enabled)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        try
        {
            var item = await context.ProjectSetup.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (item == null)
            {
                return VerifyRecordResultFactory.NotFound("找不到這筆專案監控設定，可能已被刪除。");
            }

            var rows = item.IsEnabled == enabled ? 0 : await context.ProjectSetup
                .Where(x => x.Id == id && x.IsEnabled != enabled)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.IsEnabled, enabled)
                    .SetProperty(x => x.UpdatedAt, DateTime.Now)
                    .SetProperty(x => x.ConcurrencyStamp, ConcurrencyStampHelper.New()));
            if (rows == 0)
            {
                return VerifyRecordResultFactory.Build(true);
            }

            Logger.LogInformation("ProjectSetup status changed. ProjectSetupId={ProjectSetupId}, Enabled={Enabled}", id, enabled);
            await WriteAuditAsync(enabled ? AuditActions.ProjectSetup.Enable : AuditActions.ProjectSetup.Disable, id, $"name={item.Name}");
            return VerifyRecordResultFactory.Build(true);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to change projectSetup status. ProjectSetupId={ProjectSetupId}", id);
            return VerifyRecordResultFactory.Error("切換專案監控設定狀態失敗。", ex);
        }
    }

    /// <summary>刪除＝軟刪除：資料仍在，可在「顯示已刪除」還原；永久刪除見 <see cref="PurgeAsync"/>。</summary>
    public async Task<VerifyRecordResult> DeleteAsync(int id)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        try
        {
            var item = await context.ProjectSetup.FirstOrDefaultAsync(x => x.Id == id);
            if (item == null)
            {
                return VerifyRecordResultFactory.NotFound("找不到要刪除的專案監控設定資料。");
            }

            SoftDeleteHelper.MarkDeleted(item, currentUserService.CurrentUser.Id > 0 ? currentUserService.CurrentUser.Account : null);
            await context.SaveChangesAsync();

            Logger.LogInformation("ProjectSetup deleted. ProjectSetupId={ProjectSetupId}", id);
            await WriteAuditAsync(AuditActions.ProjectSetup.Delete, id, $"name={item.Name}");
            return VerifyRecordResultFactory.Build(true);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            Logger.LogWarning("ProjectSetup deletion rejected by concurrency conflict. ProjectSetupId={ProjectSetupId}", id);
            return VerifyRecordResultFactory.Conflict(ConcurrencyStampHelper.ConflictMessage, ex);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to delete projectSetup. ProjectSetupId={ProjectSetupId}", id);
            return VerifyRecordResultFactory.Error("刪除專案監控設定失敗。", ex);
        }
    }

    public async Task<VerifyRecordResult> RestoreAsync(int id)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        try
        {
            var item = await context.ProjectSetup.IgnoreQueryFilters([ISoftDeletable.FilterName]).FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted);
            if (item == null)
            {
                return VerifyRecordResultFactory.NotFound("找不到要還原的專案監控設定（可能已被還原或永久刪除）。");
            }

            // 刪除期間可能有人建立了同名的資料（部分唯一索引允許），規則與新增時相同：不分大小寫。
            var env = NameNormalizer.ToLowerAscii(item.Env);
            var name = NameNormalizer.ToLowerAscii(item.Name);
            if (await context.ProjectSetup.AnyAsync(x => x.Id != id && x.Env.ToLower() == env && x.Name.ToLower() == name))
            {
                return VerifyRecordResultFactory.Conflict($"已有同名的專案監控設定「{item.Name}」，無法還原。請先將現有的同名資料改名後再還原。");
            }

            SoftDeleteHelper.Restore(item);
            await context.SaveChangesAsync();

            Logger.LogInformation("ProjectSetup restored. ProjectSetupId={ProjectSetupId}", id);
            await WriteAuditAsync(AuditActions.ProjectSetup.Restore, id, $"name={item.Name}");
            return VerifyRecordResultFactory.Build(true);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            Logger.LogWarning("ProjectSetup restore rejected by concurrency conflict. ProjectSetupId={ProjectSetupId}", id);
            return VerifyRecordResultFactory.Conflict(ConcurrencyStampHelper.ConflictMessage, ex);
        }
        catch (Exception ex)
        {
            if (UniqueConstraintHelper.TryGetFriendlyMessage(ex, out var conflictMessage))
            {
                return VerifyRecordResultFactory.Conflict(conflictMessage, ex);
            }

            Logger.LogError(ex, "Failed to restore projectSetup. ProjectSetupId={ProjectSetupId}", id);
            return VerifyRecordResultFactory.Error("還原專案監控設定失敗。", ex);
        }
    }

    /// <summary>永久刪除：只能對已刪除的資料執行，無法復原。</summary>
    public async Task<VerifyRecordResult> PurgeAsync(int id)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        try
        {
            var item = await context.ProjectSetup.IgnoreQueryFilters([ISoftDeletable.FilterName]).FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted);
            if (item == null)
            {
                return VerifyRecordResultFactory.NotFound("找不到要永久刪除的專案監控設定（只能永久刪除已刪除的資料）。");
            }

            context.ProjectSetup.Remove(item);
            await context.SaveChangesAsync();

            Logger.LogInformation("ProjectSetup purged. ProjectSetupId={ProjectSetupId}", id);
            await WriteAuditAsync(AuditActions.ProjectSetup.Purge, id, $"name={item.Name}");
            return VerifyRecordResultFactory.Build(true);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            Logger.LogWarning("ProjectSetup purge rejected by concurrency conflict. ProjectSetupId={ProjectSetupId}", id);
            return VerifyRecordResultFactory.Conflict("這筆專案監控設定已被其他人還原或變更，沒有執行永久刪除。", ex);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to purge projectSetup. ProjectSetupId={ProjectSetupId}", id);
            return VerifyRecordResultFactory.Error("永久刪除專案監控設定失敗。", ex);
        }
    }

    /// <summary>新增前檢查名稱是否重複（先正規化、再不分大小寫；含其他團隊看不到的資料）。</summary>
    public async Task<VerifyRecordResult> BeforeAddCheckAsync(ProjectSetupAdapterModel paraObject)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var env = NameNormalizer.ToLowerAscii(NameNormalizer.Normalize(paraObject.Env));
        var name = NameNormalizer.ToLowerAscii(NameNormalizer.Normalize(paraObject.Name));
        if (await context.ProjectSetup.AsNoTracking().AnyAsync(x => x.Env.ToLower() == env && x.Name.ToLower() == name))
        {
            return VerifyRecordResultFactory.Conflict("名稱已存在，無法新增。");
        }

        return VerifyRecordResultFactory.Build(true);
    }

    public async Task<VerifyRecordResult> BeforeUpdateCheckAsync(ProjectSetupAdapterModel paraObject)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var existing = await context.ProjectSetup.AsNoTracking().FirstOrDefaultAsync(x => x.Id == paraObject.Id);
        if (existing is null)
        {
            return VerifyRecordResultFactory.NotFound("要修改的專案監控設定資料不存在。");
        }

        var env = NameNormalizer.ToLowerAscii(NameNormalizer.Normalize(paraObject.Env));
        var name = NameNormalizer.ToLowerAscii(NameNormalizer.Normalize(paraObject.Name));
        if (await context.ProjectSetup.AsNoTracking().AnyAsync(x => x.Env.ToLower() == env && x.Name.ToLower() == name && x.Id != paraObject.Id))
        {
            return VerifyRecordResultFactory.Conflict("名稱已存在，無法修改。");
        }

        return VerifyRecordResultFactory.Build(true);
    }
}
