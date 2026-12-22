## MODIFIED Requirements

### Requirement: Monitored project list
The system SHALL display each persisted monitored project setting in a card grouped under its environment. Each card SHALL show project name, environment, website URL, database server, database name, database type, website detection status and response time, and database detection status and response time. The project monitor list, shared database server summary, and detection runs SHALL use the current saved, enabled, non-deleted settings rather than a compiled default list.

#### Scenario: View project list
- **WHEN** an administrator opens the project monitor page
- **THEN** the system lists each saved monitored project under its environment with its name, website URL, database server, database name, and database type
- **AND** the card shows the website and database detection statuses with their response times

#### Scenario: Reflect maintained settings
- **GIVEN** an administrator has created, updated, or deleted a project monitoring setting
- **WHEN** the administrator opens or refreshes the project monitor
- **THEN** the list, shared database server summary, and detection results reflect the currently saved settings

## ADDED Requirements

### Requirement: Project monitor dashboard presentation
The system SHALL present a summary of monitored project, website detection, database detection, and schedule configuration counts before the project cards. Each project card SHALL group its website, database, and schedule information under the project's name and environment. Website and database results SHALL use the live detection status and response time defined by the existing detection requirements. A schedule without configured monitoring data SHALL be shown as unconfigured and SHALL NOT be represented as a detected failure.

#### Scenario: View dashboard summary and project cards
- **WHEN** an administrator opens the project monitor page after detection completes
- **THEN** the page shows aggregate project, website, database, and schedule counts and groups each project's website, database, and schedule information in its environment section
- **AND** website and database rows show their live status and response time
- **AND** an unconfigured schedule is identified as unconfigured

#### Scenario: View shared database servers
- **WHEN** multiple monitored projects use the same database server
- **THEN** the page shows a shared-server summary with each server and the number of projects using it
- **AND** the summary does not expose database credentials

### Requirement: Project monitor filtering and search
The system SHALL let an administrator filter projects by environment and search project name, environment, website address, database server, database name, and database type. The environment filter and search term SHALL apply together.

#### Scenario: Filter and search projects
- **GIVEN** monitored projects from multiple environments and with different website and database details
- **WHEN** an administrator selects an environment and enters a matching search term
- **THEN** the page shows only projects matching both the selected environment and search term

#### Scenario: No projects match
- **WHEN** no monitored project matches the selected environment and search term
- **THEN** the page shows an empty-result message instead of project cards

### Requirement: Live results remain distinct from prototype data
The system SHALL display results returned by the existing live detection API and SHALL NOT display prototype sample statuses, response times, or simulated refresh results as live monitoring data.

#### Scenario: Refresh uses live detection
- **WHEN** an administrator manually refreshes monitoring results
- **THEN** the page requests fresh website and database detection results from the existing API
- **AND** the displayed statuses, response times, and detection timestamp come from that response

### Requirement: Monitored endpoint configuration
The system SHALL probe the explicitly configured TCP port for SQL Server endpoints and SHALL monitor website URLs that return a successful HTTP response without relying on an HTTPS-to-HTTP redirect.

#### Scenario: Probe SQL Server on its configured port
- **GIVEN** the Production SQL Server endpoint is configured as `210.61.2.211,55997`
- **WHEN** the administrator loads or refreshes the project monitor
- **THEN** the SQL Server TCP check probes port `55997` on host `210.61.2.211`

#### Scenario: Monitor the staging HCCMS login URL
- **WHEN** the administrator loads or refreshes the project monitor
- **THEN** the Staging HCCMS website check requests `https://slstage.ap.ngrok.io/HCCMSWeb/Auths/login2`
- **AND** the request receives HTTP `200`

### Requirement: Localized website request context
The system SHALL send `Accept-Language: zh-TW` with website detection requests so monitored pages that depend on language negotiation return the same successful response as a browser using the system locale.

#### Scenario: Detect the LK enterprise login page
- **WHEN** the system sends an HTTP request to the LK enterprise login page
- **THEN** the request includes `Accept-Language: zh-TW`
- **AND** the website status reflects the HTTP response received with that request context


### Requirement: Signed HTTP API monitoring
The system SHALL allow each monitored target to configure an HTTP method and optional JSON request body. Signed HongTu API probes SHALL generate a fresh request signature from the configured request body and the server-side signing key for each request. The signing key SHALL be read from server environment configuration and SHALL NOT be stored in project setup records or returned by APIs. HTTP detection SHALL expose the received status code and a bounded response error summary.

#### Scenario: Detect a signed API using a current signature
- **GIVEN** a monitored API target is configured with a POST URL, JSON request body, and HongTu signing enabled
- **WHEN** the administrator runs monitoring
- **THEN** the system sends the configured JSON request with a newly generated timestamp, nonce, and signature
- **AND** the result shows the HTTP status code, response time, and a bounded error summary when the response is not successful
- **AND** the configured signing key is not persisted or returned

#### Scenario: Missing signing configuration
- **GIVEN** a signed API target is configured but server signing configuration is missing
- **WHEN** the administrator runs monitoring
- **THEN** the API result is abnormal with a configuration error and no request is sent

#### Scenario: Probe read-only HongTu API targets through the VPN
- **GIVEN** the Staging IIS host is connected to Smart VPN Client
- **WHEN** monitoring runs for the configured HongTu API list endpoints
- **THEN** each probe uses its configured POST body and receives a fresh signature
- **AND** date placeholders in read-only attendance query bodies resolve to the current local date or its start/end timestamps
