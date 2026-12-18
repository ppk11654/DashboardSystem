using MyProject.AccessDatas.Models;
using MyProject.Business.Helpers;
using MyProject.Models.AdapterModel;
using Riok.Mapperly.Abstractions;

namespace MyProject.Business.Mappers;

/// <summary>
/// 專案監控設定的對應（由 scripts/New-CrudModule.ps1 產生；Mapperly 在編譯時產生程式碼）。
/// 「→ 實體」以 <see cref="NameNormalizer"/> 正規化名稱、不帶軟刪除欄位（刪除與還原只經由服務，見 SoftDeleteHelper）。
/// 畫面模型或實體新增欄位卻沒有對應時，建置會失敗（RMG012）：要對應就補來源，不要對應就加 [MapperIgnoreTarget]。
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ProjectSetupMapper
{
    public static partial ProjectSetupAdapterModel ToModel(ProjectSetup source);

    public static partial List<ProjectSetupAdapterModel> ToModels(IEnumerable<ProjectSetup> source);

    [MapperIgnoreTarget(nameof(ProjectSetup.IsDeleted))]
    [MapperIgnoreTarget(nameof(ProjectSetup.DeletedAt))]
    [MapperIgnoreTarget(nameof(ProjectSetup.DeletedBy))]
    [MapProperty(nameof(ProjectSetupAdapterModel.Name), nameof(ProjectSetup.Name), Use = nameof(NormalizeName))]
    public static partial ProjectSetup ToEntity(ProjectSetupAdapterModel source);

    [UserMapping(Default = false)]
    private static string NormalizeName(string? name) => NameNormalizer.Normalize(name);
}
