using MyProject.Dtos.Commons;
using MyProject.Dtos.Models;
using MyProject.Models.AdapterModel;

namespace MyProject.Web.Client.Api;

/// <summary>
/// 專案監控設定的 API 用戶端（由 scripts/New-CrudModule.ps1 產生）：固定端點見 <see cref="CrudApi{TDto, TSearch}"/>。
/// 在 MyProject.Web.Client/Program.cs 登記（產生器已自動登記）。
/// </summary>
public sealed class ProjectSetupApi : CrudApi<ProjectSetupDto, ProjectSetupSearchRequestDto>
{
    public ProjectSetupApi(ApiClient api)
        : base(api, "ProjectSetup")
    {
    }
}

/// <summary>
/// 專案監控設定的 API 資料（<see cref="ProjectSetupDto"/>）與畫面資料（<see cref="ProjectSetupAdapterModel"/>）互轉（由 scripts/New-CrudModule.ps1 產生）。
/// WASM 頁面與伺服器的 ProjectSetupController 共用這一份。
/// </summary>
public static class ProjectSetupDtoMapper
{
    public static ProjectSetupDto ToDto(ProjectSetupAdapterModel model) => new()
    {
        Id = model.Id,
        Env = model.Env,
        Name = model.Name,
        Description = model.Description,
        Client = model.Client,
        Url = model.Url,
        HttpMethod = model.HttpMethod,
        RequestBody = model.RequestBody,
        UseHongtuSignature = model.UseHongtuSignature,
        Server = model.Server,
        Db = model.Db,
        DbType = model.DbType,
        IsEnabled = model.IsEnabled,
        CreatedAt = model.CreatedAt,
        UpdatedAt = model.UpdatedAt,
        ConcurrencyStamp = model.ConcurrencyStamp,
        IsDeleted = model.IsDeleted,
        DeletedAt = model.DeletedAt,
        DeletedBy = model.DeletedBy,
    };

    public static ProjectSetupAdapterModel ToModel(ProjectSetupCreateUpdateDto dto)
    {
        var model = new ProjectSetupAdapterModel
        {
            Id = dto.Id ?? 0,
            Env = dto.Env,
            Name = dto.Name,
            Description = dto.Description,
            Client = dto.Client,
            Url = dto.Url,
            HttpMethod = dto.HttpMethod,
            RequestBody = dto.RequestBody,
            UseHongtuSignature = dto.UseHongtuSignature,
            Server = dto.Server,
            Db = dto.Db,
            DbType = dto.DbType,
            IsEnabled = dto.IsEnabled,
            ConcurrencyStamp = dto.ConcurrencyStamp ?? string.Empty,
            CreatedAt = dto.CreatedAt ?? default,
            UpdatedAt = dto.UpdatedAt ?? default,
        };

        if (dto is ProjectSetupDto full)
        {
            model.IsDeleted = full.IsDeleted;
            model.DeletedAt = full.DeletedAt;
            model.DeletedBy = full.DeletedBy;
        }

        return model;
    }
}
