using MyProject.Dtos.Admins;

namespace MyProject.Web.ProjectMonitor;

/// <summary>專案監控儀表板的偵測服務：讀取受監控專案清單，並偵測 HTTP 目標與已設定的資料庫連線狀態。</summary>
public interface IProjectMonitorService
{
    /// <summary>受監控專案的組態清單（來自已保存設定，不含資料庫帳密）。</summary>
    Task<IReadOnlyList<ProjectMonitorItemDto>> GetProjectsAsync();

    /// <summary>對每個受監控專案執行網站 HTTP 與資料庫連線偵測，偵測時間為伺服器本地時間、不帶時區偏移。</summary>
    Task<ProjectMonitorDto> DetectAsync(CancellationToken cancellationToken = default);
}
