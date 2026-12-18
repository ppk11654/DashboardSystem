using MyProject.Dtos.Admins;
using MyProject.Dtos.Commons;

namespace MyProject.Web.Client.Api;

/// <summary>專案監控儀表板頁的 API 用戶端（0.10.x 起；只限管理員）。</summary>
public sealed class ProjectMonitorApi
{
    private const string BaseUrl = "api/v1/project-monitor";
    private readonly ApiClient api;

    public ProjectMonitorApi(ApiClient api)
    {
        this.api = api;
    }

    public Task<ApiResult<ProjectMonitorDto>> DetectAsync() => api.GetAsync<ProjectMonitorDto>(BaseUrl);
}
