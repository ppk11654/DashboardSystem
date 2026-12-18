namespace MyProject.Web.ProjectMonitor;

/// <summary>專案監控儀表板的偵測選項。</summary>
public sealed class ProjectMonitorOptions
{
    /// <summary>網站 HTTP 偵測逾時（秒），預設 10。</summary>
    public int HttpTimeoutSeconds { get; set; } = 10;

    /// <summary>資料庫連線偵測逾時（秒），預設 5。</summary>
    public int DbTimeoutSeconds { get; set; } = 5;
}
