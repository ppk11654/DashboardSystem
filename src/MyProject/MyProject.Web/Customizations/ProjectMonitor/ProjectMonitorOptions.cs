namespace MyProject.Web.ProjectMonitor;

/// <summary>專案監控儀表板的偵測選項。</summary>
public sealed class ProjectMonitorOptions
{
    /// <summary>網站 HTTP 偵測逾時（秒），預設 10。</summary>
    public int HttpTimeoutSeconds { get; set; } = 10;

    /// <summary>資料庫連線偵測逾時（秒），預設 5。</summary>
    public int DbTimeoutSeconds { get; set; } = 5;

    /// <summary>HongTu API 簽章設定；部署時由 ProjectMonitor__Hongtu__AppKey 與 SecretKey 環境變數提供。</summary>
    public HongtuApiSigningOptions Hongtu { get; set; } = new();
}

public sealed class HongtuApiSigningOptions
{
    public string AppKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
}
