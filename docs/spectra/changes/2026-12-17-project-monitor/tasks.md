## 1. 後端 API 與偵測服務

- [x] 1.1 新增監控專案組態資料模型與預設清單（環境、名稱、網站 URL、資料庫伺服器、資料庫名稱、資料庫類型）；verification: 內容檢閱確認資料模型欄位與預設清單內容正確
- [x] 1.2 新增 /api/v1/project-monitor 端點，回傳監控專案組態；以 [AdminOnly] 守門，非管理員回 403；verification: 內容檢閱確認端點路由與 [AdminOnly]；以管理員與非管理員身分呼叫，分別回 200 與 403 （spec: Admin-only access；spec: Monitored project list）
- [x] 1.3 實作網站 HTTP 即時偵測（GET 目標 URL、回傳狀態碼與回應時間，逾時視為異常）；verification: 內容檢閱確認偵測邏輯；以一個可達與一個不可達 URL 驗證分別回 normal/abnormal 與回應時間 （spec: Website HTTP detection）
- [x] 1.4 實作資料庫連線即時偵測（嘗試開啟連線、回傳狀態與回應時間）；verification: 內容檢閱確認連線檢查邏輯；以正常與錯誤連線字串驗證分別回 normal/abnormal 與回應時間 （spec: Database connection detection）
- [x] 1.5 偵測結果以伺服器本地時間標示偵測時間，不帶時差；verification: 內容檢閱確認時間使用 TimeProvider 取得本地時間且不轉換時區 （spec: Detection timestamp）

## 2. 前端頁面與路由

- [x] 2.1 新增 @page "/project-monitor" WASM 頁面與檢視元件，顯示監控專案清單（環境、名稱、網站、資料庫伺服器/名稱、類型）與每項的網站／資料庫偵測狀態和回應時間；verification: 內容檢閱確認路由與頁面渲染欄位 （spec: Monitored project list）
- [x] 2.2 頁面開啟與手動重新整理時觸發即時偵測，並顯示偵測時間；verification: 內容檢閱確認 OnInitializedAsync/重新整理呼叫偵測 API 並顯示時間 （spec: Website HTTP detection；spec: Database connection detection；spec: Detection timestamp）

## 3. 權限、選單與操作說明

- [x] 3.1 在 Datas/Menu.json 的「監控與診斷」下新增「專案監控儀表板」選單項（url /project-monitor）；verification: 內容檢閱確認選單項存在且 url 正確
- [x] 3.2 登記 Datas/HelpTopics.json 新增 /project-monitor 路由；verification: 內容檢閱確認 HelpTopics.json 含 /project-monitor
- [x] 3.3 新增 Datas/Help/project-monitor.md（UTF-8 含 BOM、固定七段）；verification: 執行 scripts/Test-DocsEncoding.ps1 確認無亂碼，並內容檢閱確認七段
- [x] 3.4 在 docs/guides/新手完整操作指南.md 新增標題含 /project-monitor 的章節；verification: 內容檢閱確認章節存在

## 4. 版本與品質閘門

- [x] 4.1 將 appsettings.json SystemInformation.SystemVersion 由 0.10.49 (2026/12/05) 改為 0.10.50 (2026/12/11)；verification: 內容檢閱確認版本號為 0.10.50 (2026/12/11)
- [x] 4.2 執行 pwsh ./scripts/Invoke-QualityGate.ps1 建置、格式、測試與覆蓋率門檻；verification: 品質閘門通過，建置與測試皆成功

## 5. 所有者驗收

- [x] 5.1 [after: 4.2] 以管理員身分開啟 /project-monitor，確認監控專案清單與網站／資料庫偵測狀態正確顯示；verification: 頁面顯示預設專案清單，網站與資料庫狀態顯示 normal/abnormal 並帶回應時間
- [x] 5.2 [after: 4.2] 以非管理員身分存取 /project-monitor，確認回 403；verification: 非管理員存取回 403 Forbidden （spec: Admin-only access）

## 6. 雛型導向總覽呈現

