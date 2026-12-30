using System.ComponentModel.DataAnnotations;

namespace MyProject.AccessDatas.Models;

/// <summary>
/// 專案監控設定（由 scripts/New-CrudModule.ps1 產生）。
/// 實作 <see cref="IConcurrencyStamped"/>（樂觀並行）與 <see cref="ISoftDeletable"/>（刪除可還原）：
/// BackendDBContext 會自動套用 concurrency token 與軟刪除過濾器。
/// </summary>
public class ProjectSetup : IConcurrencyStamped, ISoftDeletable
{
    public int Id { get; set; }

    [Required(ErrorMessage = "環境不可為空白")]
    [StringLength(30)]
    public string Env { get; set; } = string.Empty;

    [Required(ErrorMessage = "名稱 不可為空白")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required(ErrorMessage = "顯示標籤不可為空白")]
    [StringLength(200)]
    public string Client { get; set; } = string.Empty;

    [Required(ErrorMessage = "網站 URL 不可為空白")]
    [StringLength(2048)]
    public string Url { get; set; } = string.Empty;

    [StringLength(255)]
    public string Server { get; set; } = string.Empty;

    [StringLength(200)]
    public string Db { get; set; } = string.Empty;

    [StringLength(50)]
    public string DbType { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string HttpMethod { get; set; } = "GET";

    [StringLength(4000)]
    public string? RequestBody { get; set; }

    public bool UseHongtuSignature { get; set; }

    /// <summary>是否啟用</summary>
    public bool IsEnabled { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    /// <summary>樂觀並行的版本號（見 <see cref="IConcurrencyStamped"/>）。</summary>
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>軟刪除旗標（見 <see cref="ISoftDeletable"/>）。</summary>
    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public string? DeletedBy { get; set; }
}
