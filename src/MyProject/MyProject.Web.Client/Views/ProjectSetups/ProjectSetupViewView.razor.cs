using AntDesign;
using AntDesign.TableModels;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MyProject.Dtos.Commons;
using MyProject.Models.AdapterModel;
using MyProject.Models.Systems;
using MyProject.Share.Helpers;
using MyProject.Web.Client.Api;
using MyProject.Web.Client.Auth;
using MyProject.Web.Components.Commons;

namespace MyProject.Web.Client.Views.ProjectSetups;

/// <summary>
/// 專案監控設定（由 scripts/New-CrudModule.ps1 產生，在 WASM 執行）：清單、搜尋、排序、新增、修改、刪除（可還原）、永久刪除、匯出 Excel。
/// 資料一律走 <see cref="ProjectSetupApi"/>（伺服器的 ProjectSetupController → ProjectSetupService）：權限、名稱規則、並行衝突與稽核都在伺服器端。
/// 管理員專屬：權限鍵刻意不進角色矩陣，以 Permissions.IsAdmin 判斷（AdminOnlyPermissionTests、MenuPermissionConsistencyTests 守門）。
/// </summary>
public partial class ProjectSetupViewView
{
    [Inject]
    public ProjectSetupApi Api { get; set; } = default!;

    [Inject]
    public PagePermissions Permissions { get; set; } = default!;

    [Inject]
    public ModalService ModalService { get; set; } = default!;

    [Inject]
    public NotificationService NotificationService { get; set; } = default!;

    [Inject]
    public IJSRuntime JSRuntime { get; set; } = default!;

    [Inject]
    public ILogger<ProjectSetupViewView> Logger { get; set; } = default!;

    private List<ProjectSetupAdapterModel> records = [];
    private IEnumerable<ProjectSetupAdapterModel> selectedRows = [];
    private bool batchDeleting;
    /// <summary>「異動歷程」對話窗（0.9.173 起），由每列的 AuditHistoryButton 叫出。</summary>
    private AuditHistoryDialog historyDialog = default!;
    private int _pageIndex = 1;
    private int _pageSize = MagicObjectHelper.PageSize;
    private int _total;
    private string searchText = string.Empty;
    private string sortField = string.Empty;
    private string sortDirection = "None";
    private bool showDeleted;

    /// <summary>有刪除權限（勾選欄與「刪除選取」用；0.9.150 起不用 RequirePermission 包勾選欄，見 razor 的註解）。</summary>
    private bool canDelete;
    private string RoleMessage = string.Empty;
    private bool isAccessChecked;

    private string modalTitle = "專案監控設定維護";
    private bool modalVisible;
    private bool isNewRecordMode;
    private ProjectSetupAdapterModel CurrentRecord = new();
    public EditContext? LocalEditContext { get; set; }

    /// <summary>未儲存變更偵測：開窗時 Capture、按取消／儲存時比對（不要改用 EditContext.IsModified()，AntDesign 的輸入元件不會通知它）。</summary>
    private readonly FormDirtyTracker dirtyTracker = new();

    protected override async Task OnInitializedAsync()
    {
        // 登入檢查已由版面（ClientMainLayout）完成；沒有權限的開頁稽核由伺服器在開頁紀錄時寫（shell/page-view）。
        if (Permissions.IsAdmin == false)
        {
            isAccessChecked = true;
            RoleMessage = MagicObjectHelper.你沒有權限存取此頁面;
            Logger.LogWarning("ProjectSetup view denied because the current user lacks the page permission.");
            return;
        }

        canDelete = Permissions.CanAccessAction(MagicObjectHelper.角色_專案監控設定, PermissionActions.Delete);

        // ⚠️ 勾選欄是否出現（canDelete）要在表格第一次畫出來之前定案：表格畫好後才加上 <Selection />，
        // AntDesign 之後釋放它時會丟 NullReferenceException（整頁出現錯誤列）。
        isAccessChecked = true;
        await ReloadAsync();
    }

    /// <summary>目前的搜尋、排序、分頁與「顯示已刪除」（清單與匯出共用）。</summary>
    private ProjectSetupSearchRequestDto CurrentRequest(bool recordSearch = false) => new()
    {
        Keyword = searchText,
        SortBy = sortDirection is "Ascending" or "Descending" ? sortField : null,
        SortDescending = sortDirection == "Descending",
        PageIndex = _pageIndex,
        PageSize = _pageSize,
        Deleted = showDeleted,
        RecordSearch = recordSearch,
    };

    /// <summary>重新讀取；回傳是否成功（失敗時已顯示通知）。</summary>
    private async Task<bool> ReloadAsync(bool recordSearch = false)
    {
        // 換頁、排序、搜尋、切換與刪除後都會走到這裡：勾選只在目前這一頁有效。
        selectedRows = [];
        var result = await Api.SearchAsync(CurrentRequest(recordSearch));
        if (!result.Success || result.Data is null)
        {
            ViewNotification.Error(NotificationService, result.UserMessage());
            return false;
        }

        records = result.Data.Items.Select(ProjectSetupDtoMapper.ToModel).ToList();
        _total = result.Data.TotalCount;
        StateHasChanged();
        return true;
    }

