namespace MyProject.Dtos.Models;

/// <summary>專案監控設定（Web API 回傳；由 scripts/New-CrudModule.ps1 產生）。</summary>
public class ProjectSetupDto : ProjectSetupCreateUpdateDto
{
    /// <summary>已刪除（「顯示已刪除」清單用）。</summary>
    public bool IsDeleted { get; set; }

    /// <summary>刪除時間。</summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>刪除者帳號。</summary>
    public string? DeletedBy { get; set; }
}
