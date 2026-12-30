using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyProject.Dtos.Admins;
using MyProject.Dtos.Commons;
using MyProject.Web.Filters;
using MyProject.Web.ProjectMonitor;

namespace MyProject.Web.Controllers;

/// <summary>
/// 專案監控儀表板頁的 Web API，只限管理員。每次開頁或重新整理時執行網站 HTTP 與資料庫連線偵測，
/// 偵測時間為伺服器本地時間、不帶時區偏移；不顯示資料庫連線帳號與密碼。
/// </summary>
[Route("api/v1/project-monitor")]
[ApiController]
[ApiValidationFilter]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[AdminOnly]
public sealed class ProjectMonitorController : ControllerBase
{
    private readonly IProjectMonitorService _projectMonitorService;
    private readonly ILogger<ProjectMonitorController> _logger;

    public ProjectMonitorController(
        IProjectMonitorService projectMonitorService,
        ILogger<ProjectMonitorController> logger)
    {
        _projectMonitorService = projectMonitorService;
        _logger = logger;
    }

    /// <summary>回傳受監控專案清單與即時偵測結果。</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResult<ProjectMonitorDto>>> Get()
    {
        var dto = await _projectMonitorService.DetectAsync(HttpContext.RequestAborted);
        _logger.LogInformation(
            "Project monitor detection completed. ItemCount={ItemCount}, DetectedAtLocal={DetectedAtLocal}",
            dto.Items.Count,
            dto.DetectedAtLocal);
        return Ok(ApiResult<ProjectMonitorDto>.SuccessResult(dto, "取得專案監控偵測結果成功"));
    }
}