    private async Task OnTableChange(QueryModel<ProjectSetupAdapterModel> args)
    {
        _pageIndex = args.PageIndex;
        (sortField, sortDirection) = TableSortHelper.ResolveSort(args.SortModel);

        await ReloadAsync();
    }

    /// <summary>按「搜尋」：伺服器寫一筆搜尋稽核（換頁、排序不寫）。</summary>
    private async Task OnSearchAsync()
    {
        _pageIndex = 1;
        await ReloadAsync(recordSearch: true);
    }

    private async Task OnRefreshAsync()
    {
        if (await ReloadAsync())
        {
            ViewNotification.Warning(NotificationService, "已更新最新資料");
        }
    }

    private async Task OnToggleDeletedAsync()
    {
        showDeleted = !showDeleted;
        _pageIndex = 1;
        await ReloadAsync();
    }

    /// <summary>匯出 Excel：伺服器以與清單相同的條件產生檔案並寫稽核；超過上限筆數時顯示原因。</summary>
    private async Task OnExportExcelAsync()
    {
        var outcome = await Api.ExportAsync(CurrentRequest());
        var download = await JSRuntime.SaveDownloadAsync(outcome, NotificationService, "匯出失敗", cautionOnBadRequest: true);
        if (download.Error is { } ex)
        {
            Logger.LogError(ex, "ProjectSetup export failed.");
        }
    }

    private async Task OnAddAsync()
    {
        CurrentRecord = new() { Env = "production", DbType = "SQL Server" };
        isNewRecordMode = true;
        modalTitle = "新增專案監控設定";
        // ⚠️ 必須是開窗前的最後一步：任何預設值都要先塞完，否則會被當成使用者的變更。
        dirtyTracker.Capture(CurrentRecord);
        modalVisible = true;
        await Task.CompletedTask; // 沒有團隊選項的模組不必讀任何東西；保留 async 讓兩種變化的簽章一致
    }

    /// <summary>名稱欄位的非同步檢查（AsyncFieldCheck）：回「名稱已存在」的訊息，沒衝突回 null。</summary>
    private Task<string?> CheckNameAvailableAsync() => Api.NameConflictAsync(ProjectSetupDtoMapper.ToDto(CurrentRecord));

    /// <summary>開修改窗：向伺服器讀這一筆的最新資料與版本號（伺服器寫「查看」稽核）。</summary>
    private async Task OnEditAsync(ProjectSetupAdapterModel record)
    {
        var result = await Api.GetAsync(record.Id);
        if (!result.Success || result.Data is null)
        {
            ViewNotification.Error(NotificationService, result.UserMessage());
            await ReloadAsync();
            return;
        }

        isNewRecordMode = false;
        modalTitle = "修改專案監控設定";
        CurrentRecord = ProjectSetupDtoMapper.ToModel(result.Data);
        dirtyTracker.Capture(CurrentRecord);
        modalVisible = true;
    }

    /// <summary>
    /// 「儲存」。⚠️ 第一行的 modalVisible = true 不可移動、也不可在它之前 await（AntDesign 已先送出 VisibleChanged(false)）；
    /// 之後的開關一律由 FormModalFlow 的回傳值決定。
    /// </summary>
    private async Task OnModalOKHandleAsync(MouseEventArgs args)
    {
        modalVisible = true;
        modalVisible = await FormModalFlow.RunOkAsync(SaveAsync, Logger, NotificationService, "儲存專案監控設定時發生未預期的錯誤，請稍後再試或聯絡系統管理員。");
    }

    /// <summary>實際存檔。回傳 true 表示已完成、可以關窗；驗證失敗或使用者中止都 return false。</summary>
    private async Task<bool> SaveAsync()
    {
        if (LocalEditContext is not null && await LocalEditContext.ValidateAsync() == false) // .NET 11：Validate() 已過時，ValidateAsync 也會跑非同步驗證
        {
            foreach (var error in LocalEditContext.GetValidationMessages())
            {
                ViewNotification.ValidationError(NotificationService, error);
            }

            return false;
        }

        if (isNewRecordMode == false && dirtyTracker.IsDirty(CurrentRecord) == false)
        {
            ViewNotification.Info(NotificationService, "沒有任何變更，未進行儲存。");
            return true;
        }

        if (await FormEditConfirm.AskSaveAsync(ModalService) == false)
        {
            return false;
        }

        var dto = ProjectSetupDtoMapper.ToDto(CurrentRecord);
        var check = await Api.CheckAsync(dto);
        if (!check.Success)
        {
            ViewNotification.Error(NotificationService, check.Message);
            return false;
        }

        var result = isNewRecordMode
            ? await Api.CreateAsync(dto)
            : await Api.UpdateAsync(CurrentRecord.Id, dto);
        if (!result.Success)
        {
            ViewNotification.Error(NotificationService, result.Message);
            return false;
        }

        ViewNotification.Warning(NotificationService, isNewRecordMode ? "新增成功" : "修改成功");
        await ReloadAsync();
        dirtyTracker.Clear();
        return true;
    }