- [x] 6.1 [after: 4.2] 依「專案監控儀表板」雛型將頁面改為總覽摘要、共用資料庫伺服器摘要、環境分組專案卡、環境篩選及可組合搜尋；卡片以正式 API 的網站／資料庫即時結果呈現，未設定排程顯示未設定，且空結果顯示提示；verification: `ProjectMonitorPresentationTests` 覆蓋摘要值、共用伺服器計數、環境與搜尋交集及無結果情境；內容檢閱確認不呈現雛型模擬值、不暴露資料庫帳密（spec: Project monitor dashboard presentation；spec: Project monitor filtering and search；spec: Live results remain distinct from prototype data）
- [x] 6.2 [after: 6.1] 更新 `/project-monitor` 操作說明第三段及新手完整操作指南，說明總覽摘要、環境篩選、搜尋與未設定排程列；verification: 內容檢閱確認兩份文件描述與頁面操作一致，並執行 `pwsh ./scripts/Test-DocsEncoding.ps1`
- [x] 6.3 [after: 6.1] 將 `appsettings.json` 的 SystemInformation.SystemVersion 依當時版本增加 Patch 1；verification: 內容檢閱確認版本僅 Patch 加 1，日期格式為 `Major.Minor.Patch (YYYY/MM/DD)`
- [x] 6.4 [after: 6.3] 修正監控端點：Production SQL Server 明列可達的 TCP 連接埠 `210.61.2.211,55997`，Staging HCCMS 使用成功的 HTTPS 登入網址；並將版本 Patch 加 1；verification: 內容檢閱確認三個 Production 專案都使用該 TCP 端點、Staging HCCMS 使用指定 URL 且版本為 0.10.52；以相同 .NET `HttpClient` 確認 HCCMS 回 HTTP 200，並確認 TCP 55997 可達（spec: Monitored endpoint configuration）

- [x] 6.5 [after: 6.4] 監控網站請求帶上 `Accept-Language: zh-TW`，使依語系協商的 LK 登入頁回正常狀態，並將版本 Patch 加 1；verification: `ProjectMonitorServiceTests` 確認外送 HTTP 請求有此標頭；以相同 .NET `HttpClient` 無 Cookie 重測 LK 登入頁回 HTTP 200，版本為 0.10.53（spec: Localized website request context）

- [x] 6.6 [after: 6.5] 為 Production SQL Server 連接埠與 Staging HCCMS 直連登入網址加入回歸測試，固定目前驗證過的監控端點；verification: `ProjectMonitorServiceTests` 對預設清單與 `ParseDbEndpoint` 驗證 `210.61.2.211,55997`，並驗證 HCCMS 的 HTTPS 登入 URL（spec: Monitored endpoint configuration）

## 7. 所有者驗收

- [x] 7.1 [after: 6.6] 以管理員身分檢視 `/project-monitor`；verification: 總覽數字符合專案清單與偵測結果，環境篩選可與搜尋同時生效，卡片狀態來自即時偵測且不顯示帳密
## 8. 專案監控設定維護

