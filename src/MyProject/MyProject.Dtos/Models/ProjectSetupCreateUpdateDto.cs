using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MyProject.Dtos.Models;

/// <summary>專案監控設定的新增與修改（Web API；由 scripts/New-CrudModule.ps1 產生）。</summary>
public class ProjectSetupCreateUpdateDto
{
    /// <summary>
    /// 樂觀並行的版本號。PUT 必填：請帶上 GET 取得的值；與資料庫目前的值不同代表別人已先修改，回 409。POST 會忽略這個欄位。
    /// </summary>
    [JsonPropertyName("concurrencyStamp")]
    public string? ConcurrencyStamp { get; set; }

    /// <summary>唯一代碼（修改時與路由的 id 相同；新增時由資料庫配號）。</summary>
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [Required(ErrorMessage = "環境不可為空白")]
    [StringLength(30)]
    [JsonPropertyName("env")]
    public string Env { get; set; } = string.Empty;

    [Required(ErrorMessage = "名稱 不可為空白")]
    [StringLength(200, ErrorMessage = "名稱長度不可超過 200 字元")]
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "描述長度不可超過 2000 字元")]
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "顯示標籤不可為空白")]
    [StringLength(200)]
    [JsonPropertyName("client")]
    public string Client { get; set; } = string.Empty;

    [Required(ErrorMessage = "網站 URL 不可為空白")]
    [StringLength(2048)]
    [Url(ErrorMessage = "網站 URL 格式錯誤")]
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [Required(ErrorMessage = "資料庫伺服器不可為空白")]
    [StringLength(255)]
    [JsonPropertyName("server")]
    public string Server { get; set; } = string.Empty;

    [Required(ErrorMessage = "資料庫名稱不可為空白")]
    [StringLength(200)]
    [JsonPropertyName("db")]
    public string Db { get; set; } = string.Empty;

    [Required(ErrorMessage = "資料庫類型不可為空白")]
    [StringLength(50)]
    [JsonPropertyName("dbType")]
    public string DbType { get; set; } = string.Empty;

    [JsonPropertyName("isEnabled")]
    public bool IsEnabled { get; set; } = true;

    [JsonPropertyName("createdAt")]
    public DateTime? CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime? UpdatedAt { get; set; }
}
