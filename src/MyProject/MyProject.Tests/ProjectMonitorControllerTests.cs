using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MyProject.AccessDatas;
using MyProject.AccessDatas.Models;
using MyProject.Business.Helpers;
using MyProject.Dtos.Admins;
using MyProject.Dtos.Auths;
using MyProject.Dtos.Commons;
using MyProject.Share.Helpers;
using MyProject.Web;

namespace MyProject.Tests;

[Collection(nameof(IntegrationHostCollection))]
public sealed class ProjectMonitorControllerTests : IClassFixture<ApiTestApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly ApiTestApplicationFactory factory;

    public ProjectMonitorControllerTests(ApiTestApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task 管理員呼叫_應回_200_並回傳十二個受監控專案()
    {
        using var client = factory.CreateClient();
        await AuthorizeAdminAsync(client);

        var response = await client.GetAsync("/api/v1/project-monitor");

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected 200 but got {(int)response.StatusCode}. Body: {body}");

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResult<ProjectMonitorDto>>(json, JsonOptions);
        Assert.NotNull(result);
        Assert.True(result.Success, result.Message);
        Assert.Equal(12, result.Data!.Items.Count);
        Assert.NotEqual(default, result.Data.DetectedAtLocal);
    }

    [Fact]
    public async Task 非管理員呼叫_應回_403()
    {
        var account = $"monitor-limited-{Guid.NewGuid():N}";
        const string password = "monitor-limited-pass";

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BackendDBContext>();
            db.MyUser.Add(new MyUser
            {
                Account = account,
                Name = "受限使用者",
                Status = true,
                IsAdmin = false,
                Password = SecurePasswordHasher.HashPassword(password),
            });
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login", new LoginRequestDto
        {
            Account = account,
            Password = password,
        });
        var loginResult = await ReadApiResultAsync<TokenResponseDto>(login);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginResult.Data!.AccessToken);

        var response = await client.GetAsync("/api/v1/project-monitor");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResult<object>>(json, JsonOptions);
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Equal(403, result.StatusCode);
    }

    private static async Task AuthorizeAdminAsync(HttpClient client)
    {
        var loginResult = await LoginAsAsync(client, "support", "support");
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginResult.Data!.AccessToken);
    }

    private static async Task<ApiResult<TokenResponseDto>> LoginAsAsync(HttpClient client, string account, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/Auth/login", new LoginRequestDto
        {
            Account = account,
            Password = password,
        });
        var result = await ReadApiResultAsync<TokenResponseDto>(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        return result;
    }

    private static async Task<ApiResult<T>> ReadApiResultAsync<T>(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApiResult<T>>(json, JsonOptions);
        Assert.NotNull(result);
        return result!;
    }
}