- [x] 8.1 [after: 7.1] 依 `Generate the setup module with the CRUD scaffold` 使用 `scripts/New-CrudModule.ps1` 建立管理員專屬 CRUD 模組骨架，並將持久化 Entity、API DTO 與畫面模型定義為環境、名稱、顯示標籤、網站 URL、資料庫端點、資料庫名稱及類型；verification: 產生器輸出包含頁面、API、服務及其測試骨架，`ProjectSetupModels_ShouldExposeMonitorFieldsWithoutCredentials` 確認模型欄位完整且沒有帳密欄位（spec: Maintain monitored project settings；spec: Do not store database credentials）
- [x] 8.2 [after: 8.1] 依 `Persist monitor targets in SQLite` 建立持久化資料模型與 SQLite migration，將目前八筆預設監控目標各匯入一次且不覆寫日後已維護設定；verification: migration 測試確認八筆資料且重複執行不重複新增（spec: Seed existing monitor targets）
- [x] 8.3 [after: 8.2] 實作專案設定 CRUD API 與服務，管理員可維護設定、非管理員回 403、必填欄位及網站 URL 驗證錯誤以 `ApiResult<T>` 回傳，並遵循 `Keep database credentials out of monitor configuration` 不接收或保存帳密；verification: CRUD／授權／欄位驗證測試覆蓋成功及失敗情境（spec: Administrator-only project setup；spec: Maintain monitored project settings；spec: Validate project monitoring endpoints；spec: Do not store database credentials）
- [x] 8.4 [after: 8.3] 實作 `/project-setup` 的 `ProjectSetupPage.razor` 清單與新增、檢視、編輯、確認刪除操作；verification: 元件測試確認操作呼叫正確 API、成功後刷新資料、驗證錯誤不顯示成功訊息（spec: Maintain monitored project settings）
- [x] 8.5 [after: 8.3] 依 `Use saved project settings for monitoring` 將監控清單、共用資料庫摘要與偵測服務改為讀取已啟用且未刪除的持久化設定，設定新增、更新、停用或刪除後下一次偵測反映最新目標；verification: `ProjectSetupApiTests.SavedSettings_ShouldDriveMonitorListUntilDeleted` 覆蓋新增／更新、停用及刪除後 `GetProjectsAsync` 反映目前可監控目標（spec: Monitored project list；spec: Use saved project settings for monitoring）
- [x] 8.6 [after: 8.4] 依 `Link setup from the monitor page and menu hierarchy` 將「專案監控設定」入口放在 `/project-monitor` 並將 `/project-setup` 登記在「專案管理」選單，完成管理員頁面權限、HelpTopics、固定七段操作說明、新手指南與 WASM API 相依注入註冊；verification: 選單／權限／HelpTopics／使用手冊檢查、`ProjectMonitorPresentationTests` 頁面入口及 `ProjectSetupContractTests.ClientProgram_ShouldRegisterProjectSetupApi` 通過（spec: Navigate to project setup from project monitor；spec: Administrator-only project setup）
- [x] 8.7 [after: 8.5, 8.6] 更新專案監控變更的 changelog 並依建置內容異動將 `appsettings.json` patch 加 1；verification: 版本為 `0.10.56` 且各次 patch 變更均記於 changelog、文件為 UTF-8 BOM 且 `pwsh ./scripts/Invoke-QualityGate.ps1` 通過

## 9. 所有者驗收

- [x] 9.1 [after: 8.7] 管理員在 `/project-setup` 新增、修改、刪除監控目標並回到 `/project-monitor`；verification: 總覽與下一次偵測反映已保存的網站／資料庫端點，重新載入後設定仍存在，且頁面及清單沒有資料庫帳密





## 10. Signed VPN API monitoring

- [ ] 10.1 [after: 8.7] Extend project setup persistence, DTOs, API validation, and the `/project-setup` form with HTTP method, optional JSON request body, HongTu signature toggle, and optional database fields for HTTP-only targets; add and test the SQLite migration. Verification: model/CRUD tests cover GET defaults, valid POST JSON, invalid method/JSON, and HTTP-only records excluded from DB summaries (spec: Maintain HTTP request settings).
- [ ] 10.2 [after: 10.1] Implement HTTP method-aware detection, fresh HongTu request signatures from server-only environment configuration, current-date placeholders for attendance requests, and status-code/error-summary results; seed four Staging read-only HongTu API targets from the observed person, device, attendance-detail, and daily-statistic list endpoints. Verification: service tests assert POST body and signature headers, current date resolution, HTTP status/error output, missing-secret behavior, and no database probe for API-only targets (spec: Signed HTTP API monitoring).
- [ ] 10.3 [after: 10.2] Update the `/project-monitor` card and summary to label API targets, show response status codes and safe error summaries, and keep database counts based only on configured databases. Verification: presentation tests cover API status and database summary counts (spec: Signed HTTP API monitoring; spec: Project monitor dashboard presentation).
- [ ] 10.4 [after: 10.3] Update project setup and monitor help, user guide, changelog, and `appsettings.json` Patch; document Staging IIS environment variable names for HongTu AppKey and SecretKey without including their values. Verification: docs encoding check and `pwsh ./scripts/Invoke-QualityGate.ps1` pass; version Patch increments by one (spec: Maintain HTTP request settings; spec: Signed HTTP API monitoring).
- [ ] 10.5 [after: 10.4] Verify the deployed Staging IIS host can reach `192.168.1.2` over Smart VPN and that each seeded API probe returns an observable HTTP status; inspect the dashboard for status and error details. Verification: the Staging monitor shows live results for all four API targets and the signed keys do not appear in UI/API responses or logs (spec: Signed HTTP API monitoring).
