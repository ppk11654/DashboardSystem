using System.Net;
using Microsoft.Extensions.Options;
using MyProject.Business.Services.DataAccess;
using MyProject.Dtos.Admins;
using MyProject.Models.AdapterModel;
using MyProject.Web.ProjectMonitor;

namespace MyProject.Tests;

/// <summary>專案監控儀表板偵測服務的單元測試。</summary>
public sealed class ProjectMonitorServiceTests
{
    private static ProjectMonitorOptions TestOptions() => new()
    {
        HttpTimeoutSeconds = 2,
        DbTimeoutSeconds = 2,
        Hongtu = new HongtuApiSigningOptions { AppKey = "test-app", SecretKey = "test-secret" },
    };

    private sealed class TestSetupReader : IProjectSetupMonitorReader
    {
        public Task<IReadOnlyList<ProjectSetupAdapterModel>> GetMonitorTargetsAsync()
            => Task.FromResult<IReadOnlyList<ProjectSetupAdapterModel>>(
            [
                new() { Env = "production", Name = "LK 雲考勤", Client = "LK · Production", Url = "http://210.61.2.211/LKRIMSWeb/Auths/login1", Server = "210.61.2.211,55997", Db = "RIMS_Attendance", DbType = "SQL Server" },
                new() { Env = "production", Name = "LK 企業入口", Client = "LK · Production", Url = "http://210.61.2.211/LKWeb40/Login.aspx", Server = "210.61.2.211,55997", Db = "LKBlzdb", DbType = "SQL Server" },
                new() { Env = "production", Name = "LK 薪資", Client = "LK · Production", Url = "http://210.61.2.211/LKWeb20/", Server = "210.61.2.211,55997", Db = "LKdb", DbType = "SQL Server" },
                new() { Env = "production", Name = "HCCMS 報關系統", Client = "HCCMS · Production · Azure", Url = "https://hccmsweb-hueycvaueafza4c2.japanwest-01.azurewebsites.net/Auths/login2", Server = "sl-dbp.database.windows.net,1433", Db = "hccms", DbType = "Azure SQL" },
                new() { Env = "staging", Name = "LK 雲考勤", Client = "LK · Staging · ngrok", Url = "https://slstage.ap.ngrok.io/LKRIMSWeb/Auths/login1", Server = "1.tcp.jp.ngrok.io,20629", Db = "RIMS_Attendance", DbType = "SQL Server" },
                new() { Env = "staging", Name = "SLBlazor", Client = "SL · Staging · ngrok", Url = "https://slstage.ap.ngrok.io/SLBlzWeb/Auths/login1", Server = "1.tcp.jp.ngrok.io,20629", Db = "SLBlazorDB", DbType = "SQL Server" },
                new() { Env = "staging", Name = "HCCMS 報關系統", Client = "HCCMS · Staging · ngrok", Url = "https://slstage.ap.ngrok.io/HCCMSWeb/Auths/login2", Server = "1.tcp.jp.ngrok.io,20629", Db = "hccms", DbType = "SQL Server" },
                new() { Env = "staging", Name = "Dashboard", Client = "Dashboard · Staging", Url = "https://dashboard.jkstage.cc/", Server = @"C:\Data\MyProject\DB\BackendDB.db", Db = "BackendDB.db", DbType = "SQLite" },
                new() { Env = "staging", Name = "HongTu 人員 API", Client = "HongTu · Staging VPN", Url = "http://192.168.1.2/v1/api/person/list", HttpMethod = "POST", RequestBody = "{\"pageNum\":1,\"pageSize\":1}", UseHongtuSignature = true },
                new() { Env = "staging", Name = "HongTu 設備 API", Client = "HongTu · Staging VPN", Url = "http://192.168.1.2/v1/api/device/list", HttpMethod = "POST", RequestBody = "{\"pageNum\":1,\"pageSize\":1}", UseHongtuSignature = true },
                new() { Env = "staging", Name = "HongTu 考勤明細 API", Client = "HongTu · Staging VPN", Url = "http://192.168.1.2/v1/api/attendance/detail/page", HttpMethod = "POST", RequestBody = "{\"pageNum\":1,\"pageSize\":1,\"startDate\":\"{{todayStartUnixMs}}\",\"endDate\":\"{{todayEndUnixMs}}\"}", UseHongtuSignature = true },
                new() { Env = "staging", Name = "HongTu 日考勤統計 API", Client = "HongTu · Staging VPN", Url = "http://192.168.1.2/v1/api/attendance/person/statistic/day/list", HttpMethod = "POST", RequestBody = "{\"pageNum\":1,\"pageSize\":1,\"startTime\":\"{{today}}\",\"endTime\":\"{{today}}\"}", UseHongtuSignature = true },
            ]);
    }

