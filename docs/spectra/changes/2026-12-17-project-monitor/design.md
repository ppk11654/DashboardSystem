## Context

`ProjectMonitorService` 目前以程式內的 `DefaultProjects` 提供八筆監控目標；`/project-monitor` 只能查看與偵測，目標內容不能由管理者修改。專案使用 Blazor WebAssembly 前端、版本化 Web API、SQLite 持久化與宣告式頁面權限。新需求包含管理頁、API、資料表與既有監控流程，因此需要明確定義資料遷移、權限及操作說明的交付契約。

實作須遵循 `docs/guides/腳手架開發指引.md` 的 CRUD 模組步驟與 `scripts/New-CrudModule.ps1`，以及速查表中的分層、SQLite migration、頁面權限和頁面 Help 規則。

## Goals / Non-Goals

**Goals:**

- 管理員能在 `/project-setup` 新增、檢視、編輯及刪除監控目標，並在 `/project-monitor` 直接進入設定頁。
- 監控清單與即時偵測使用 SQLite 中已保存的設定；部署更新後既有八筆目標仍可監控。
- 設定涵蓋環境、專案名稱、顯示標籤、網站 URL、資料庫伺服器／端點、資料庫名稱及資料庫類型。
- CRUD API 採管理員授權，輸入驗證失敗以既有 `ApiResult<T>` 回傳；維持現有偵測行為與狀態呈現。
- 頁面依腳手架產生器建立，再依需求調整；同步權限、HelpTopics、固定七段操作說明、使用手冊、changelog、版本與測試。

**Non-Goals:**

- 不新增資料庫帳號、密碼或連線字串密碼欄位；SQL Server／Azure SQL 仍只以 TCP 可達性表示狀態，SQLite 仍以目前檔案連線檢查。
- 不在本次加入排程設定、登入憑證探測、跨環境同步、匯入／匯出或批次維護。
- 不改變環境篩選與搜尋、網站 `Accept-Language: zh-TW`、已驗證 SQL 端點或各類資料庫的偵測語意。

## Decisions

### Persist monitor targets in SQLite

監控目標由專用 Entity／DTO 與資料服務持久化，SQLite migration 將目前八筆預設目標寫入新資料表；完成遷移後讀取服務不得再回退到程式內固定清單。相較於 JSON/appsettings 設定，SQLite 能支援線上 CRUD、既有資料庫備份及一致的 API 驗證。

### Generate the setup module with the CRUD scaffold

依腳手架指引執行 `scripts/New-CrudModule.ps1` 產生 CRUD 基本結構，再把欄位及操作調整為專案監控目標。相較手工複製既有頁面，產生器會帶入本專案 DTO、API、授權、資料服務、驗證及測試的標準骨架。

### Keep database credentials out of monitor configuration

設定只保存可供端點檢查與畫面顯示的主機／埠、資料庫名稱與類型，不保存登入密碼。這保留既有監控安全邊界，也避免新管理頁成為秘密資料儲存介面。

### Link setup from the monitor page and menu hierarchy

在 `/project-monitor` 增加「專案監控設定」入口，並將 `/project-setup` 登記在「專案管理」選單，另由 `/project-monitor` 提供直接入口。頁面與 API 均只供管理員使用；不新增獨立角色權限鍵。

### Keep downstream customizations in per-project directories

專案監控與專案設定橫跨 WASM 前端、Web API、Business、DTO 與資料庫模型，不拆成單一獨立專案。客製程式按既有分層放入各專案根目錄下的 `Customizations/<功能>/`，例如 `MyProject.Web.Client/Customizations/ProjectMonitor/`、`MyProject.Web/Customizations/ProjectMonitor/`、`MyProject.Business/Customizations/ProjectSetup/`；需要時，DTO、模型與資料庫實體也各放在對應專案的客製目錄。Web 專案仍負責伺服器端 DI 註冊，前端仍只參考允許的共用專案。

