using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using MyProject.Business.Services.Other;
using MyProject.Dtos.Admins;
using MyProject.Dtos.Commons;
using MyProject.Share.Helpers;
using MyProject.Web.Client.Api;
using MyProject.Web.Client.Auth;
using MyProject.Web.Client.Commons;
using MyProject.Web.Client.Views.Admins;

namespace MyProject.Tests.Components;

public sealed class ProjectMonitorPresentationTests : ComponentTestBase
{
    private readonly MonitorHandler handler = new();

    public ProjectMonitorPresentationTests()
    {
        Services.AddLogging();
        Services.AddSingleton(new CurrentUserService { CurrentUser = { IsAdmin = true, IsAuthenticated = true } });
        TestPagePermissions.AddTo(Services);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") };
        Services.AddSingleton(sp => new ClientSession(http, new TokenStore(sp.GetRequiredService<IJSRuntime>()), sp.GetRequiredService<NavigationManager>(), NullLogger<ClientSession>.Instance));
        Services.AddSingleton(sp => new ApiClient(http, sp.GetRequiredService<ClientSession>(), sp.GetRequiredService<NavigationManager>(), NullLogger<ApiClient>.Instance));
        Services.AddSingleton<ProjectMonitorApi>();
        Services.AddSingleton<ClientErrorCapture>();
        handler.SetItems(Items());
    }

