using System.Diagnostics;
using System.Net.Sockets;
using Microsoft.Data.Sqlite;
using MyProject.Business.Helpers;
using MyProject.Business.Services.DataAccess;
using Microsoft.Extensions.Options;
using MyProject.Dtos.Admins;

namespace MyProject.Web.ProjectMonitor;

/// <summary>
/// 專案監控儀表板的偵測服務實作。
///
/// 網站偵測以 HttpClient GET 目標 URL，以狀態碼是否成功與回應時間判斷正常／異常。
/// 資料庫偿測：SQLite 以 SqliteConnection 真正開啟連線；SQL Server／Azure SQL 無認證資訊，
/// 改以 TCP 埠可達性做為連線狀態的參考，避免在沒有認證時仍假裝能連線。
/// 偵測時間一律以 <see cref="TimeProvider.ToLocalUnzoned"/> 換成伺服器本地時間、不帶時差。
/// </summary>
public sealed class ProjectMonitorService : IProjectMonitorService
{
    private readonly int _httpTimeoutSeconds;
    private readonly int _dbTimeoutSeconds;
    private const int DefaultSqlServerPort = 1433;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TimeProvider _timeProvider;
    private readonly IProjectSetupMonitorReader _projectSetupMonitorReader;

    public ProjectMonitorService(
        IHttpClientFactory httpClientFactory,
        TimeProvider timeProvider,
        IOptions<ProjectMonitorOptions> options,
        IProjectSetupMonitorReader projectSetupMonitorReader)
    {
        _httpClientFactory = httpClientFactory;
        _timeProvider = timeProvider;
        _projectSetupMonitorReader = projectSetupMonitorReader;
        _httpTimeoutSeconds = options.Value.HttpTimeoutSeconds;
        _dbTimeoutSeconds = options.Value.DbTimeoutSeconds;
    }

    public async Task<IReadOnlyList<ProjectMonitorItemDto>> GetProjectsAsync()
        => (await _projectSetupMonitorReader.GetMonitorTargetsAsync())
            .Select(project => new ProjectMonitorItemDto(
                project.Env, project.Name, project.Client, project.Url, project.Server, project.Db, project.DbType))
            .ToList();

    public async Task<ProjectMonitorDto> DetectAsync(CancellationToken cancellationToken = default)
    {
        var projects = await GetProjectsAsync();
        var results = new List<ProjectMonitorResultDto>(projects.Count);

        foreach (var project in projects)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var (webIsNormal, webResponseTimeMs, webErrorMessage) = await DetectWebAsync(project.Url, cancellationToken);
            var (dbIsNormal, dbResponseTimeMs, dbErrorMessage) = await DetectDbAsync(project.DbType, project.Server, cancellationToken);

            results.Add(new ProjectMonitorResultDto(
                project.Env, project.Name, project.Client, project.Url, project.Server, project.Db, project.DbType,
                webIsNormal, webResponseTimeMs, webErrorMessage,
                dbIsNormal, dbResponseTimeMs, dbErrorMessage));
        }

        var detectedAtLocal = _timeProvider.ToLocalUnzoned(_timeProvider.GetUtcNow().UtcDateTime);

        return new ProjectMonitorDto(results, detectedAtLocal);
    }

    internal async Task<(bool IsNormal, int ResponseTimeMs, string? ErrorMessage)> DetectWebAsync(
        string url, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var client = _httpClientFactory.CreateClient("ProjectMonitor");
            client.Timeout = TimeSpan.FromSeconds(_httpTimeoutSeconds);
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("zh-TW");
            using var response = await client.GetAsync(url, cancellationToken);
            stopwatch.Stop();

            return response.IsSuccessStatusCode
                ? (true, (int)stopwatch.ElapsedMilliseconds, null)
                : (false, (int)stopwatch.ElapsedMilliseconds, $"HTTP {(int)response.StatusCode}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException || ex is TaskCanceledException)
        {
            stopwatch.Stop();
            return (false, (int)stopwatch.ElapsedMilliseconds, ex.GetType().Name);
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





