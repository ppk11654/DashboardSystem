using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Net.Sockets;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MyProject.Business.Helpers;
using MyProject.Business.Services.DataAccess;
using Microsoft.Extensions.Options;
using MyProject.Dtos.Admins;
using MyProject.Models.AdapterModel;

namespace MyProject.Web.ProjectMonitor;

/// <summary>
/// 專案監控儀表板的偵測服務實作。
///
/// HTTP 偵測依設定送出 GET／POST，以狀態碼是否成功與回應時間判斷正常／異常；HongTu 簽章每次動態產生。
/// 資料庫偵測：SQLite 以 SqliteConnection 真正開啟連線；SQL Server／Azure SQL 無認證資訊，
/// 改以 TCP 埠可達性做為連線狀態的參考，避免在沒有認證時仍假裝能連線。
/// 偵測時間一律以 <see cref="TimeProvider.ToLocalUnzoned"/> 換成伺服器本地時間、不帶時差。
/// </summary>
public sealed class ProjectMonitorService : IProjectMonitorService
{
    private readonly int _httpTimeoutSeconds;
    private readonly int _dbTimeoutSeconds;
    private readonly HongtuApiSigningOptions _hongtu;
    private const int DefaultSqlServerPort = 1433;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TimeProvider _timeProvider;
    private readonly IProjectSetupMonitorReader _projectSetupMonitorReader;
    private readonly ILogger<ProjectMonitorService> _logger;

    public ProjectMonitorService(
        IHttpClientFactory httpClientFactory,
        TimeProvider timeProvider,
        IOptions<ProjectMonitorOptions> options,
        IProjectSetupMonitorReader projectSetupMonitorReader,
        ILogger<ProjectMonitorService>? logger = null)
    {
        _httpClientFactory = httpClientFactory;
        _timeProvider = timeProvider;
        _projectSetupMonitorReader = projectSetupMonitorReader;
        _logger = logger ?? NullLogger<ProjectMonitorService>.Instance;
        _httpTimeoutSeconds = options.Value.HttpTimeoutSeconds;
        _dbTimeoutSeconds = options.Value.DbTimeoutSeconds;
        _hongtu = options.Value.Hongtu;
    }

    public async Task<IReadOnlyList<ProjectMonitorItemDto>> GetProjectsAsync()
        => (await _projectSetupMonitorReader.GetMonitorTargetsAsync())
            .Select(project => new ProjectMonitorItemDto(
                project.Env, project.Name, project.Client, project.Url, project.HttpMethod, project.Server, project.Db, project.DbType, IsDbConfigured(project)))
            .ToList();

    public async Task<ProjectMonitorDto> DetectAsync(CancellationToken cancellationToken = default)
    {
        var projects = await _projectSetupMonitorReader.GetMonitorTargetsAsync();
        var results = new List<ProjectMonitorResultDto>(projects.Count);

        foreach (var project in projects)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var web = await DetectHttpAsync(project.Url, project.HttpMethod, project.RequestBody, project.UseHongtuSignature, cancellationToken);
            var dbIsConfigured = IsDbConfigured(project);
            var (dbIsNormal, dbResponseTimeMs, dbErrorMessage) = dbIsConfigured
                ? await DetectDbAsync(project.DbType, project.Server, cancellationToken)
                : (true, 0, (string?)null);

            results.Add(new ProjectMonitorResultDto(
                project.Env, project.Name, project.Client, project.Url, project.HttpMethod, project.Server, project.Db, project.DbType,
                web.IsNormal, web.ResponseTimeMs, web.StatusCode, web.ErrorMessage,
                dbIsConfigured, dbIsNormal, dbResponseTimeMs, dbErrorMessage));
        }

        var detectedAtLocal = _timeProvider.ToLocalUnzoned(_timeProvider.GetUtcNow().UtcDateTime);

