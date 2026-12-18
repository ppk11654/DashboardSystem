# project-monitor Specification

## Purpose

TBD - created by archiving change 'project-monitor'. Update Purpose after archive.

## Requirements

### Requirement: Admin-only access
The system SHALL restrict the /project-monitor page to administrators only.

#### Scenario: Administrator opens the page
- **WHEN** an administrator navigates to /project-monitor
- **THEN** the system renders the project monitor page

#### Scenario: Non-administrator is denied
- **WHEN** a non-administrator navigates to /project-monitor
- **THEN** the system returns a 403 Forbidden response


<!-- @trace
source: project-monitor
updated: 2026-12-17
code:
  - docs/guides/新手完整操作指南.md
  - src/MyProject/MyProject.Dtos/Admins/ProjectMonitorDtos.cs
  - src/MyProject/MyProject.Web.Client/Pages/ProjectMonitorPage.razor
  - src/MyProject/MyProject.Web.Client/Views/Admins/ProjectMonitorView.razor
  - src/MyProject/MyProject.Web/Datas/Help/project-monitor.md
  - src/MyProject/MyProject.Web/Datas/HelpTopics.json
  - src/MyProject/MyProject.Web/Datas/Menu.json
  - src/MyProject/MyProject.Web/ProjectMonitor/ProjectMonitorService.cs
  - src/MyProject/MyProject.Web/appsettings.json
-->

---
### Requirement: Monitored project list
The system SHALL display a list of monitored projects with environment, name, website URL, database server, database name, and database type.

#### Scenario: View project list
- **WHEN** an administrator opens the project monitor page
- **THEN** the system lists each monitored project with its environment, name, website URL, database server, database name, and database type


<!-- @trace
source: project-monitor
updated: 2026-12-17
code:
  - docs/guides/新手完整操作指南.md
  - src/MyProject/MyProject.Dtos/Admins/ProjectMonitorDtos.cs
  - src/MyProject/MyProject.Web.Client/Pages/ProjectMonitorPage.razor
  - src/MyProject/MyProject.Web.Client/Views/Admins/ProjectMonitorView.razor
  - src/MyProject/MyProject.Web/Datas/Help/project-monitor.md
  - src/MyProject/MyProject.Web/Datas/HelpTopics.json
  - src/MyProject/MyProject.Web/Datas/Menu.json
  - src/MyProject/MyProject.Web/ProjectMonitor/ProjectMonitorService.cs
  - src/MyProject/MyProject.Web/appsettings.json
-->

---
### Requirement: Website HTTP detection
The system SHALL detect the HTTP status and response time of each monitored project's website on page load and on manual refresh.

#### Scenario: Detect website status
- **WHEN** an administrator loads or refreshes the project monitor page
- **THEN** the system checks each website URL and displays normal or abnormal status with response time


<!-- @trace
source: project-monitor
updated: 2026-12-17
code:
  - docs/guides/新手完整操作指南.md
  - src/MyProject/MyProject.Dtos/Admins/ProjectMonitorDtos.cs
  - src/MyProject/MyProject.Web.Client/Pages/ProjectMonitorPage.razor
  - src/MyProject/MyProject.Web.Client/Views/Admins/ProjectMonitorView.razor
  - src/MyProject/MyProject.Web/Datas/Help/project-monitor.md
  - src/MyProject/MyProject.Web/Datas/HelpTopics.json
  - src/MyProject/MyProject.Web/Datas/Menu.json
  - src/MyProject/MyProject.Web/ProjectMonitor/ProjectMonitorService.cs
  - src/MyProject/MyProject.Web/appsettings.json
-->

---
### Requirement: Database connection detection
The system SHALL detect the connection status and response time of each monitored project's database on page load and on manual refresh.

#### Scenario: Detect database connection
- **WHEN** an administrator loads or refreshes the project monitor page
- **THEN** the system checks each database connection and displays normal or abnormal status with response time


<!-- @trace
source: project-monitor
updated: 2026-12-17
code:
  - docs/guides/新手完整操作指南.md
  - src/MyProject/MyProject.Dtos/Admins/ProjectMonitorDtos.cs
  - src/MyProject/MyProject.Web.Client/Pages/ProjectMonitorPage.razor
  - src/MyProject/MyProject.Web.Client/Views/Admins/ProjectMonitorView.razor
  - src/MyProject/MyProject.Web/Datas/Help/project-monitor.md
  - src/MyProject/MyProject.Web/Datas/HelpTopics.json
  - src/MyProject/MyProject.Web/Datas/Menu.json
  - src/MyProject/MyProject.Web/ProjectMonitor/ProjectMonitorService.cs
  - src/MyProject/MyProject.Web/appsettings.json
-->

---
### Requirement: Detection timestamp
The system SHALL display the detection time in server local time without time zone offset.

#### Scenario: Show detection timestamp
- **WHEN** detection completes
- **THEN** the system shows the detection time in server local time

<!-- @trace
source: project-monitor
updated: 2026-12-17
code:
  - docs/guides/新手完整操作指南.md
  - src/MyProject/MyProject.Dtos/Admins/ProjectMonitorDtos.cs
  - src/MyProject/MyProject.Web.Client/Pages/ProjectMonitorPage.razor
  - src/MyProject/MyProject.Web.Client/Views/Admins/ProjectMonitorView.razor
  - src/MyProject/MyProject.Web/Datas/Help/project-monitor.md
  - src/MyProject/MyProject.Web/Datas/HelpTopics.json
  - src/MyProject/MyProject.Web/Datas/Menu.json
  - src/MyProject/MyProject.Web/ProjectMonitor/ProjectMonitorService.cs
  - src/MyProject/MyProject.Web/appsettings.json
-->