using System.ComponentModel.DataAnnotations;

namespace MyProject.Models.AdapterModel;

/// <summary>專案監控設定的畫面模型（由 scripts/New-CrudModule.ps1 產生）。⚠️ 檢視編輯前一律先 <see cref="Clone"/>。</summary>
public class ProjectSetupAdapterModel : ICloneable
{
    /// <summary>軟刪除狀態（只由實體對應過來，供「顯示已刪除」清單使用）。</summary>
    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public string? DeletedBy { get; set; }

    /// <summary>樂觀並行的版本號：開啟編輯時的值，存檔時用來比對資料是否已被別人修改。</summary>
    public string ConcurrencyStamp { get; set; } = string.Empty;

    public int Id { get; set; }

    [Required(ErrorMessage = "環境不可為空白")]
    [StringLength(30)]
    public string Env { get; set; } = string.Empty;

    [Required(ErrorMessage = "名稱 不可為空白")]
    [StringLength(200, ErrorMessage = "名稱長度不可超過 200 字元")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "描述長度不可超過 2000 字元")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "顯示標籤不可為空白")]
    [StringLength(200)]
    public string Client { get; set; } = string.Empty;

    [Required(ErrorMessage = "網站 URL 不可為空白")]
    [StringLength(2048)]
    [Url(ErrorMessage = "網站 URL 格式錯誤")]
    public string Url { get; set; } = string.Empty;

    [Required(ErrorMessage = "資料庫伺服器不可為空白")]
    [StringLength(255)]
    public string Server { get; set; } = string.Empty;

    [Required(ErrorMessage = "資料庫名稱不可為空白")]
    [StringLength(200)]
    public string Db { get; set; } = string.Empty;

    [Required(ErrorMessage = "資料庫類型不可為空白")]
    [StringLength(50)]
    public string DbType { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ProjectSetupAdapterModel Clone() => (ProjectSetupAdapterModel)((ICloneable)this).Clone();

    object ICloneable.Clone() => MemberwiseClone();
}
