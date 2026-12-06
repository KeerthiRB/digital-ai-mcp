# Configure Digital.ai Agility STDIO MCP Server (EXE) in VS Code & Visual Studio GitHub Copilot

This guide explains how to download the self-contained **Digital.ai Agility STDIO MCP Server** (`.exe` + `appsettings.json`), update your `BaseUrl` and `AccessToken`, and connect it to **GitHub Copilot Agent Mode** in both **Visual Studio Code (VS Code)** and **Visual Studio** — with **no local build or .NET SDK required**.

---

## Prerequisites

- **Visual Studio Code (v1.99+)** with the **GitHub Copilot Chat** extension signed in, **and/or**
- **Visual Studio 2022 (17.14+)** or **Visual Studio 2026** with **GitHub Copilot** enabled.
- Access to your **Digital.ai Agility** *(formerly VersionOne)* instance.
- A Digital.ai Agility **Personal Access Token** (starts with `1.`).

> Because this release is built as a **self-contained Windows x64 executable**, you do **not** need to install .NET 10 separately.

---

## Step 1: Download the Ready-to-Run EXE (No Local Build Required)

You have **two zero-build download options**:

### Option 1 (Fastest — Direct from Git Repo `prebuilt/stdio-win-x64/`)
1. Open [`prebuilt/stdio-win-x64/`](https://github.com/KeerthiRB/digital-ai-mcp/tree/main/prebuilt/stdio-win-x64) in GitHub (or clone the repo).
2. Download these **2 files** into a local folder such as `C:\mcp\DigitalAiAgilityStdio\`:
   - `DigitalAi.Agility.Mcp.Stdio.exe` *(self-contained single-file Windows x64 executable — all .NET runtime DLLs bundled inside)*
   - `appsettings.json`
3. *(Important on Windows)* Unblock the downloaded `.exe` in PowerShell so SmartScreen does not block Copilot from launching it:
   ```powershell
   Unblock-File C:\mcp\DigitalAiAgilityStdio\DigitalAi.Agility.Mcp.Stdio.exe
   ```

### Option 2 (ZIP Package with EXE + DLLs from GitHub Releases)
1. Go to the repository's **Releases** page:
   `https://github.com/KeerthiRB/digital-ai-mcp/releases`
2. Download **`DigitalAi.Agility.Mcp.Stdio-win-x64.zip`** from the latest release.
3. Right-click the `.zip` → **Properties** → check **Unblock** → **OK** (or run `Unblock-File .\DigitalAi.Agility.Mcp.Stdio-win-x64.zip`).
4. Extract to `C:\mcp\DigitalAiAgilityStdio\`, which contains `DigitalAi.Agility.Mcp.Stdio.exe`, `DigitalAi.Agility.Mcp.Stdio.dll`, bundled runtime `.dll` files, and `appsettings.json`.

---

## Step 2: Generate Your Digital.ai Agility Access Token

1. Sign in to your Digital.ai Agility instance in your browser.
2. Click your **Member Avatar** (top-right corner) → **Applications**.
3. Under **Personal Access Tokens**, enter a name (e.g., `GitHub Copilot MCP`) and click **Add**.
4. Copy the generated token immediately (it starts with `1.`).

> **Security Note:** Agility access tokens do not expire and carry the permissions of your account. Never commit `appsettings.json` containing your token to source control, and never share screenshots of your token.

---

## Step 3: Update `appsettings.json`

Open `C:\mcp\DigitalAiAgilityStdio\appsettings.json` in VS Code, Visual Studio, or Notepad and fill in your `BaseUrl` and `AccessToken`:

```json
{
  "Agility": {
    "BaseUrl": "https://wwwXX.agility.us.digital.ai/YourInstance",
    "AccessToken": "1.PASTE_YOUR_ACCESS_TOKEN_HERE",
    "UseOAuthRestEndpoint": false,
    "DefaultPageSize": 25,
    "MaxPageSize": 100,
    "TimeoutSeconds": 30,
    "MaxRetries": 3,
    "ReadOnlyMode": false
  },
  "Logging": {
    "LogLevel": {
      "Default": "Warning"
    }
  }
}
```

### Key Settings Explained
| Setting | Description |
| :--- | :--- |
| `BaseUrl` | Your Agility instance root URL (no trailing slash, no `/query.v1` suffix), e.g. `https://www20.agility.us.digital.ai/YourInstance`. |
| `AccessToken` | Your Agility Bearer token starting with `1.`. |
| `UseOAuthRestEndpoint` | Leave `false` for Digital.ai Cloud. Set to `true` only for on-premises IIS instances using Windows Integrated Authentication (`rest-1.oauth.v1`). |
| `ReadOnlyMode` | Set to `true` if you want Copilot to only read stories, sprints, defects, and metadata while blocking all create/update/delete tools. |
| `DefaultPageSize` / `MaxPageSize` | Caps `query.v1` page sizes (default `25`, max `100`) so large backlogs do not overflow Copilot's context window. |

> **Tip:** The executable always loads `appsettings.json` from the **same directory as `DigitalAi.Agility.Mcp.Stdio.exe`** (`AppContext.BaseDirectory`), regardless of which workspace or solution you have open. You can also place your private credentials in `appsettings.Local.json` beside the `.exe` so future upgrades do not overwrite them.

---

## Step 4A: Configure in Visual Studio Code (VS Code — GitHub Copilot)

### 1. Open or Create Your VS Code MCP Configuration

Choose either global (recommended) or workspace-only scope:

| Scope | How to Open / File Path | Recommended Use |
| :--- | :--- | :--- |
| **User / Global (all workspaces)** | Press `Ctrl+Shift+P` → **`MCP: Open User Configuration`** *(saves to `%APPDATA%\Code\User\mcp.json`)* | **Recommended** — configure once and use in every VS Code project. |
| **Workspace-specific** | Create `.vscode/mcp.json` in your project root | Only for one repository (add to `.gitignore` if you put secrets inside). |

*(Quick CLI/UI alternative: Press `Ctrl+Shift+P` → **`MCP: Add Server...`** → choose **Command (stdio)** → enter `C:\mcp\DigitalAiAgilityStdio\DigitalAi.Agility.Mcp.Stdio.exe` → give it the name `digitalai-agility-scrum`.)*

### 2. Paste the Configuration

#### Option A: Using `appsettings.json` (Simplest)

```json
{
  "servers": {
    "digitalai-agility-scrum": {
      "type": "stdio",
      "command": "C:\\mcp\\DigitalAiAgilityStdio\\DigitalAi.Agility.Mcp.Stdio.exe",
      "args": []
    }
  }
}
```

> Use double backslashes (`\\`) or forward slashes (`C:/mcp/DigitalAiAgilityStdio/DigitalAi.Agility.Mcp.Stdio.exe`) in JSON paths.

#### Option B: Secure Token Prompt in VS Code (No Token Saved in `appsettings.json`)

If you prefer leaving `AccessToken` blank in `appsettings.json` and letting VS Code prompt you securely on startup:

```json
{
  "inputs": [
    {
      "id": "agility_token",
      "type": "promptString",
      "description": "Digital.ai Agility Access Token (starts with 1.)",
      "password": true
    }
  ],
  "servers": {
    "digitalai-agility-scrum": {
      "type": "stdio",
      "command": "C:\\mcp\\DigitalAiAgilityStdio\\DigitalAi.Agility.Mcp.Stdio.exe",
      "args": [],
      "env": {
        "AGILITY_BASE_URL": "https://wwwXX.agility.us.digital.ai/YourInstance",
        "AGILITY_ACCESS_TOKEN": "${input:agility_token}"
      }
    }
  }
}
```

*(Environment variables always override values in `appsettings.json`.)*

### 3. Start, Trust, and Verify in VS Code Copilot Chat

1. Save `mcp.json`. Click the **Start** CodeLens button directly above `"digitalai-agility-scrum"` (or press `Ctrl+Shift+P` → **`MCP: List Servers`** → select `digitalai-agility-scrum` → **Start Server**).
2. Click **Trust** when VS Code asks whether to trust this local MCP server.
3. Open **GitHub Copilot Chat** (`Ctrl+Alt+I`).
4. Switch the mode selector at the bottom of the chat panel from **Ask** to **Agent** mode.
   - *MCP tools are only available in **Agent** mode.*
5. Click the **Tools** icon (wrench/sliders) in the chat input bar and confirm **`digitalai-agility-scrum`** and all **21 `agility_*` tools** are listed and checked.
6. Run a quick verification prompt:
   > `Run agility_test_connection to verify my Digital.ai Agility connection.`

If both `step1_baseUrlMetaCheck` (`meta.v1/Story`) and `step2_tokenQueryCheck` (`query.v1`) return `"ok": true`, VS Code Copilot is connected!

---

## Step 4B: Configure in Visual Studio (IDE — 2022 17.14+ / 2026)

### 1. Choose a Visual Studio `mcp.json` Location

| Scope | File Path | Recommended Use |
| :--- | :--- | :--- |
| **Global (all solutions)** | `%USERPROFILE%\.mcp.json` *(e.g. `C:\Users\<you>\.mcp.json`)* | **Recommended** — configure once and use in every Visual Studio solution. |
| **Solution-specific (private)** | `<SolutionDir>\.vs\mcp.json` | Only for one solution; ignored by Git automatically. |
| **Repository-shared** | `<SolutionDir>\.mcp.json` | Shared with a team (never put tokens inside this file!). |

### 2. Paste the Configuration

```json
{
  "$schema": "https://json.schemastore.org/mcp.json",
  "servers": {
    "digitalai-agility-scrum": {
      "type": "stdio",
      "command": "C:\\mcp\\DigitalAiAgilityStdio\\DigitalAi.Agility.Mcp.Stdio.exe",
      "args": []
    }
  }
}
```

*(You can also use the same `"inputs"` + `"env"` block from VS Code Option B above if you prefer environment-variable prompts over `appsettings.json`.)*

### 3. Enable and Verify in Visual Studio Copilot Chat

1. Open your solution in **Visual Studio** (or restart Visual Studio after creating `%USERPROFILE%\.mcp.json`).
2. Open **View → GitHub Copilot Chat**.
3. Switch the chat mode selector from **Ask** to **Agent** mode.
4. Click the **Tools** icon (wrench/sliders) in Copilot Chat and confirm **`digitalai-agility-scrum`** and the **21 `agility_*` tools** are enabled *(or open `.mcp.json` in Visual Studio and click the **Start** / **Restart** CodeLens link above the server entry)*.
5. Run:
   > `Run agility_test_connection to verify my Digital.ai Agility connection.`

---

## Example Prompts to Try in VS Code or Visual Studio Copilot

- *"List my active Scrum sprints in Agility."*
- *"Get the sprint backlog summary for Sprint 24."*
- *"Show all open defects assigned to Team Alpha."*
- *"Inspect the Story schema metadata (`agility_get_asset_metadata`) and show custom fields starting with `Custom_`."*
- *"Get story `B-01234` and list its sub-tasks."*
- *"Create a sub-task under `Story:1207` named 'Add unit tests' with a 4 hour ToDo estimate."*

---

## Troubleshooting

| Symptom | Cause & Fix |
| :--- | :--- |
| **Tools do not appear in Copilot Chat** | Confirm Copilot Chat is switched to **Agent** mode (not *Ask*), check JSON syntax in `mcp.json`, and verify double backslashes `\\` in the `.exe` path. |
| **Server fails to start / Access Denied** | Run `Unblock-File C:\mcp\DigitalAiAgilityStdio\*` in PowerShell to remove Windows Mark-of-the-Web flags from downloaded files. |
| **HTTP 401 Unauthorized** | Confirm `AccessToken` starts with `1.` and has no extra spaces or quotes. If using on-prem IIS with Windows Integrated Authentication, set `"UseOAuthRestEndpoint": true` in `appsettings.json`. |
| **BaseUrl not configured error** | Verify `appsettings.json` sits in the exact same folder as `DigitalAi.Agility.Mcp.Stdio.exe` and contains `"Agility": { "BaseUrl": "..." }`. |
| **Inspect server logs in VS Code** | Press `Ctrl+Shift+P` → **`MCP: List Servers`** → select `digitalai-agility-scrum` → **Show Output**. |
| **Inspect server logs in Visual Studio** | Open **View → Output** and select **GitHub Copilot** (or **MCP**) from the **Show output from** dropdown. |
| **Quick standalone command-line test** | Run this in PowerShell from any folder to confirm the `.exe` launches and loads `appsettings.json`:<br>`'{"jsonrpc":"2.0","id":1,"method":"resources/read","params":{"uri":"agility://config/status"}}' \| C:\mcp\DigitalAiAgilityStdio\DigitalAi.Agility.Mcp.Stdio.exe` |
