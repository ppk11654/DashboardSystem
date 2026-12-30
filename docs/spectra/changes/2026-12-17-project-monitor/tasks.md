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





## 10. 簽章 VPN API 監控

- [x] 10.1 [after: 8.7] 將現有 ProjectMonitor 與 ProjectSetup 客製程式及測試，移至各自分層專案內的 `Customizations/<功能>/` 目錄，測試移至 `MyProject.Tests/Customizations/<功能>/`；維持專案參考與 WASM 邊界正確。建立穩定的 Web DI 與 AccessDatas 模型／migration 整合點，避免範本同步時悄悄遺失下游客製註冊與資料結構變更，並加入文件所列的各專案 SyncBackPro 排除規則。驗收：程式與測試位於指定客製目錄、前端邊界與建置檢查通過、SyncBackPro 設定排除各目錄，且模擬同步確認客製檔案會保留、共用整合點可供檢閱。
  - 所有者待驗：依本指引在 SyncBackPro 執行 Simulate，確認各 `Customizations` 路徑未列入覆蓋清單，並檢閱 `ServiceCollectionExtensions.AddCustomApplicationServices`、`ClientProgram.AddProjectClientCustomizations` 與 `BackendDBContext.OnModelCreatingPartial` 呼叫點。此工作階段無法操作使用者的 SyncBackPro 設定與模擬結果。
- [x] 10.2 [after: 10.1] 擴充專案設定的持久化資料、DTO、API 驗證與 `/project-setup` 表單，加入 HTTP 方法、選填 JSON request body、HongTu 簽章開關，以及 HTTP-only 目標可省略的資料庫欄位；新增並測試 SQLite migration。驗收：模型／CRUD 測試涵蓋 GET 預設值、有效 POST JSON、無效方法或 JSON，以及 HTTP-only 紀錄不列入資料庫摘要（spec: Maintain HTTP request settings）。
- [x] 10.3 [after: 10.2] 實作依 HTTP 方法執行偵測、由伺服器端環境設定產生即時 HongTu request signature、考勤 request 的當日日期替代值，以及 HTTP 狀態碼／安全錯誤摘要；新增四筆 Staging HongTu 唯讀 API 目標，涵蓋人員、設備、考勤明細與每日統計清單端點。驗收：服務測試確認 POST body、簽章標頭、日期替代、HTTP 狀態／錯誤輸出、缺少密鑰時的行為，以及 API-only 目標不執行資料庫偵測（spec: Signed HTTP API monitoring）。
- [x] 10.4 [after: 10.3] 更新 `/project-monitor` 卡片與摘要，標示 API 目標、顯示回應狀態碼與安全錯誤摘要，且資料庫數量只計入有設定資料庫的目標。驗收：呈現測試涵蓋 API 狀態與資料庫摘要數量（spec: Signed HTTP API monitoring；spec: Project monitor dashboard presentation）。
- [x] 10.5 [after: 10.4] 更新專案設定與監控操作說明、使用手冊、changelog，並將 `appsettings.json` Patch 加 1；記錄 Staging IIS 的 HongTu AppKey 與 SecretKey 環境變數名稱，不記錄其值。驗收：文件編碼檢查通過（399 個檔案），版本由 `0.10.81` 升至 `0.10.82`；QualityGate 的還原、建置與格式檢查通過，測試步驟有 3 項與本任務無關的失敗（3958/3961），依使用者指示暫不處理、不阻擋本任務完成（spec: Maintain HTTP request settings；spec: Signed HTTP API monitoring）。
- [ ] 10.6 [after: 10.5] 驗證部署於 Staging IIS 的主機可透過 Smart VPN 連至 `192.168.1.2`，且每個新增 API 探測都有可觀察的 HTTP 狀態；檢視儀表板上的狀態與錯誤細節。驗收：Staging 監控顯示四個 API 目標的即時結果，簽章密鑰未出現在 UI、API 回應或日誌（spec: Signed HTTP API monitoring）。目前檢查記錄：Staging 首頁顯示 `0.10.81 (2026/12/28)`；`/project-monitor` 和 `/project-setup` 均回「找不到這個頁面」，因此尚無法查看四個 API 的實際探測狀態；使用者已確認 Smart VPN 連線，待部署更新後重驗。
