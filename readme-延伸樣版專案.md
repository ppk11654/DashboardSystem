# 📖 範本架構與三層同步更新指南

本專案（`NET10-Blazor-Starter`）採用 **「上游開源樣板 → 本機/GitHub 客製範本 → 下游衍生專案」** 的三層架構。

```text
上游開源樣板
    └─ git fetch / merge → NET10-Blazor-Starter（本機/GitHub 客製範本）
                                  ├─ dotnet new install → 本機範本快取（供新專案使用）
                                  └─ SyncBackPro → 既有下游衍生專案
```

換句話說，上游更新先進入本專案；既有下游專案則以 **SyncBackPro** 從本專案同步更新。更新順序與各階段的用途見第三節。

為了讓所有衍生專案能透過 **SyncBackPro** 直接實體覆蓋更新，`.template.config/template.json` 已透過自訂符號（`slnFileName`）設定更名規則：建立新專案時，外層專案資料夾、方案檔（例如 `ExampleSystem.slnx`）與 `.vscode/tasks.json` 內的方案路徑會使用新名稱；`src/MyProject/` 目錄、子專案檔名（`MyProject.*.csproj`）、程式碼與命名空間則保留 `MyProject.*`。本文的 `ExampleSystem` 僅為虛構範例名稱。

---

## 🏁 一、 初始環境設定（僅需執行一次）

### 🔗 1. 綁定上游 GitHub 倉庫與合併保護（Upstream）

確保本機範本倉庫同時連接「自己的 GitHub (`origin`)」與「原始作者倉庫 (`upstream`)」，並啟用 `ours` 合併驅動程式以保護 `.template.config/template.json` 不被上游覆蓋：

```powershell
cd D:\Projects-Git\NET10-Blazor-Starter
git remote add upstream https://github.com/vulcanlee/NET10-Blazor-Starter.git
git remote -v

# 啟用合併保護（搭配根目錄 .gitattributes 的 merge=ours 規則）
git config merge.ours.driver true
```

* **驗證方式**：終端機同時列出 `origin` 與 `upstream` 兩組遠端位址。
* **小提醒（換新電腦開發時）**：`.gitattributes` 會跟著您的 GitHub 倉庫走，但 `git config merge.ours.driver true` 儲存在本機 `.git/config` 中。未來若在新電腦 `git clone` 本倉庫，請在新電腦補執行一次 `git config merge.ours.driver true` 即可生效。

### 📦 2. 註冊安裝本機 .NET 專案範本（支援 VS 2026 與 VS Code）

將本專案註冊為本機全域範本：

```powershell
dotnet new install D:\Projects-Git\NET10-Blazor-Starter\ --force
```

* **驗證方式**：終端機顯示 `Success: D:\Projects-Git\NET10-Blazor-Starter\ installed the following templates: NET10 Blazor Starter Template (net10-blazor)`。

---

## 🚀 二、 建立新衍生專案（以下以 `ExampleSystem` 示範）

可任選以下三種方式建立新專案，三者共用同一套範本引擎：

### A：透過終端機 CLI 建立

```powershell
cd D:\Projects-Git
dotnet new net10-blazor -n ExampleSystem
```

### B：透過 Visual Studio 2026 建立

1. 開啟 Visual Studio 2026 → **建立新專案**。
2. 搜尋 `NET10 Blazor` 或 `net10-blazor`，選擇 **NET10 Blazor Starter Template**。
3. 專案名稱輸入 `ExampleSystem`，位置選擇 `D:\Projects-Git\` 後建立。

### C：透過 VS Code 建立（需安裝 C# Dev Kit）

1. 按下 `Ctrl`+`Shift`+`P` → 執行 **`.NET: New Project...`**。
2. 選擇 **NET10 Blazor Starter Template**，存放目錄務必改選 `D:\Projects-Git`，輸入專案名稱 `ExampleSystem`。

* **驗證方式**：檢查 `D:\Projects-Git\ExampleSystem\src\MyProject\`，確認方案檔已自動更名為 `ExampleSystem.slnx`、子專案維持 `MyProject.Web.csproj` 等，且 `.vscode\tasks.json` 已指向 `ExampleSystem.slnx`。執行 `dotnet build .\ExampleSystem\src\MyProject\ExampleSystem.slnx`，確認建置通過。
* **新專案設定檔的外部資源路徑修改**：
  建立新專案後，`src\MyProject\MyProject.Web\appsettings.json` 中的 `SystemSettings` 區塊是**每個下游專案必須自行建立及修改**的設定，因為 `appsettings*.json` 已列入 SyncBackPro 排除清單，不會被範本同步覆蓋。

  主要修改項目：

  - `SystemSettings.ExternalFileSystem`：將 12 個資料路徑（資料庫、上下載、日誌、備份、資料保護金鑰等）改成該專案實際使用的資料夾。預設路徑是 `C:\temp\MyProject\...`，正式環境必須修改。
  - `SystemSettings.SystemInformation`：設定系統名稱、說明與版本；版本格式為 `Major.Minor.Patch (YYYY/MM/DD)`。
  - `NLog:BasePath`：設定日誌根目錄，正式環境必須修改。
  - `AllowedHosts`：設定允許的主機名稱，正式環境必須修改。
  - `BootstrapSettings`：設定內建管理員資料；`SupportPassword` 是機密值。
  - `JwtSettings`：設定 Web API 權杖；`SigningKey` 是機密值。

  正式環境的機密值（如 `SupportPassword`、`SigningKey`）請透過環境變數提供，不要寫進 json 檔；開發機可用 User Secrets。

  修改後記得在該專案執行 `dotnet build` 驗證編譯無誤。

---

## 🔄 三、 日常三層同步更新流程（上游 → 範本 → 下游專案）

當原始開源作者發布新版本或修復 Bug 時，請依序執行以下三個階段：

### 📦 階段 1：從上游合併更新至 NET10-Blazor-Starter

```powershell
cd D:\Projects-Git\NET10-Blazor-Starter

