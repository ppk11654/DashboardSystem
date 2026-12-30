using MyProject.Models.AdapterModel;

namespace MyProject.Business.Services.DataAccess;

/// <summary>讀取目前啟用且未刪除的專案監控設定，供即時偵測使用。</summary>
public interface IProjectSetupMonitorReader
{
    Task<IReadOnlyList<ProjectSetupAdapterModel>> GetMonitorTargetsAsync();
}