    // spectra-scenario: project-monitor / View dashboard summary and project cards
    [Fact]
    public void Dashboard_ShouldShowTotalsAverageAndLiveProjectCards()
    {
        var view = Render<ProjectMonitorView>();

        view.WaitForAssertion(() => Assert.Equal(4, view.FindAll(".project-monitor-stat").Count));
        Assert.Contains("4", view.Find("[data-stat='projects']").TextContent, StringComparison.Ordinal);
        Assert.Contains("2 / 4", view.Find("[data-stat='websites']").TextContent, StringComparison.Ordinal);
        Assert.Contains("181 ms", view.Find("[data-stat='websites']").TextContent, StringComparison.Ordinal);
        Assert.Contains("2 / 3", view.Find("[data-stat='databases']").TextContent, StringComparison.Ordinal);
        Assert.Contains("0 / 4", view.Find("[data-stat='schedules']").TextContent, StringComparison.Ordinal);
        Assert.Equal(4, view.FindAll(".project-monitor-card").Count);
        Assert.Contains(view.FindAll(".project-monitor-environment-header"), x => x.TextContent.Contains("Production 正式環境", StringComparison.Ordinal));
        Assert.Contains(view.FindAll(".project-monitor-environment-header"), x => x.TextContent.Contains("Staging 測試環境", StringComparison.Ordinal));
        Assert.Contains("10:00:00", view.Find(".project-monitor-checked-at").TextContent, StringComparison.Ordinal);
        Assert.Equal("/project-setup", view.Find(".project-monitor-setup-link").GetAttribute("href"));
        Assert.Contains("專案監控設定", view.Find(".project-monitor-setup-link").TextContent, StringComparison.Ordinal);
        Assert.Contains("正常", view.Find("[data-project='LK 雲考勤'] .project-monitor-website-status").TextContent, StringComparison.Ordinal);
        Assert.Contains("HTTP 200", view.Find("[data-project='LK 雲考勤'] .project-monitor-website-status").TextContent, StringComparison.Ordinal);
        Assert.Contains("100 ms", view.Find("[data-project='LK 雲考勤'] .project-monitor-website-status").TextContent, StringComparison.Ordinal);
        Assert.Contains("異常", view.Find("[data-project='SL 薪資'] .project-monitor-database-status").TextContent, StringComparison.Ordinal);
        Assert.Contains("未設定", view.Find("[data-project='LK 雲考勤'] .project-monitor-schedule").TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("模擬", view.Markup, StringComparison.Ordinal);
        Assert.Contains("is-api", view.Find("[data-project='HongTu API'] .project-monitor-row").ClassName, StringComparison.Ordinal);
        Assert.Contains("signature invalid", view.Find("[data-project='HongTu API'] .project-monitor-website-status").TextContent, StringComparison.Ordinal);
        Assert.Empty(view.FindAll("[data-project='HongTu API'] .project-monitor-database-status"));
    }

    // spectra-scenario: project-monitor / View shared database servers
    [Fact]
    public void SharedDatabaseServers_ShouldShowEachServerAndItsProjectCount()
    {
        var view = Render<ProjectMonitorView>();

        view.WaitForAssertion(() => Assert.Contains("db.example.test · 2", view.Find(".project-monitor-infra").TextContent, StringComparison.Ordinal));
        Assert.Contains("sqlite.db · 1", view.Find(".project-monitor-infra").TextContent, StringComparison.Ordinal);
    }

    // spectra-scenario: project-monitor / Filter and search projects
    [Fact]
    public void EnvironmentFilterAndSearch_ShouldApplyTogetherAcrossProjectAndDatabaseFields()
    {
        var view = Render<ProjectMonitorView>();
        view.WaitForAssertion(() => Assert.Equal(4, view.FindAll(".project-monitor-card").Count));

        view.Find("[data-filter='Production']").Click();
        view.Find("#project-monitor-search").Input("Payroll");

        Assert.Single(view.FindAll(".project-monitor-card"));
        Assert.Equal("SL 薪資", view.Find(".project-monitor-card h3").TextContent.Trim());
    }

    // spectra-scenario: project-monitor / No projects match
    [Fact]
    public void NoMatchingProject_ShouldShowEmptyResultInsteadOfCards()
    {
        var view = Render<ProjectMonitorView>();
        view.WaitForAssertion(() => Assert.Equal(4, view.FindAll(".project-monitor-card").Count));

        view.Find("#project-monitor-search").Input("missing-project");

        Assert.Empty(view.FindAll(".project-monitor-card"));
        Assert.NotEmpty(view.FindAll(".project-monitor-empty"));
    }

    // spectra-scenario: project-monitor / Refresh uses live detection
    [Fact]
    public async Task Refresh_ShouldRequestLiveResultsAndRenderTheirStatusesAndResponseTimes()
    {
        var view = Render<ProjectMonitorView>();
        view.WaitForAssertion(() => Assert.Equal(4, view.FindAll(".project-monitor-card").Count));
        Assert.Equal(1, handler.RequestCount);

        handler.SetItems(Items(webMs: 456, firstWebIsNormal: false), new DateTime(2026, 12, 18, 10, 5, 0));
        await view.Find(".project-monitor-refresh").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        view.WaitForAssertion(() => Assert.Contains("456 ms", view.Find("[data-project='LK 雲考勤'] .project-monitor-website-status").TextContent, StringComparison.Ordinal));
        Assert.Contains("異常", view.Find("[data-project='LK 雲考勤'] .project-monitor-website-status").TextContent, StringComparison.Ordinal);
        Assert.Contains("10:05:00", view.Find(".project-monitor-checked-at").TextContent, StringComparison.Ordinal);
        Assert.Equal(2, handler.RequestCount);
    }

    private static IReadOnlyList<ProjectMonitorResultDto> Items(int webMs = 100, bool firstWebIsNormal = true) =>
    [
        new("Production", "LK 雲考勤", "LK Production", "https://site.example.test/login", "GET", "db.example.test", "Attendance", "SQL Server", firstWebIsNormal, webMs, firstWebIsNormal ? 200 : 503, firstWebIsNormal ? null : "HTTP 503", true, true, 38, null),
        new("Production", "SL 薪資", "SL Production", "https://payroll.example.test", "GET", "db.example.test", "Payroll", "SQL Server", true, 200, 200, null, true, false, 50, "unavailable"),
        new("Staging", "Dashboard", "SL Staging", "https://staging.example.test", "GET", "sqlite.db", "Dashboard", "SQLite", false, 300, null, "unavailable", true, true, 5, null),
        new("Staging", "HongTu API", "HongTu · Staging VPN", "http://192.168.1.2/v1/api/person/list", "POST", "", "", "", false, 124, 401, "HTTP 401: signature invalid", false, true, 0, null),
    ];

    private sealed class MonitorHandler : HttpMessageHandler
    {
        private IReadOnlyList<ProjectMonitorResultDto> items = [];
        private DateTime detectedAtLocal = new(2026, 12, 18, 10, 0, 0);

        public int RequestCount { get; private set; }

        public void SetItems(IReadOnlyList<ProjectMonitorResultDto> results, DateTime? detectedAt = null)
        {
            items = results;
            detectedAtLocal = detectedAt ?? new DateTime(2026, 12, 18, 10, 0, 0);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            var response = ApiResult<ProjectMonitorDto>.SuccessResult(new ProjectMonitorDto(items, detectedAtLocal));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(response, options: JsonSerializerOptions.Web),
            });
        }
    }
}