        return new ProjectMonitorDto(results, detectedAtLocal);
    }

    internal async Task<(bool IsNormal, int ResponseTimeMs, string? ErrorMessage)> DetectWebAsync(
        string url, CancellationToken cancellationToken)
    {
        var result = await DetectHttpAsync(url, "GET", null, false, cancellationToken);
        return (result.IsNormal, result.ResponseTimeMs, result.ErrorMessage);
    }

    internal async Task<(bool IsNormal, int ResponseTimeMs, int? StatusCode, string? ErrorMessage)> DetectHttpAsync(
        string url, string method, string? configuredBody, bool useHongtuSignature, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var body = ResolveBody(configuredBody ?? string.Empty);
            if (useHongtuSignature && (string.IsNullOrWhiteSpace(_hongtu.AppKey) || string.IsNullOrWhiteSpace(_hongtu.SecretKey)))
            {
                return (false, 0, null, "HongTu 簽章環境變數未設定");
            }

            using var client = _httpClientFactory.CreateClient("ProjectMonitor");
            client.Timeout = TimeSpan.FromSeconds(_httpTimeoutSeconds);
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("zh-TW");
            using var request = new HttpRequestMessage(new HttpMethod(method), url);
            if (method.Equals("POST", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrEmpty(body))
            {
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
            }

            if (useHongtuSignature)
            {
                AddHongtuSignature(request, body);
            }

            using var response = await client.SendAsync(request, cancellationToken);
            stopwatch.Stop();

            return response.IsSuccessStatusCode
                ? (true, (int)stopwatch.ElapsedMilliseconds, (int)response.StatusCode, null)
                : (false, (int)stopwatch.ElapsedMilliseconds, (int)response.StatusCode, await ReadErrorSummaryAsync(response));
        }
        catch (Exception ex) when (ex is not OperationCanceledException || ex is TaskCanceledException)
        {
            stopwatch.Stop();
            return (false, (int)stopwatch.ElapsedMilliseconds, null, $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    internal async Task<(bool IsNormal, int ResponseTimeMs, string? ErrorMessage)> DetectDbAsync(
        string dbType, string server, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            if (string.Equals(dbType, "SQLite", StringComparison.OrdinalIgnoreCase))
            {
                using var connection = new SqliteConnection($"Data Source={server}");
                await connection.OpenAsync(cancellationToken);
                stopwatch.Stop();
                return (true, (int)stopwatch.ElapsedMilliseconds, null);
            }

            // SQL Server / Azure SQL：沒有認證資訊，改以 TCP 埠可達性做為連線狀態的參考。
            var (host, port) = ParseDbEndpoint(server);
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            var connectTask = socket.ConnectAsync(host, port, cancellationToken).AsTask();
            var delayTask = Task.Delay(TimeSpan.FromSeconds(_dbTimeoutSeconds), cancellationToken);
            if (await Task.WhenAny(connectTask, delayTask) != connectTask)
            {
                stopwatch.Stop();
                return (false, (int)stopwatch.ElapsedMilliseconds, "逾時");
            }

            await connectTask;
            stopwatch.Stop();
            return (true, (int)stopwatch.ElapsedMilliseconds, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || ex is TaskCanceledException)
        {
            stopwatch.Stop();
            return (false, (int)stopwatch.ElapsedMilliseconds, ex.GetType().Name);
        }
    }

    private static bool IsDbConfigured(ProjectSetupAdapterModel project)
        => !string.IsNullOrWhiteSpace(project.DbType)
            && !string.IsNullOrWhiteSpace(project.Server)
            && !string.IsNullOrWhiteSpace(project.Db);

    private string ResolveBody(string body)
    {
        if (body.Length == 0)
        {
            return body;
        }

        var localNow = _timeProvider.GetLocalNow();
        var localDate = localNow.Date;
        var start = new DateTimeOffset(localDate, localNow.Offset).ToUnixTimeMilliseconds();
        var end = new DateTimeOffset(localDate.AddDays(1).AddMilliseconds(-1), localNow.Offset).ToUnixTimeMilliseconds();
        return body
            .Replace("{{today}}", localDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{{todayStartUnixMs}}", start.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{{todayEndUnixMs}}", end.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private void AddHongtuSignature(HttpRequestMessage request, string body)
    {
        var uri = request.RequestUri!.PathAndQuery;
        var method = request.Method.Method.ToUpperInvariant();
        var bodyMd5 = Md5Lower(body);
        var timestamp = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        var nonce = RandomNumberGenerator.GetInt32(1_000_000, 10_000_000).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var signatureText = $"{uri}-{method}--{bodyMd5}-{_hongtu.SecretKey}-{timestamp}-{nonce}-{_hongtu.AppKey}";

        request.Headers.TryAddWithoutValidation("cappkey", _hongtu.AppKey);
        request.Headers.TryAddWithoutValidation("ctimestamp", timestamp);
        request.Headers.TryAddWithoutValidation("cnonce", nonce);
        request.Headers.TryAddWithoutValidation("csign", Md5Lower(signatureText));
    }

    private static string Md5Lower(string value)
        => Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(value)));

    private async Task<string> ReadErrorSummaryAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var name in new[] { "message", "msg", "error", "detail" })
                {
                    if (document.RootElement.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
                    {
                        var message = value.GetString();
                        if (!string.IsNullOrWhiteSpace(message))
                        {
                            return $"HTTP {(int)response.StatusCode}: {message[..Math.Min(message.Length, 300)]}";
                        }
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Non-JSON response bodies can contain HTML or sensitive content; expose only the status code.
            _logger.LogDebug("ProjectMonitor HTTP error body is not JSON. StatusCode={StatusCode}", (int)response.StatusCode);
        }

        return $"HTTP {(int)response.StatusCode}";
    }

    internal static (string Host, int Port) ParseDbEndpoint(string server)
    {
        var host = server;
        var port = DefaultSqlServerPort;

        var comma = server.IndexOf(',');
        if (comma >= 0)
        {
            host = server[..comma];
            if (int.TryParse(server[(comma + 1)..], out var parsed))
            {
                port = parsed;
            }
        }
        else
        {
            var backslash = server.IndexOf('\\');
            if (backslash >= 0)
            {
                host = server[..backslash];
            }
        }

        return (host, port);
    }
}





