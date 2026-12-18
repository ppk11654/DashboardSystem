## Why

專案監控頁目前使用程式內固定清單，網站連結與資料庫端點／名稱變更都要改程式並重新發佈，管理者無法自行維護。新增受管理的專案設定頁，讓監控目標可在系統內維護，並從監控總覽直接前往。

## What Changes

- 新增專案監控設定管理能力，依 `docs/guides/腳手架開發指引.md` 使用 CRUD 腳手架建置 `ProjectSetupPage.razor`（`/project-setup`）及相應 API、服務、資料模型與持久化。
- 支援管理員新增、檢視、編輯及刪除監控專案設定；設定包含環境、名稱、網站連結、資料庫伺服器、資料庫名稱及資料庫類型。
- 專案監控即時偵測改讀取已保存的專案設定；既有八個預設監控目標在資料遷移後保留。
- 在 `/project-monitor` 提供「專案監控設定」導覽入口，並登記新頁面的選單、權限、操作說明及使用手冊內容。
- 不儲存或顯示資料庫帳密；SQL Server／Azure SQL 維持以 TCP 埠可達性判斷，SQLite 維持目前檔案連線檢查。

## Capabilities

### New Capabilities

- `project-setup`: 管理員維護專案監控目標及其網站、資料庫連線端點資訊

### Modified Capabilities

- `project-monitor`: 監控清單與偵測結果改由持久化的專案監控設定提供

## Impact

- `MyProject.Web.Client` 專案監控頁、專案設定頁、選單及操作說明。
- `MyProject.Web` 專案監控 API／服務、設定 CRUD API，以及 SQLite 資料模型與 migration。
- `MyProject.Dtos` 設定資料傳輸型別與相關測試。
- `docs/guides/腳手架開發指引.md` 所指引的 `scripts/New-CrudModule.ps1` 流程，以及權限、HelpTopics、使用手冊、版本與 changelog。
