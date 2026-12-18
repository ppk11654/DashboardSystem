namespace MyProject.Dtos.Admins;

/// <summary>受監控專案的組態項目（來自程式碼預設清單，不含連線帳號與密碼）。</summary>
public sealed record ProjectMonitorItemDto(string Env, string Name, string Client, string Url, string Server, string Db, string DbType);

/// <summary>單一專案的偵測結果。</summary>
public sealed record ProjectMonitorResultDto(
    string Env,
    string Name,
    string Client,
    string Url,
    string Server,
    string Db,
    string DbType,
    bool WebIsNormal,
    int WebResponseTimeMs,
    string? WebErrorMessage,
    bool DbIsNormal,
    int DbResponseTimeMs,
    string? DbErrorMessage);

/// <summary>一次偵測的完整回應，偵測時間為伺服器本地時間、不帶時區偏移。</summary>
public sealed record ProjectMonitorDto(
    IReadOnlyList<ProjectMonitorResultDto> Items,
    DateTime DetectedAtLocal);
