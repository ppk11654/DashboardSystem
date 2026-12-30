using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyProject.Business.Helpers;
using MyProject.Business.Services.DataAccess;
using MyProject.Business.Services.Other;
using MyProject.Dtos.Commons;
using MyProject.Dtos.Models;
using MyProject.Models.AdapterModel;
using MyProject.Models.Systems;
using MyProject.Share.Helpers;
using MyProject.Web.Auditing;
using MyProject.Web.Auth;
using MyProject.Web.Client.Api;
using MyProject.Web.Export;
using MyProject.Web.Filters;

namespace MyProject.Web.Controllers;

/// <summary>
/// 專案監控設定的 Web API（由 scripts/New-CrudModule.ps1 產生）。WASM 頁面只用這組端點；一律回 <c>ApiResult</c>，
/// 每個端點以 [HasPermission] 做動作級授權。規則、並行衝突、軟刪除與稽核都在 <see cref="ProjectSetupService"/>（與畫面共用一份），
/// 失敗依種類回 404／409／400／500（<see cref="ControllerVerifyResultExtensions.FromVerify(ControllerBase, VerifyRecordResult, string)"/>）。
/// </summary>
[Route("api/v1/[controller]")]
[ApiController]
[ApiValidationFilter]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class ProjectSetupController : ControllerBase
{
    private const string TargetType = "ProjectSetup";

    private static readonly string[] SortableFields =
    [
        nameof(ProjectSetupAdapterModel.Name),
        nameof(ProjectSetupAdapterModel.IsEnabled),
        nameof(ProjectSetupAdapterModel.CreatedAt),
        nameof(ProjectSetupAdapterModel.UpdatedAt),
    ];

    /// <summary>匯出 Excel 的欄位。</summary>
    internal static readonly IReadOnlyList<ExportColumn<ProjectSetupAdapterModel>> ExportColumns =
    [
        new("名稱", x => x.Name, Width: 24),
        new("HTTP Method", x => x.HttpMethod, Width: 12),
        new("URL", x => x.Url, Width: 40),
        new("JSON 本文", x => x.RequestBody, Width: 48),
        new("HongTu 簽章", x => x.UseHongtuSignature, Width: 14),
        new("資料庫端點", x => x.Server, Width: 28),
        new("資料庫名稱", x => x.Db, Width: 20),
        new("資料庫類型", x => x.DbType, Width: 16),
        new("描述", x => x.Description, Width: 40),
        new("啟用", x => x.IsEnabled, Width: 8),
        new("建立時間", x => x.CreatedAt, TabularExport.DateTimeFormat, 18),
        new("更新時間", x => x.UpdatedAt, TabularExport.DateTimeFormat, 18),
        new("刪除時間", x => x.DeletedAt, TabularExport.DateTimeFormat, 18),
        new("刪除者", x => x.DeletedBy, Width: 14),
    ];

    private readonly ILogger<ProjectSetupController> logger;
    private readonly ProjectSetupService service;
    private readonly IAuditLogService auditLogService;
    private readonly CurrentUserService currentUserService;

    public ProjectSetupController(
        ILogger<ProjectSetupController> logger,
        ProjectSetupService service,
        IAuditLogService auditLogService,
        CurrentUserService currentUserService)
    {
        this.logger = logger;
        this.service = service;
        this.auditLogService = auditLogService;
        this.currentUserService = currentUserService;
    }

    /// <summary>單筆（WASM 頁開修改窗時呼叫，拿到最新的版本號）；寫一筆「查看」稽核。</summary>
    [HttpGet("{id}")]
    [HasPermission(MagicObjectHelper.角色_專案監控設定, PermissionActions.View)]
    public async Task<ActionResult<ApiResult<ProjectSetupDto>>> GetById(int id)
    {
        var item = await service.GetAsync(id);
        if (item.Id == 0)
        {
            return NotFound(ApiResult<ProjectSetupDto>.NotFoundResult($"找不到 ID 為 {id} 的專案監控設定"));
        }

        await ViewAudit.WriteAsync(auditLogService, currentUserService, AuditActions.ProjectSetup.View, TargetType,
            id.ToString(System.Globalization.CultureInfo.InvariantCulture), $"name={item.Name}");
        return Ok(ApiResult<ProjectSetupDto>.SuccessResult(ProjectSetupDtoMapper.ToDto(item), "取得專案監控設定成功"));
    }

    /// <summary>清單（含「顯示已刪除」）；RecordSearch 為 true 時寫一筆搜尋稽核。</summary>
    [HttpPost("search")]
    [HasPermission(MagicObjectHelper.角色_專案監控設定, PermissionActions.View)]
    public async Task<ActionResult<ApiResult<PagedResult<ProjectSetupDto>>>> Search([FromBody] ProjectSetupSearchRequestDto request)
    {
        if (ForbidDeletedList(request.Deleted) is { } forbidden)
        {
            return forbidden;
        }

        var dataRequest = ToDataRequest(request);
        var result = request.Deleted ? await service.GetDeletedAsync(dataRequest) : await service.GetAsync(dataRequest, request.IsEnabled);
        if (request.RecordSearch)
        {
            await ViewAudit.WriteSearchAsync(auditLogService, currentUserService, AuditActions.ProjectSetup.Search, TargetType,
                AuditSearchCondition.Text("keyword", request.Keyword), AuditSearchCondition.Of("showDeleted", request.Deleted));
        }

        return Ok(ApiResult<PagedResult<ProjectSetupDto>>.SuccessResult(new PagedResult<ProjectSetupDto>
        {
            Items = result.Result.Select(ProjectSetupDtoMapper.ToDto).ToList(),
            TotalCount = result.Count,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalPages = (int)Math.Ceiling(result.Count / (double)request.PageSize),
        }, "搜尋專案監控設定成功"));
    }

    /// <summary>存檔前的名稱檢查；Id 有值時是修改（要有修改權限，範圍外的回 404），否則是新增（要有新增權限）。</summary>
    [HttpPost("check")]
    [HasPermission(MagicObjectHelper.角色_專案監控設定, PermissionActions.View)]
    public async Task<ActionResult<ApiResult>> Check([FromBody] ProjectSetupCreateUpdateDto dto)
    {
        var model = ProjectSetupDtoMapper.ToModel(dto);
        var action = model.Id > 0 ? PermissionActions.Edit : PermissionActions.Create;
        if (this.ForbidUnless(PermissionRules.CanAccessAction(currentUserService.CurrentUser, MagicObjectHelper.角色_專案監控設定, action), "你沒有權限儲存專案監控設定。") is { } forbidden)
        {
            return forbidden;
        }

        if (model.Id > 0 && (await service.GetAsync(model.Id)).Id == 0)
        {
            return NotFound(ApiResult.NotFoundResult($"找不到 ID 為 {model.Id} 的專案監控設定"));
        }

        var result = model.Id > 0 ? await service.BeforeUpdateCheckAsync(model) : await service.BeforeAddCheckAsync(model);
        return this.FromVerify(result, "可以儲存");
    }

    [HttpPost]
    [HasPermission(MagicObjectHelper.角色_專案監控設定, PermissionActions.Create)]
    public async Task<ActionResult<ApiResult<ProjectSetupDto>>> Create([FromBody] ProjectSetupCreateUpdateDto dto)
    {
        var model = ProjectSetupDtoMapper.ToModel(dto);
        model.Id = 0;

        // 名稱重複先擋（去空白、不分大小寫）；唯一索引只比對原字串，大小寫不同擋不下。
        var check = await service.BeforeAddCheckAsync(model);
        if (!check.Success)
        {
            return this.FromVerify<ProjectSetupDto>(check, () => null!, string.Empty);
        }

        return this.FromVerify(await service.AddAsync(model), () => ProjectSetupDtoMapper.ToDto(model), "新增專案監控設定成功");
    }

    [HttpPut("{id}")]
    [HasPermission(MagicObjectHelper.角色_專案監控設定, PermissionActions.Edit)]
    public async Task<ActionResult<ApiResult>> Update(int id, [FromBody] ProjectSetupCreateUpdateDto dto)
    {
        if (id != dto.Id)
        {
            return BadRequest(ApiResult.ValidationError("路由 ID 與資料 ID 不一致"));
        }

        // 樂觀並行：PUT 必須帶上 GET 取得的版本號，否則無法判斷是否覆蓋了別人的修改。
        if (string.IsNullOrWhiteSpace(dto.ConcurrencyStamp))
        {
            return BadRequest(ApiResult.ValidationError("ConcurrencyStamp 為必填：請帶上 GET 取得的版本號（用來避免覆蓋別人的修改）。"));
        }

        var model = ProjectSetupDtoMapper.ToModel(dto);

        // 先看範圍再比對名稱：範圍外的一律 404，不會因為名稱重複回 409 而透露它存在。
        if ((await service.GetAsync(id)).Id == 0)
        {
            return NotFound(ApiResult.NotFoundResult($"找不到 ID 為 {id} 的專案監控設定"));
        }

        var check = await service.BeforeUpdateCheckAsync(model);
        if (!check.Success)
        {
            return this.FromVerify(check, string.Empty);
        }

        return this.FromVerify(await service.UpdateAsync(model), "更新專案監控設定成功");
    }

    /// <summary>點狀態標籤切換啟用／停用（只改狀態，換版本號）。</summary>
    [HttpPut("{id:int}/enabled")]
    [HasPermission(MagicObjectHelper.角色_專案監控設定, PermissionActions.Edit)]
    public async Task<ActionResult<ApiResult>> SetEnabled(int id, [FromBody] SetEnabledRequestDto request)
        => this.FromVerify(await service.SetEnabledAsync(id, request.Enabled), request.Enabled ? "已啟用" : "已停用");

    /// <summary>軟刪除：可在「顯示已刪除」中還原或永久刪除。</summary>
    [HttpDelete("{id}")]
    [HasPermission(MagicObjectHelper.角色_專案監控設定, PermissionActions.Delete)]
    public async Task<ActionResult<ApiResult>> Delete(int id)
        => this.FromVerify(await service.DeleteAsync(id), "刪除專案監控設定成功");

    [HttpPost("{id:int}/restore")]
    [HasPermission(MagicObjectHelper.角色_專案監控設定, PermissionActions.Delete)]
    public async Task<ActionResult<ApiResult>> Restore(int id)
        => this.FromVerify(await service.RestoreAsync(id), "還原成功");

    /// <summary>永久刪除：只能對已刪除的資料執行。</summary>
    [HttpDelete("{id:int}/purge")]
    [HasPermission(MagicObjectHelper.角色_專案監控設定, PermissionActions.Delete)]
    public async Task<ActionResult<ApiResult>> Purge(int id)
        => this.FromVerify(await service.PurgeAsync(id), "已永久刪除");

    /// <summary>匯出 Excel：與清單同一個查詢，超過上限筆數回 400 與原因；寫一筆匯出稽核。</summary>
    [HttpPost("export")]
    [HasPermission(MagicObjectHelper.角色_專案監控設定, PermissionActions.View)]
    public async Task<IActionResult> Export([FromBody] ProjectSetupSearchRequestDto request)
    {
        if (ForbidDeletedList(request.Deleted) is { } forbidden)
        {
            return forbidden;
        }

        var outcome = await BusinessExports.BuildAsync(
            r => request.Deleted ? service.GetDeletedAsync(r) : service.GetAsync(r, request.IsEnabled),
            ToDataRequest(request), "專案監控設定", "project-setup", ExportColumns);
        if (outcome.Error is { } error)
        {
            return BadRequest(ApiResult.ValidationError(error));
        }

        logger.LogInformation("ProjectSetup export downloaded. Rows={Rows}", outcome.Rows);
        await BusinessExports.WriteAuditAsync(auditLogService, currentUserService, AuditActions.ProjectSetup.Export, TargetType, outcome.Rows, request.Deleted);
        return File(outcome.Content!, TabularExport.XlsxContentType, outcome.FileName);
    }

    /// <summary>「顯示已刪除」與畫面相同，要有刪除權限。</summary>
    private ObjectResult? ForbidDeletedList(bool deleted)
        => deleted
            ? this.ForbidUnless(PermissionRules.CanAccessAction(currentUserService.CurrentUser, MagicObjectHelper.角色_專案監控設定, PermissionActions.Delete), "檢視已刪除的專案監控設定需要刪除權限。")
            : null;

    private static DataRequest ToDataRequest(ProjectSetupSearchRequestDto request)
    {
        var sortField = ControllerVerifyResultExtensions.ResolveSortField<ProjectSetupAdapterModel>(request.SortBy, SortableFields);
        return new DataRequest
        {
            Search = request.Keyword ?? string.Empty,
            SortField = sortField ?? string.Empty,
            SortDescending = sortField is null ? null : request.SortDescending,
            CurrentPage = request.PageIndex,
            PageSize = request.PageSize,
            Take = request.PageSize,
        };
    }
}
