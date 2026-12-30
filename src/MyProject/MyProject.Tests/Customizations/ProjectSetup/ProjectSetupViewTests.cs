using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AntDesign;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using MyProject.Business.Services.Other;
using MyProject.Dtos.Commons;
using MyProject.Dtos.Models;
using MyProject.Models.Others;
using MyProject.Share.Helpers;
using MyProject.Web.Client.Api;
using MyProject.Web.Client.Auth;
using MyProject.Web.Client.Commons;
using MyProject.Web.Client.Views.ProjectSetups;
using MyProject.Web.Components.Commons;

namespace MyProject.Tests.Components;

public sealed class ProjectSetupViewTests : ComponentTestBase
{
    private readonly SetupHandler handler = new();

    public ProjectSetupViewTests()
    {
        Services.AddLogging();
        Services.AddSingleton(new CurrentUserService { CurrentUser = { IsAdmin = true, IsAuthenticated = true } });
        TestPagePermissions.AddTo(Services);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") };
        Services.AddSingleton(sp => new ClientSession(http, new TokenStore(sp.GetRequiredService<IJSRuntime>()), sp.GetRequiredService<NavigationManager>(), NullLogger<ClientSession>.Instance));
        Services.AddSingleton(sp => new ApiClient(http, sp.GetRequiredService<ClientSession>(), sp.GetRequiredService<NavigationManager>(), NullLogger<ApiClient>.Instance));
        Services.AddSingleton<ServerReachability>();
        Services.AddScoped<ListQueryNavigator>();
        Services.AddScoped<UnsavedChanges>();
        Services.AddSingleton<ProjectSetupApi>();
        Services.AddSingleton<ClientErrorCapture>();
        Services.AddSingleton<IAuditHistorySource, ApiAuditHistorySource>();
    }

    // spectra-scenario: project-setup / Maintain monitored project settings
    [Fact]
    public void SavedWebsiteAndDatabaseDetails_ShouldBeVisibleInTheSetupList()
    {
        Render<AntContainer>();
        handler.SetProject(new ProjectSetupDto
        {
            Id = 1,
            Env = "staging",
            Name = "HCCMS 報關系統",
            Client = "HCCMS · Staging · ngrok",
            Url = "https://setup.example.test/HCCMSWeb",
            Server = "db.setup.example.test,20629",
            Db = "hccms",
            DbType = "SQL Server",
            IsEnabled = true,
            UpdatedAt = new DateTime(2026, 12, 18, 10, 0, 0),
        });

        var view = Render<ProjectSetupViewView>();

        view.WaitForAssertion(() => Assert.Contains("https://setup.example.test/HCCMSWeb", view.Markup, StringComparison.Ordinal));
        Assert.Contains("db.setup.example.test,20629", view.Markup, StringComparison.Ordinal);
        Assert.Contains("HCCMS · Staging · ngrok", view.Markup, StringComparison.Ordinal);
        Assert.Contains("hccms", view.Markup, StringComparison.Ordinal);
        Assert.Contains("SQL Server", view.Markup, StringComparison.Ordinal);
    }

    private sealed class SetupHandler : HttpMessageHandler
    {
        private ProjectSetupDto project = new();

        public void SetProject(ProjectSetupDto value) => project = value;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var data = new PagedResult<ProjectSetupDto>
            {
                Items = [project],
                TotalCount = 1,
                PageIndex = 1,
                PageSize = 20,
                TotalPages = 1,
            };
            var response = ApiResult<PagedResult<ProjectSetupDto>>.SuccessResult(data);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(response, options: JsonSerializerOptions.Web),
            });
        }
    }
}
