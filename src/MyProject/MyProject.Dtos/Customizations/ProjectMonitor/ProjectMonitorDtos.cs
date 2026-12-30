namespace MyProject.Dtos.Admins;

/// <summary>受監控專案的公開設定（不含 POST 本文中的任何內容或簽章密鑰）。</summary>
public sealed record ProjectMonitorItemDto(string Env, string Name, string Client, string Url, string HttpMethod, string Server, string Db, string DbType, bool DbIsConfigured);

/// <summary>單一 HTTP 及資料庫目標的偵測結果。</summary>
public sealed record ProjectMonitorResultDto(
    string Env,
    string Name,
    string Client,
    string Url,
    string HttpMethod,
    string Server,
    string Db,
    string DbType,
    bool WebIsNormal,
    int WebResponseTimeMs,
    int? WebStatusCode,
    string? WebErrorMessage,
    bool DbIsConfigured,
    bool DbIsNormal,
    int DbResponseTimeMs,
    string? DbErrorMessage);

/// <summary>一次偵測的完整回應，偵測時間為伺服器本地時間、不帶時區偏移。</summary>
public sealed record ProjectMonitorDto(
    IReadOnlyList<ProjectMonitorResultDto> Items,
    DateTime DetectedAtLocal);