SyncBackPro 將來源與目標中各 `MyProject.*\\Customizations\\` 目錄列為排除項目，避免範本同步覆蓋下游客製程式。現有功能檔案若仍在一般 `Pages`、`Views`、`Services` 等路徑，單加排除規則不會保護它們；啟用這套同步規則前，需先將客製檔案整理到對應客製目錄。資料模型由 `BackendDBContext.OnModelCreatingPartial` 掛入；ProjectSetup 的 Entity、Migration 與完整 `BackendDBContextModelSnapshot` 均放在 `MyProject.AccessDatas/Customizations/ProjectSetup/`。Web DI 由共用 `ServiceCollectionExtensions.AddApplicationServices` 呼叫 partial method，實作留在 `MyProject.Web/Customizations/ProjectSetup/`；WASM 由 `ClientProgram` 呼叫 `AddProjectClientCustomizations`，註冊實作留在前端客製目錄。同步後應執行客製整合測試，確認共用呼叫點仍在；這些呼叫點在一般路徑，若被同步覆蓋，需依客製測試結果恢復呼叫。這項目錄安排不改變程式的分層依賴方向。

## Implementation Contract

- **使用者行為：**管理員開啟「專案監控設定」可新增、檢視、修改與刪除目標；儲存成功後重新載入可見更新。專案監控總覽提供連結進入設定。非管理員不能載入管理頁或呼叫 CRUD API。
- **資料形狀：**每筆設定包含 `Env`、`Name`、`Client`、`Url`、`Server`、`Db`、`DbType`；表單與 API 不接受資料庫帳密。部署遷移時建立持久化資料並帶入原有八筆設定，之後 CRUD 讀寫該資料。
- **驗證與失敗：**必填監控識別／端點欄位及 URL 格式錯誤時不得寫入，API 依既有驗證慣例回傳 `ApiResult<T>` 錯誤；儲存失敗時 UI 不顯示成功。刪除確認後該目標不再出現在總覽或後續偵測結果。
- **偵測：**網站與資料庫即時偵測沿用現有 `ProjectMonitorService` 判定與逾時；設定異動會影響下一次偵測。共用伺服器摘要只統計目前有效設定。
- **客製程式位置：**跨層功能依層放在各 `MyProject.*\\Customizations\\<功能>\\` 目錄，不新增單一客製 `.csproj`；SyncBackPro 排除這些目錄。現有檔案位置的搬移與相關專案調整須在實作工作中完成，不能只新增排除規則。資料庫模型快照及主程式組合等共用檔案是同步整合點，需另行處理下游修改的保留方式。
- **驗收：**測試涵蓋 CRUD 授權、欄位驗證、資料持久化、八筆預設資料遷移、偵測服務讀取最新設定、刪除後清單／偵測移除與監控頁導覽；`spectra analyze`、`spectra validate` 及本機品質閘門通過。管理員完成實際頁面 CRUD 與重新整理驗收。
- **範圍內：**專案監控設定資料、管理 API／頁面、監控讀取整合、遷移、導航、權限及隨頁面要求的文件。
- **範圍外：**新增認證探測、密碼保存、排程管理、非管理員 CRUD、SQL query 偵測與外部監控整合。

## Risks / Trade-offs

- [Migration must preserve customized deployments] → 以穩定識別值或可重複執行的資料遷移策略避免覆蓋既存目標；遷移測試確認八筆基準資料各寫入一次。
- [Deleting a target removes its future monitoring coverage] → 設定頁明確要求確認刪除，監控總覽於下次載入／偵測反映結果。
- [Scaffold output may include unrelated CRUD fields or behaviors] → 以專案監控目標資料契約裁剪產生器輸出，並檢閱所有生成端點的管理員授權。

## Migration Plan

建立 SQLite migration 與既有八筆目標資料。部署後設定頁與監控頁共用同一資料來源；回滾程式版本前先備份資料庫，migration 回退不得默默刪除管理員新增的設定。若框架不支援安全降版，採向前修復版本，不手動刪除目標資料。


## Staging HongTu API probes

Project setup will describe each probe with an HTTP method, optional JSON body, and a signature flag. Existing website targets continue using GET with no body. HTTP-only targets may omit database details and are left out of database detection and server summaries. The monitor server generates the vendor signature for each signed request using AppKey and SecretKey loaded from environment configuration; neither key is saved in SQLite, returned by setup APIs, nor included in logs. The four observed read-only list APIs are seeded as Staging targets. Attendance request bodies use date placeholders resolved at probe time so signatures always match the fresh body.

Monitor result DTOs include HTTP status and a bounded response error excerpt. The dashboard labels API targets and displays those details alongside response time. The staging IIS machine's VPN route is a deployment prerequisite; the user confirmed it is the connected Smart VPN host.

In scope: HTTP method/body configuration, signed API detection, four Staging targets, result UI, tests, migration, and deployment documentation for environment variables.

Out of scope: storing API credentials in project records, sending mutations to HongTu, and attempting to establish or manage the Smart VPN connection from the application.
