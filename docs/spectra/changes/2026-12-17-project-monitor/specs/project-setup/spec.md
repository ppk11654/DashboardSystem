## Purpose

This capability lets administrators maintain the website links and database endpoint details used by project monitoring. Saved setup records are the source for the project monitor dashboard and its subsequent detection runs.

## ADDED Requirements

### Requirement: Administrator-only project setup
The system SHALL allow only administrators to access `/project-setup` and its project setup APIs.

#### Scenario: Administrator opens project setup
- **WHEN** an administrator navigates to `/project-setup`
- **THEN** the system renders the project monitoring setup page and loads saved records

#### Scenario: Non-administrator is denied
- **WHEN** a non-administrator navigates to `/project-setup` or calls a project setup API
- **THEN** the system denies the request with HTTP 403

### Requirement: Maintain monitored project settings
The system SHALL let an administrator create, view, update, and delete persisted project monitoring settings containing environment, project name, client label, website URL, database server endpoint, database name, and database type.

#### Scenario: Create a monitored project setting
- **WHEN** an administrator submits a valid new project setting
- **THEN** the system saves it persistently and includes it in the project setup list

#### Scenario: Update a monitored project setting
- **WHEN** an administrator saves valid changes to an existing project setting
- **THEN** the system persists the changes and the next monitor load and detection use the updated values

#### Scenario: Delete a monitored project setting
- **WHEN** an administrator confirms deletion of a project setting
- **THEN** the system soft-deletes it, excludes it from the next monitor load and detection, and allows an administrator to restore it from the deleted-record list

### Requirement: Seed existing monitor targets
The system SHALL preserve the eight existing default project monitor targets when upgrading the SQLite database to persisted project settings.

#### Scenario: Upgrade with existing monitor defaults
- **WHEN** the database applies the project setup migration
- **THEN** each of the eight existing monitor targets is available in the persisted project settings exactly once

### Requirement: Validate project monitoring endpoints
The system SHALL reject invalid required project setting values and malformed website URLs without changing the saved record.

#### Scenario: Reject invalid website URL
- **WHEN** an administrator submits a project setting with a malformed website URL
- **THEN** the system returns a validation error and does not save the record

#### Scenario: Reject missing required values
- **WHEN** an administrator submits a project setting without a required environment, name, website URL, database server, database name, or database type
- **THEN** the system returns a validation error and does not save the record

### Requirement: Do not store database credentials
The system SHALL NOT accept or persist database usernames, passwords, or credential-bearing connection strings as project monitoring settings. SQL Server and Azure SQL detection SHALL continue to test TCP endpoint reachability, and SQLite detection SHALL continue to test file connection availability.

#### Scenario: Save database endpoint details without credentials
- **WHEN** an administrator creates or updates a project setting
- **THEN** the saved data and setup response contain only the database endpoint, database name, and database type, without username or password fields

### Requirement: Navigate to project setup from project monitor
The system SHALL provide a “專案監控設定” link on `/project-monitor` and a sidebar menu item in the same “專案管理” section as the project monitor item, both navigating to `/project-setup`.

#### Scenario: Open setup from the monitor page
- **WHEN** an administrator selects “專案監控設定” from `/project-monitor` or the “專案管理” menu section
- **THEN** the application navigates to `/project-setup`

### Requirement: Use saved project settings for monitoring
The system SHALL read current saved, enabled, non-deleted project settings for the monitor list, shared database server summary, and each detection run.

#### Scenario: Detect using updated project settings
- **GIVEN** an administrator has changed a project's website URL or database endpoint
- **WHEN** an administrator loads or refreshes `/project-monitor`
- **THEN** the website and database detection use the currently saved setting values

#### Scenario: Exclude disabled settings from monitoring
- **GIVEN** an administrator has disabled a saved project setting
- **WHEN** an administrator loads or refreshes `/project-monitor`
- **THEN** the disabled setting is excluded from the project list, shared server summary, and detection results

### Requirement: Maintain HTTP request settings
The system SHALL persist the HTTP method, optional JSON request body, and whether a HongTu signature is required for each monitored target. Database fields SHALL be optional for HTTP-only targets, which SHALL be excluded from database detection and shared database summaries.

#### Scenario: Create an HTTP-only API target
- **WHEN** an administrator saves a valid HTTP API target with no database endpoint
- **THEN** the system persists its HTTP method, request body, and signature setting
- **AND** the target appears in HTTP detection results but not database detection summaries

#### Scenario: Reject unsupported request settings
- **WHEN** an administrator submits an unsupported HTTP method or malformed JSON request body
- **THEN** the system returns a validation error without changing the saved record

#### Scenario: Keep API signing secrets outside project settings
- **WHEN** an administrator creates, views, updates, or deletes an API target
- **THEN** project setup records and API responses contain no signing secret fields