    // spectra-scenario: project-monitor / Detect the LK enterprise login page
    [Fact]
    public async Task DetectWeb_可達_URL_應回_normal()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, "ok");
        var factory = new StubHttpClientFactory(handler);
        var service = new ProjectMonitorService(factory, new ManualTimeProvider(DateTimeOffset.UtcNow), Microsoft.Extensions.Options.Options.Create(TestOptions()), new TestSetupReader());

        var (isNormal, responseTimeMs, errorMessage) = await service.DetectWebAsync("http://example.com/", CancellationToken.None);

        Assert.True(isNormal);
        Assert.InRange(responseTimeMs, 0, int.MaxValue);
        Assert.Null(errorMessage);
        Assert.Single(handler.Requests);
        Assert.Equal("http://example.com/", handler.Requests[0].RequestUri?.ToString());
        Assert.Equal("zh-TW", handler.Requests[0].Headers.AcceptLanguage.Single().Value);
    }

    [Fact]
    public async Task DetectWeb_不可達_URL_應回_abnormal()
    {
        var handler = StubHttpMessageHandler.Throws(new HttpRequestException("連線失敗"));
        var factory = new StubHttpClientFactory(handler);
        var service = new ProjectMonitorService(factory, new ManualTimeProvider(DateTimeOffset.UtcNow), Microsoft.Extensions.Options.Options.Create(TestOptions()), new TestSetupReader());

        var (isNormal, responseTimeMs, errorMessage) = await service.DetectWebAsync("http://unreachable.example.invalid/", CancellationToken.None);

        Assert.False(isNormal);
        Assert.NotNull(errorMessage);
    }

    [Fact]
    public async Task DetectHttp_簽章_POST_應送出本文及新簽章並回傳狀態碼()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, "{\"code\":0}");
        var factory = new StubHttpClientFactory(handler);
        var timeProvider = new ManualTimeProvider(new DateTimeOffset(2026, 12, 22, 1, 0, 0, TimeSpan.Zero));
        var service = new ProjectMonitorService(factory, timeProvider, Microsoft.Extensions.Options.Options.Create(TestOptions()), new TestSetupReader());
        const string body = "{\"pageNum\":1,\"pageSize\":1,\"startTime\":\"{{today}}\",\"endTime\":\"{{today}}\"}";

        var result = await service.DetectHttpAsync("http://192.168.1.2/v1/api/person/list", "POST", body, true, CancellationToken.None);

        Assert.True(result.IsNormal);
        Assert.Equal(200, result.StatusCode);
        Assert.Null(result.ErrorMessage);
        Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.Contains("\"startTime\":\"2026-12-22\"", handler.RequestBodies[0]);
        Assert.Contains("cappkey", handler.Requests[0].Headers.Select(x => x.Key));
        Assert.Contains("ctimestamp", handler.Requests[0].Headers.Select(x => x.Key));
        Assert.Contains("cnonce", handler.Requests[0].Headers.Select(x => x.Key));
        Assert.Contains("csign", handler.Requests[0].Headers.Select(x => x.Key));
        Assert.NotEmpty(handler.Requests[0].Headers.GetValues("csign").Single());
    }

    [Fact]
    public async Task DetectHttp_非成功回應_應顯示狀態碼及錯誤訊息()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.Unauthorized, "{\"message\":\"signature expired\"}");
        var service = new ProjectMonitorService(new StubHttpClientFactory(handler), new ManualTimeProvider(DateTimeOffset.UtcNow), Microsoft.Extensions.Options.Options.Create(TestOptions()), new TestSetupReader());

        var result = await service.DetectHttpAsync("http://192.168.1.2/v1/api/person/list", "POST", "{}", true, CancellationToken.None);

        Assert.False(result.IsNormal);
        Assert.Equal(401, result.StatusCode);
        Assert.Contains("signature expired", result.ErrorMessage);
    }

    [Fact]
    public async Task DetectHttp_缺少簽章設定_不送請求並回設定錯誤()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, "ok");
        var options = Microsoft.Extensions.Options.Options.Create(new ProjectMonitorOptions { Hongtu = new HongtuApiSigningOptions() });
        var service = new ProjectMonitorService(new StubHttpClientFactory(handler), new ManualTimeProvider(DateTimeOffset.UtcNow), options, new TestSetupReader());

        var result = await service.DetectHttpAsync("http://192.168.1.2/v1/api/person/list", "POST", "{}", true, CancellationToken.None);

        Assert.False(result.IsNormal);
        Assert.Null(result.StatusCode);
        Assert.Contains("簽章", result.ErrorMessage);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task DetectDb_正確_SQLite_路徑_應回_normal()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        var service = new ProjectMonitorService(
            new StubHttpClientFactory(StubHttpMessageHandler.Json(HttpStatusCode.OK, "ok")),
            new ManualTimeProvider(DateTimeOffset.UtcNow),
            Microsoft.Extensions.Options.Options.Create(TestOptions()), new TestSetupReader());

        var (isNormal, responseTimeMs, errorMessage) = await service.DetectDbAsync("SQLite", tempFile, CancellationToken.None);

        Assert.True(isNormal);
        Assert.Null(errorMessage);
    }

    [Fact]
    public async Task DetectDb_錯誤_SQLite_路徑_應回_abnormal()
    {
        var service = new ProjectMonitorService(
            new StubHttpClientFactory(StubHttpMessageHandler.Json(HttpStatusCode.OK, "ok")),
            new ManualTimeProvider(DateTimeOffset.UtcNow),
            Microsoft.Extensions.Options.Options.Create(TestOptions()), new TestSetupReader());

        var (isNormal, responseTimeMs, errorMessage) = await service.DetectDbAsync("SQLite", @"C:\不存在的資料夾\不存在的資料庫.db", CancellationToken.None);

        Assert.False(isNormal);
        Assert.NotNull(errorMessage);
    }

    [Fact]
    public void ParseDbEndpoint_host_逗號埠_應解析正確()
    {
        var (host, port) = ProjectMonitorService.ParseDbEndpoint("sl-dbp.database.windows.net,1433");

        Assert.Equal("sl-dbp.database.windows.net", host);
        Assert.Equal(1433, port);
    }

    // spectra-scenario: project-monitor / Probe SQL Server on its configured port
    [Fact]
    public async Task GetProjectsAsync_Production_SQLServer_uses_configured_port()
    {
        var service = new ProjectMonitorService(
            new StubHttpClientFactory(StubHttpMessageHandler.Json(HttpStatusCode.OK, "ok")),
            new ManualTimeProvider(DateTimeOffset.UtcNow),
            Microsoft.Extensions.Options.Options.Create(TestOptions()), new TestSetupReader());

        var projects = await service.GetProjectsAsync();
        var productionServer = Assert.Single(projects, item =>
            item.Env == "production" && item.DbType == "SQL Server" && item.Name == "LK 企業入口");
        var (host, port) = ProjectMonitorService.ParseDbEndpoint(productionServer.Server);

        Assert.Equal("210.61.2.211", host);
        Assert.Equal(55997, port);
    }

    // spectra-scenario: project-monitor / Monitor the staging HCCMS login URL
    [Fact]
    public async Task GetProjectsAsync_Staging_HCCMS_uses_direct_https_login_url()
    {
        var service = new ProjectMonitorService(
            new StubHttpClientFactory(StubHttpMessageHandler.Json(HttpStatusCode.OK, "ok")),
            new ManualTimeProvider(DateTimeOffset.UtcNow),
            Microsoft.Extensions.Options.Options.Create(TestOptions()), new TestSetupReader());

        var projects = await service.GetProjectsAsync();
        var stagingHccms = Assert.Single(projects, item => item.Env == "staging" && item.Name == "HCCMS 報關系統");

        Assert.Equal(
            "https://slstage.ap.ngrok.io/HCCMSWeb/Auths/login2",
            stagingHccms.Url);
    }

    [Fact]
    public void ParseDbEndpoint_named_instance_應剝除埠名()
    {
        var (host, port) = ProjectMonitorService.ParseDbEndpoint("210.61.2.211\\SQL2K16");

        Assert.Equal("210.61.2.211", host);
        Assert.Equal(1433, port);
    }

    [Fact]
    public void ParseDbEndpoint_純主機名_應用預設埠()
    {
        var (host, port) = ProjectMonitorService.ParseDbEndpoint("1.tcp.jp.ngrok.io");

        Assert.Equal("1.tcp.jp.ngrok.io", host);
        Assert.Equal(1433, port);
    }

    [Fact]
    public async Task DetectAsync_偵測時間應為_伺服器本地時間_不帶時區偏移()
    {
        // 測試環境時區為 UTC+8，UTC 08:00 對應本地 16:00。
        var timeProvider = new ManualTimeProvider(new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero));
        var service = new ProjectMonitorService(
            new StubHttpClientFactory(StubHttpMessageHandler.Json(HttpStatusCode.OK, "ok")),
            timeProvider,
            Microsoft.Extensions.Options.Options.Create(TestOptions()), new TestSetupReader());

        var dto = await service.DetectAsync(CancellationToken.None);

        // ToLocalUnzoned 只換時區不帶偏移：UTC 08:00 → 本地 16:00，Kind 為 Unspecified。
        Assert.Equal(new DateTime(2026, 12, 11, 16, 0, 0), dto.DetectedAtLocal);
        Assert.Equal(DateTimeKind.Unspecified, dto.DetectedAtLocal.Kind);
    }

    [Fact]
    public async Task DetectAsync_應回傳所有預設專案的偵測結果()
    {
        var service = new ProjectMonitorService(
            new StubHttpClientFactory(StubHttpMessageHandler.Json(HttpStatusCode.OK, "ok")),
            new ManualTimeProvider(DateTimeOffset.UtcNow),
            Microsoft.Extensions.Options.Options.Create(TestOptions()), new TestSetupReader());

        var dto = await service.DetectAsync(CancellationToken.None);

        Assert.Equal(12, dto.Items.Count);
        Assert.All(dto.Items, item =>
        {
            Assert.False(string.IsNullOrWhiteSpace(item.Env));
            Assert.False(string.IsNullOrWhiteSpace(item.Name));
            Assert.False(string.IsNullOrWhiteSpace(item.Url));
        });
    }
}