    /// <summary>取消／✕／ESC：有未儲存變更時先問過使用者。⚠️ 第一行不可移動；args 可能是 null。</summary>
    private async Task OnModalCancelHandleAsync(MouseEventArgs args)
    {
        modalVisible = true;
        modalVisible = await FormModalFlow.ConfirmCloseAsync(ModalService, dirtyTracker.IsDirty(CurrentRecord));
        if (modalVisible == false)
        {
            dirtyTracker.Clear();
        }
    }

    public void OnEditContestChanged(EditContext context) => LocalEditContext = context;

    /// <summary>點狀態標籤切換啟用／停用：停用先確認，啟用直接切換；只改狀態，不經修改窗。</summary>
    private async Task OnToggleEnabledAsync(ProjectSetupAdapterModel record)
    {
        try
        {
            var enable = !record.IsEnabled;
            if (!enable && !await ConfirmDialog.AskAsync(ModalService, "停用專案監控設定", $"要停用「{record.Name}」嗎？", "停用"))
            {
                return;
            }

            await ShowResultAsync(await Api.SetEnabledAsync(record.Id, enable), $"已{(enable ? "啟用" : "停用")}「{record.Name}」");
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unhandled exception while changing projectSetup status.");
            ViewNotification.UnexpectedError(NotificationService, "切換專案監控設定狀態時發生未預期的錯誤，請稍後再試或聯絡系統管理員。", ex);
        }
    }

    private async Task OnDeleteAsync(ProjectSetupAdapterModel record)
    {
        try
        {
            if (!await ConfirmDialog.AskSoftDeleteRecordAsync(ModalService))
            {
                return;
            }

            await ShowResultAsync(await Api.DeleteAsync(record.Id), "刪除成功");
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unhandled exception while deleting projectSetup.");
            ViewNotification.UnexpectedError(NotificationService, "刪除專案監控設定時發生未預期的錯誤，請稍後再試或聯絡系統管理員。", ex);
        }
    }

    /// <summary>「刪除選取」：逐筆呼叫刪除 API（規則與稽核同單筆），能刪的刪、刪不掉的列出原因。</summary>
    private async Task OnBatchDeleteAsync()
    {
        try
        {
            var items = selectedRows.ToList();
            if (items.Count == 0 || !await BatchDelete.AskAsync(ModalService, items.Select(x => x.Name).ToList(), restorable: true))
            {
                return;
            }

            batchDeleting = true;
            var outcome = await BatchDelete.RunAsync(items, x => x.Id.ToString(), x => x.Name,
                x => Api.DeleteAsync(x.Id), Logger);
            BatchDelete.Notify(NotificationService, outcome);
            await ReloadAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unhandled exception while batch deleting projectSetup.");
            ViewNotification.UnexpectedError(NotificationService, "刪除專案監控設定時發生未預期的錯誤，請稍後再試或聯絡系統管理員。", ex);
        }
        finally
        {
            batchDeleting = false;
        }
    }

    private async Task OnRestoreAsync(ProjectSetupAdapterModel record)
    {
        try
        {
            if (!await ConfirmDialog.AskAsync(ModalService, "確認還原", $"要還原「{record.Name}」嗎？", "還原"))
            {
                return;
            }

            await ShowResultAsync(await Api.RestoreAsync(record.Id), "還原成功");
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unhandled exception while restoring projectSetup.");
            ViewNotification.UnexpectedError(NotificationService, "還原專案監控設定時發生未預期的錯誤，請稍後再試或聯絡系統管理員。", ex);
        }
    }

    private async Task OnPurgeAsync(ProjectSetupAdapterModel record)
    {
        try
        {
            if (!await ConfirmDialog.AskDestructiveAsync(ModalService, "永久刪除", $"永久刪除「{record.Name}」後無法復原。確定要永久刪除嗎？", "永久刪除"))
            {
                return;
            }

            await ShowResultAsync(await Api.PurgeAsync(record.Id), "已永久刪除");
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unhandled exception while purging projectSetup.");
            ViewNotification.UnexpectedError(NotificationService, "永久刪除專案監控設定時發生未預期的錯誤，請稍後再試或聯絡系統管理員。", ex);
        }
    }

    private async Task ShowResultAsync(VerifyRecordResult result, string successMessage)
    {
        if (!result.Success)
        {
            ViewNotification.Error(NotificationService, result.Message);
            return;
        }

        ViewNotification.Warning(NotificationService, successMessage);
        await ReloadAsync();
    }
}
