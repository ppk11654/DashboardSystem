using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace MyProject.Models.AdapterModel;

/// <summary>專案監控設定的畫面模型（由 scripts/New-CrudModule.ps1 產生）。⚠️ 檢視編輯前一律先 <see cref="Clone"/>。</summary>
public class ProjectSetupAdapterModel : ICloneable, IValidatableObject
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

    [StringLength(255)]
    public string Server { get; set; } = string.Empty;

    [StringLength(200)]
    public string Db { get; set; } = string.Empty;

    [StringLength(50)]
    public string DbType { get; set; } = string.Empty;

    [Required(ErrorMessage = "HTTP Method 不可為空白")]
    [StringLength(10)]
    public string HttpMethod { get; set; } = "GET";

    [StringLength(4000, ErrorMessage = "JSON 本文長度不可超過 4000 字元")]
    public string? RequestBody { get; set; }

    public bool UseHongtuSignature { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ProjectSetupAdapterModel Clone() => (ProjectSetupAdapterModel)((ICloneable)this).Clone();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var isGet = string.Equals(HttpMethod, "GET", StringComparison.OrdinalIgnoreCase);
        var isPost = string.Equals(HttpMethod, "POST", StringComparison.OrdinalIgnoreCase);
        if (!isGet && !isPost)
        {
            yield return new ValidationResult("HTTP Method 僅支援 GET 或 POST", [nameof(HttpMethod)]);
        }

        if (!string.IsNullOrWhiteSpace(RequestBody))
        {
            if (!isPost)
            {
                yield return new ValidationResult("只有 POST 可以設定 JSON 本文", [nameof(RequestBody), nameof(HttpMethod)]);
            }

            var invalidJson = false;
            try
            {
                using var _ = JsonDocument.Parse(RequestBody);
            }
            catch (JsonException)
            {
                invalidJson = true;
            }
            if (invalidJson) yield return new ValidationResult("JSON 本文格式錯誤", [nameof(RequestBody)]);
        }

        if (UseHongtuSignature && !isPost)
        {
            yield return new ValidationResult("HongTu 簽章只支援 POST", [nameof(UseHongtuSignature), nameof(HttpMethod)]);
        }

        var hasDatabaseValue = !string.IsNullOrWhiteSpace(Server) || !string.IsNullOrWhiteSpace(Db) || !string.IsNullOrWhiteSpace(DbType);
        if (hasDatabaseValue)
        {
            if (string.IsNullOrWhiteSpace(Server)) yield return new ValidationResult("資料庫伺服器不可為空白", [nameof(Server)]);
            if (string.IsNullOrWhiteSpace(Db)) yield return new ValidationResult("資料庫名稱不可為空白", [nameof(Db)]);
            if (string.IsNullOrWhiteSpace(DbType)) yield return new ValidationResult("資料庫類型不可為空白", [nameof(DbType)]);
        }
    }

    object ICloneable.Clone() => MemberwiseClone();
}
