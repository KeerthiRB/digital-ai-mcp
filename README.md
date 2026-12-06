# Digital.ai Agility Scrum MCP Server (STDIO + Streamable HTTP)

A dual-host **.NET 10** Model Context Protocol (MCP) server for **Digital.ai Agility** *(formerly VersionOne)* Scrum workflows, built on a shared core library with two thin transport hosts:

- **`DigitalAi.Agility.Mcp.Core`** — Shared API client (`query.v1`, `rest-1.v1` / `rest-1.oauth.v1`, `api/asset`, `meta.v1`), Scrum domain service, and prompt templates.
- **`DigitalAi.Agility.Mcp.Stdio`** — Local STDIO MCP server powered by [`Keerukee.MCPServer.Stdio`](https://www.nuget.org/packages/Keerukee.MCPServer.Stdio) (`v1.0.6`) for **VS Code / Visual Studio GitHub Copilot**, **Claude Desktop**, and **Windows 11 ODR (`odr.exe`)**.
- **`DigitalAi.Agility.Mcp.Http`** — Streamable HTTP MCP server powered by [`McpHttpServer`](https://www.nuget.org/packages/McpHttpServer) (`v1.2.0`) for **Microsoft 365 / Office Copilot**, **Windows Copilot (via Copilot Studio)**, **VS Code HTTP MCP**, **Devin**, and **MCP Inspector**.

---

## Architecture

```text
Digital-ai-Scrum-MCP/
├── DigitalAiAgilityMcp.sln
├── src/
│   ├── DigitalAi.Agility.Mcp.Core/    # Shared Agility HTTP client, Scrum tools logic, Prompts
│   ├── DigitalAi.Agility.Mcp.Stdio/   # Keerukee.MCPServer.Stdio thin host (stdin/stdout JSON-RPC)
│   └── DigitalAi.Agility.Mcp.Http/    # McpHttpServer thin host (ASP.NET Core Streamable HTTP /mcp)
├── tests/
│   └── DigitalAi.Agility.Mcp.Tests/   # Unit + STDIO discovery + HTTP end-to-end integration tests
└── config-examples/                   # Ready-to-use configs for VS Code, Claude, Copilot Studio, ODR
```

### Key Digital.ai Agility Safeguards Built In
- **Forced JSON Headers:** Sends `Accept: application/json` and `Content-Type: application/json` (plus `accept=application/json` on `meta.v1` and `rest-1.v1`) so Agility never falls back to XML.
- **Enforced Pagination & Explicit `select`:** Clamps `page.size` (`DefaultPageSize=25`, `MaxPageSize=100`) and requires explicit field projection on `query.v1` to protect LLM context windows.
- **IIS Windows Integrated Auth Support:** Toggle `AGILITY_USE_OAUTH_REST=true` to route REST calls (`Hist`, `New`, `Data?op=...`) through `rest-1.oauth.v1` instead of `rest-1.v1`.
- **Bounded Retries:** Retries transient HTTP `429/502/503/504` responses on idempotent read operations without double-submitting writes.
- **Read-Only Guard & Per-Tool Authorization:** Set `AGILITY_READ_ONLY=true` to block writes globally, or send `X-Access-Mode: Read` on the HTTP server to dynamically hide write tools from `tools/list` and block `tools/call` via `[McpAuthorize]`.

---

## Prerequisites & Configuration

1. **.NET 10 SDK** installed (`dotnet --version`).
2. Generate a Digital.ai Agility **Access Token** in Agility under **Member Menu (Avatar) → Applications → Add (Personal)** (tokens typically start with `1.`).
   > **Security note:** Agility access tokens do not expire and inherit full member permissions. For shared HTTP servers, use a dedicated least-privilege service account or enable opt-in per-request token passthrough (`AGILITY_ALLOW_HEADER_TOKEN_OVERRIDE=true` + `X-Agility-Access-Token` header). Never commit tokens into source control.

### Environment Variables

| Variable | Applies To | Default | Description |
| :--- | :--- | :--- | :--- |
| `AGILITY_BASE_URL` | Both | *(required)* | Instance URL, e.g. `https://wwwXX.agility.us.digital.ai/YourInstance` |
| `AGILITY_ACCESS_TOKEN` | Both | *(required)* | Personal or service-account Bearer token (starts with `1.`) |
| `AGILITY_USE_OAUTH_REST` | Both | `false` | Set `true` for on-prem IIS with Windows Integrated Auth (`rest-1.oauth.v1`) |
| `AGILITY_READ_ONLY` | Both | `false` | Set `true` to disable all create/update/bulk/lifecycle tools |
| `AGILITY_DEFAULT_PAGE_SIZE` | Both | `25` | Default `query.v1` page size |
| `AGILITY_MAX_PAGE_SIZE` | Both | `100` | Maximum allowed `query.v1` page size |
| `AGILITY_TIMEOUT_SECONDS` | Both | `30` | HTTP timeout for Agility API calls |
| `AGILITY_MAX_RETRIES` | Both | `3` | Retry count for transient read failures |
| `AGILITY_ALLOW_HEADER_TOKEN_OVERRIDE` | HTTP | `false` | Allow callers to pass `X-Agility-Access-Token` per request |
| `MCP_ENDPOINT` | HTTP | `/mcp` | Streamable HTTP route |
| `MCP_STATELESS_MODE` | HTTP | `true` | Stateless Streamable HTTP (recommended for Copilot Studio / On-Prem Gateway) |
| `MCP_API_KEY` | HTTP | *(empty)* | Optional shared API key enforced via `X-API-Key` or `Authorization: Bearer` |
| `MCP_API_KEY_HEADER` | HTTP | `X-API-Key` | Custom header name checked when `MCP_API_KEY` is set |
| `MCP_ALLOWED_ORIGINS` | HTTP | *(empty)* | Comma-separated allowed `Origin` values (enforced by `McpHttpServer`) |

---

## Build & Test

```powershell
dotnet restore DigitalAiAgilityMcp.sln
dotnet build DigitalAiAgilityMcp.sln
dotnet test DigitalAiAgilityMcp.sln
```

---

## Running & Connecting Clients

### 1. STDIO Server — Visual Studio & VS Code GitHub Copilot / Claude Desktop

#### Ready-to-Use Self-Contained Windows Downloads (No Local Build or .NET SDK Required)
- **Direct from Git (`prebuilt/stdio-win-x64/`):** Download [`DigitalAi.Agility.Mcp.Stdio.exe`](prebuilt/stdio-win-x64/DigitalAi.Agility.Mcp.Stdio.exe) + [`appsettings.json`](prebuilt/stdio-win-x64/appsettings.json) directly from the repo, update `BaseUrl` and `AccessToken`, and configure in Visual Studio GitHub Copilot.
- **ZIP Release (`EXE + DLLs + appsettings.json`):** Download `DigitalAi.Agility.Mcp.Stdio-win-x64.zip` from [GitHub Releases](https://github.com/KeerthiRB/digital-ai-mcp/releases).
- See the step-by-step **VS Code & Visual Studio** setup guide: **[docs/VISUAL_STUDIO_COPILOT_SETUP.md](docs/VISUAL_STUDIO_COPILOT_SETUP.md)** (sample configs: [config-examples/vscode-mcp-stdio.json](config-examples/vscode-mcp-stdio.json) and [config-examples/visual-studio-mcp.json](config-examples/visual-studio-mcp.json)).

#### Rebuilding the Self-Contained Release Locally (Maintainers Only)
```powershell
# Refresh prebuilt/stdio-win-x64/ (single-file self-contained EXE + appsettings.json)
.\scripts\publish-stdio-release.ps1 -SingleFile

# Or build publish/DigitalAi.Agility.Mcp.Stdio-win-x64.zip (EXE + DLLs + appsettings.json)
.\scripts\publish-stdio-release.ps1
```

*(For VS Code, copy [`config-examples/vscode-mcp-stdio.json`](config-examples/vscode-mcp-stdio.json) into `.vscode/mcp.json`. For Claude Desktop, see [`config-examples/claude-desktop-stdio.json`](config-examples/claude-desktop-stdio.json).)*

---

### 2. Streamable HTTP Server — Localhost (VS Code / MCP Inspector)

```powershell
$env:AGILITY_BASE_URL = "https://wwwXX.agility.us.digital.ai/YourInstance"
$env:AGILITY_ACCESS_TOKEN = "1.<your-token>"
dotnet run --project src/DigitalAi.Agility.Mcp.Http/DigitalAi.Agility.Mcp.Http.csproj
```

Verify health:
```powershell
curl.exe http://localhost:5000/health
```

- **VS Code GitHub Copilot:** Copy [`config-examples/vscode-mcp-http.json`](config-examples/vscode-mcp-http.json) to `.vscode/mcp.json` pointing to `http://localhost:5000/mcp`.
- **MCP Inspector:** Run `npx @modelcontextprotocol/inspector`, select **Streamable HTTP**, and connect to `http://localhost:5000/mcp`.

---

### 3. Connecting to Office Copilot & Windows Copilot (Microsoft 365 Copilot)

Microsoft 365 Copilot runs in Microsoft's cloud and cannot spawn local STDIO processes or reach `localhost` directly. Use the **`DigitalAi.Agility.Mcp.Http`** server with one of the following network bridges:

#### A. Quick Dev Testing with Microsoft Dev Tunnels
```powershell
$env:MCP_API_KEY = "<strong-dev-api-key>"
dotnet run --project src/DigitalAi.Agility.Mcp.Http/DigitalAi.Agility.Mcp.Http.csproj
# In a second terminal:
devtunnel user login
devtunnel host -p 5000 --allow-anonymous
```
Register the generated `https://<tunnel-id>-5000.<region>.devtunnels.ms/mcp` URL in **Microsoft Copilot Studio → Agent → Tools → Add a tool → Model Context Protocol**, configure your `X-API-Key` header, publish, and enable the **Teams and Microsoft 365 Copilot** channel.

#### B. Corporate Office Network — Zero Inbound Firewall Ports (On-Premises Data Gateway)
1. Host `DigitalAi.Agility.Mcp.Http` on an internal office server with `MCP_STATELESS_MODE=true` and `MCP_API_KEY=<secret>`.
2. Install **Microsoft On-Premises Data Gateway** on the office network (outbound port 443 only).
3. In Power Platform, import [`config-examples/copilot-studio-onprem-connector.yaml`](config-examples/copilot-studio-onprem-connector.yaml) (`x-ms-agentic-protocol: mcp-streamable-1.0`) and check **Connect via on-premises data gateway**.
4. Select **No authentication** on the Security tab, then under **Definition → Policies → + New policy → Set HTTP header** (Request), inject `X-API-Key: <secret>` (and optionally `X-Access-Mode: Read` for a read-only connector).
5. Attach the Custom Connector to a Copilot Studio agent and publish to **Teams and Microsoft 365 Copilot**.

#### C. Corporate Office Network — Entra Application Proxy / VNet / Azure APIM
Host `DigitalAi.Agility.Mcp.Http` behind **Microsoft Entra Application Proxy**, **Power Platform VNet Integration**, or **Azure API Management**. Configure `McpHttp:OAuthProtectedResource` in `appsettings.json` to publish RFC 9728 OAuth discovery metadata at `/.well-known/oauth-protected-resource`.

#### D. Windows 11 On-Device Agent Registry (`odr.exe`, builds 26220.7262+)
- Intranet HTTP: `odr.exe mcp add --uri https://intranet-mcp.corp.local/mcp`
- Local STDIO: `odr.exe mcp add config-examples\windows-odr-manifest.json`

---

## Exposed MCP Capabilities

### Tools (21)

| Category | Tool Name | API Surface | Read-Only |
| :--- | :--- | :--- | :---: |
| Diagnostics | `agility_test_connection` | `meta.v1` + `query.v1` | Yes |
| Generic Query | `agility_query` | `POST /query.v1` | Yes |
| Lookup | `agility_get_asset` | `POST /query.v1` | Yes |
| Backlog | `agility_search_stories` | `POST /query.v1` | Yes |
| Defects | `agility_search_defects` | `POST /query.v1` | Yes |
| Portfolio | `agility_search_epics` | `POST /query.v1` | Yes |
| Tasks | `agility_list_tasks` | `POST /query.v1` | Yes |
| Sprints | `agility_list_sprints` | `POST /query.v1` | Yes |
| Sprints | `agility_get_sprint_backlog` | `POST /query.v1` (`PrimaryWorkitem` + totals) | Yes |
| Org | `agility_list_projects` | `POST /query.v1` (`Scope`) | Yes |
| Org | `agility_list_teams` | `POST /query.v1` (`Team`) | Yes |
| Org | `agility_list_members` | `POST /query.v1` (`Member`) | Yes |
| Audit | `agility_get_asset_history` | `GET /rest-1.v1/Hist/...` | Yes |
| Schema | `agility_get_asset_metadata` | `GET /meta.v1/...` | Yes |
| Templates | `agility_get_new_asset_template` | `GET /rest-1.v1/New/...` | Yes |
| Write | `agility_create_story` | `POST /api/asset` | No |
| Write | `agility_create_defect` | `POST /api/asset` | No |
| Write | `agility_create_task` | `POST /api/asset` | No |
| Write | `agility_update_asset` | `POST /api/asset` | No |
| Lifecycle | `agility_execute_operation` | `POST /rest-1.v1/Data/...?op=...` | No |
| Bulk | `agility_bulk_assets` | `POST /api/asset` (`?previewonly=true` supported) | No |

### Resources & Resource Templates (4)
- `agility://config/status` — Non-sensitive server configuration snapshot.
- `agility://meta/types` — Quick cheat-sheet of Scrum asset types, prefixes, and endpoints.
- `agility://meta/{assetType}` — Live schema discovery from `meta.v1/{assetType}` (custom fields, relationships, operations).
- `agility://asset/{assetType}/{id}` — Live asset lookup by type and ID.

### Prompts (4)
- `sprint_standup_summary` — Daily Scrum standup summary from active sprint backlog and tasks.
- `sprint_planning_assistant` — Prioritized sprint candidate planning with capacity guidance.
- `defect_triage` — Open defect triage by priority, owner, and sprint assignment.
- `story_refinement` — Definition-of-Ready review and sub-task breakdown for a Story.