# 1. 拉取上游最新變更
git fetch upstream

# 2. 合併上游 main（.gitattributes 會保護 template.json）
git merge upstream/main

# 若兩個倉庫的 Git 歷史無關，首次合併改用：
# git merge upstream/main --allow-unrelated-histories

# 3. 驗證編譯與品質關卡（Quality Gate）
pwsh -NoProfile -File .\scripts\Invoke-QualityGate.ps1

# 4. 推送回自己的 GitHub 倉庫備份
git push origin main
```

* **驗證方式**：`Invoke-QualityGate.ps1` 執行通過（Exit Code 0），且自己的 GitHub 倉庫已更新至最新 Commit。

### 🔄 階段 2：更新本機 .NET 範本快取（供未來新專案使用）

```powershell
dotnet new install D:\Projects-Git\NET10-Blazor-Starter\ --force
```

* **驗證方式**：終端機提示範本已成功更新安裝，確保之後建立的新專案直接套用最新程式碼。

### 📡 階段 3：同步更新既有下游衍生專案（有下游專案時執行）

只有已建立下游衍生專案時才需要這一步。以下仍以 `ExampleSystem` 為例，使用 **SyncBackPro** 單向同步範本程式至下游專案：

1. **資料夾對應設定（Profile）**：
   * **來源（Source）**：`D:\Projects-Git\NET10-Blazor-Starter\src\MyProject\`
   * **目標（Destination）**：`D:\Projects-Git\ExampleSystem\src\MyProject\`

   客製功能跨越多個既有專案時，仍依原有分層放置，不另外建立一個跨層客製專案。客製程式放在所屬專案根目錄下的 `Customizations\<功能>\`，例如：

   * 前端頁面、檢視與 API 呼叫端：`MyProject.Web.Client\Customizations\<功能>\`
   * Controller、伺服器端服務與 DI：`MyProject.Web\Customizations\<功能>\`
   * Business 資料服務：`MyProject.Business\Customizations\<功能>\`
   * DTO、模型、資料庫實體與客製測試：分別放在 `MyProject.Dtos\Customizations\<功能>\`、`MyProject.Models\Customizations\<功能>\`、`MyProject.AccessDatas\Customizations\<功能>\`、`MyProject.Tests\Customizations\<功能>\`

   只在該功能確實需要的專案建立目錄。WASM 前端仍只能參考 Dtos、Models、Share；資料庫實體、資料存取與伺服器設定不得移入前端專案。若目前客製檔案還在一般 `Pages`、`Views` 或 `Services` 路徑，需先移入所屬客製目錄並完成參考調整，SyncBackPro 的排除規則才會保護它們。本專案的資料模型由 `BackendDBContext.OnModelCreatingPartial` 掛入；ProjectSetup Entity、Migration 與 `BackendDBContextModelSnapshot` 放在 AccessDatas 的客製目錄。Web DI 的共用呼叫點是 `ServiceCollectionExtensions.AddApplicationServices` 中的 partial method；WASM 的共用呼叫點是 `ClientProgram` 的 `AddProjectClientCustomizations()`。兩邊的註冊實作都在客製目錄。範本同步若覆蓋共用呼叫點，執行客製整合測試會失敗，需依測試恢復呼叫。

2. **必須設定的排除清單（Filters / Exclude）**：
   為避免覆蓋下游專案的方案檔、環境設定與客製功能，請在 SyncBackPro 排除以下項目：
   * 編譯與版控暫存：`\.git\`, `\.vs\`, `\bin\`, `\obj\`, `\TestResults\`
   * 方案定義檔：`*.slnx`（保留下游專案自己的方案名稱）
   * 環境設定：`appsettings*.json`
   * 各專案的客製程式與測試目錄：`\MyProject.Web.Client\Customizations\`、`\MyProject.Web\Customizations\`、`\MyProject.Business\Customizations\`、`\MyProject.Dtos\Customizations\`、`\MyProject.Models\Customizations\`、`\MyProject.AccessDatas\Customizations\`、`\MyProject.Tests\Customizations\`
   * 其他下游自行新增的業務資料夾（例如 `\Features\`、`\Modules\`）
   * **排除說明**：上述 `Customizations\` 目錄為各專案的客製化程式碼存放處，同步時必須排除以保護下游專案的客製功能不被範本覆蓋。此外，**目前開啟編輯中的特殊檔案**（例如本說明文件、正在修改的設定檔等）也應排除同步，避免編輯中狀態衝突或遺失未存檔變更。
   選單 : D:\Projects-Git\DashboardSystem\src\MyProject\MyProject.Web\Datas\Menu.json
   選單 : D:\Projects-Git\DashboardSystem\src\MyProject\MyProject.Web\Shell\SidebarMenuService.cs
   神奇字串 : D:\Projects-Git\DashboardSystem\src\MyProject\MyProject.Share\Helpers\MagicObjectHelper.cs
   相依性注入 : D:\Projects-Git\DashboardSystem\src\MyProject\MyProject.Web\Extensions\ServiceCollectionExtensions.cs
   稽核動作代碼 : D:\Projects-Git\DashboardSystem\src\MyProject\MyProject.Business\Helpers\AuditActions.cs


3. **執行同步與驗證**：
   * 在 SyncBackPro 點擊 **模擬執行（Simulate）** 確認預計覆蓋的檔案清單無誤後，點擊 **執行（Run）**。
   * 切換至 `D:\Projects-Git\ExampleSystem\` 執行測試與編譯：

     ```powershell
     cd D:\Projects-Git\ExampleSystem
     dotnet build .\src\MyProject\ExampleSystem.slnx
     git status
     ```

   * **驗證方式**：方案建置通過後，以 `git diff` 檢查同步內容，再提交變更。先用 `git add -A` 收入新增檔案，再執行 `git commit -m "Sync template updates from upstream"`。

---

## 📋 四、 專案命名與系統參數說明

| 參數 | 說明 | 預設值/位置 |
| --- | --- | --- |
| `SystemName` | 全站系統名稱（唯一來源：`theme.css` 的 `:root` 變數） | `MyProject` |
| `SystemDescription` | 系統說明（出現在首頁與登入頁） | `A blazor starter template` |
| `BaseUrl` | API 基礎網址（空白=同站台，有值=雙站台） | 視環境而定 |
| `ClientSettings:BaseUrl` | 決定同站台（API 主機一併提供前端）或雙站台（CORS、Google 登入與信中連結導回前端） | 視部署架構而定 |

---

## 🎯 五、 開發注意事項

* **前端是 PWA**（0.10.11 起）：Service Worker 僅在安裝時快取前端檔案，絕不快取 API 或資料。新增 `/api/` 以外的伺服器端點時，必須加進 `networkOnlyPaths`，否則同站台時導覽會被回成快取的 `index.html`。
* **每個登入後頁面都有「操作說明」**：新增 `@page` 必須登記 `MyProject.Web/Datas/HelpTopics.json` 並寫 `Datas/Help/<路由>.md`（UTF-8 含 BOM、固定七段），並在 `docs/guides/新手完整操作指南.md` 新增標題含 `` `/路由` `` 的章節。
* **單一版本來源**：`SystemSettings.SystemInformation.SystemVersion`（有建置內容〔程式、設定、會隨網站發佈的檔案，例如 `Datas/Help` 的操作說明〕才 Patch +1，例：`0.4.0 → 0.4.1`；只改 `docs/` 或根目錄文件不升版）。
* **全站色票的唯一來源是 `theme.css` 的 `:root`**：`--ov-*`（浮層）與 `--login-*`（登入頁）只是別名層。樣式要寫哪裡的判準是 **DOM 位置**而不是元件名稱。
* **Blazor 檢視編輯前 `Clone()`**：0.4.36 起 Blazor 路徑的資料服務改注入 `IDbContextFactory<BackendDBContext>`，每個方法用完即棄，`CleanTrackingHelper` 已移除。

---

## 📚 六、 相關文件與工具

| 資源 | 說明 |
| --- | --- |
| [`docs/README.md`](docs/README.md) | 完整文件索引與分類說明 |
| [`docs/architecture/開發慣例與限制速查.md`](docs/architecture/開發慣例與限制速查.md) | 開發慣例速查表 |
| [`scripts/Invoke-QualityGate.ps1`](scripts/Invoke-QualityGate.ps1) | 品質關卡檢查（建置、格式、測試、覆蓋率、編碼檢查） |
| [`scripts/Test-DocsEncoding.ps1`](scripts/Test-DocsEncoding.ps1) | docs 文件編碼檢查 |
| [`SyncBackPro`](https://www.2brightsparks.com/syncback/sbpro.html) | 專案同步工具 |
| [`dotnet new`](https://dotnet.microsoft.com/download) | .NET 專案範本安裝工具 |

---

## 📝 版本說明

* **首次發行**：2026/11/23
* **說明**：本檔為 NET10-Blazor-Starter 專案的延伸樣版說明文件，依照專案文件編碼規範（UTF-8 含 BOM）撰寫。

---

*本檔遵循專案文件編碼規範：所有 `.md` 檔案必須使用 UTF-8 **含 BOM** 編碼，違規將由 `scripts/Test-DocsEncoding.ps1` 檢出。*





