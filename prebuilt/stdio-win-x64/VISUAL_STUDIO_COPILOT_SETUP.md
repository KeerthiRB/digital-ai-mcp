# Configure Digital.ai Agility STDIO MCP Server (EXE) in Visual Studio GitHub Copilot

This guide explains how to download the self-contained **Digital.ai Agility STDIO MCP Server** release package (`.exe`, `.dll`s, and `appsettings.json`), configure your `BaseUrl` and `AccessToken`, and connect it to **GitHub Copilot Agent Mode in Visual Studio** — with **no .NET SDK or build tools required**.

---

## Prerequisites

- **Visual Studio 2022 (17.14 or later)** or **Visual Studio 2026** with **GitHub Copilot** enabled and signed in.
- Access to your **Digital.ai Agility** *(formerly VersionOne)* instance.
- A Digital.ai Agility **Personal Access Token** (starts with `1.`).

> Because this release is built as a **self-contained Windows x64 package**, you do **not** need to install .NET 10 separately.

---

## Step 1: Download the Ready-to-Run EXE (No Local Build Required)

You have **two zero-build download options**:

### Option 1 (Fastest — Direct from Git Repo `prebuilt/stdio-win-x64/`)
1. Open [`prebuilt/stdio-win-x64/`](https://github.com/KeerthiRB/digital-ai-mcp/tree/main/prebuilt/stdio-win-x64) in GitHub (or clone the repo).
2. Download these **2 files** into a local folder such as `C:\mcp\DigitalAiAgilityStdio\`:
   - `DigitalAi.Agility.Mcp.Stdio.exe` *(self-contained single-file Windows x64 executable — all .NET runtime DLLs bundled inside)*
   - `appsettings.json`
3. *(Important on Windows)* Unblock the downloaded `.exe` in PowerShell:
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
3. Under **Personal Access Tokens**, enter a name (e.g., `Visual Studio Copilot MCP`) and click **Add**.
4. Copy the generated token immediately (it starts with `1.`).

> **Security Note:** Agility access tokens do not expire and carry the permissions of your account. Never commit `appsettings.json` containing your token to source control, and never share screenshots of your token.

---

## Step 3: Update `appsettings.json`

Open `C:\mcp\DigitalAiAgilityStdio\appsettings.json` in Notepad or Visual Studio and fill in your `BaseUrl` and `AccessToken`:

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

> **Tip:** The executable always loads `appsettings.json` from the **same directory as `DigitalAi.Agility.Mcp.Stdio.exe`** (`AppContext.BaseDirectory`), regardless of which Visual Studio solution you have open. You can also place your private credentials in `appsettings.Local.json` beside the `.exe` so future upgrades do not overwrite them.

---

## Step 4: Configure the EXE in Visual Studio (`mcp.json`)

Visual Studio automatically discovers MCP servers from any of these locations:

| Scope | File Path | Recommended Use |
| :--- | :--- | :--- |
| **Global (all solutions)** | `%USERPROFILE%\.mcp.json` *(e.g. `C:\Users\<you>\.mcp.json`)* | **Recommended** — configure once and use in every Visual Studio solution. |
| **Solution-specific (private)** | `<SolutionDir>\.vs\mcp.json` | Only for one solution; ignored by Git automatically. |
| **Repository-shared** | `<SolutionDir>\.mcp.json` | Shared with a team (never put tokens inside this file!). |

### Option A: Using `appsettings.json` (Simplest)

Create or edit `%USERPROFILE%\.mcp.json` (or `<SolutionDir>\.vs\mcp.json`) with:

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

> Make sure Windows backslashes are escaped as double backslashes (`\\`) or use forward slashes (`C:/mcp/DigitalAiAgilityStdio/DigitalAi.Agility.Mcp.Stdio.exe`).

### Option B: Passing Credentials via Environment Variables Instead of `appsettings.json`

If you prefer keeping `appsettings.json` blank and letting Visual Studio prompt you for your token securely:

```json
{
  "$schema": "https://json.schemastore.org/mcp.json",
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

*(Environment variables always take precedence over values in `appsettings.json`.)*

---

## Step 5: Enable and Verify in Visual Studio GitHub Copilot

1. Open your solution in **Visual Studio** (or restart Visual Studio after creating `%USERPROFILE%\.mcp.json`).
2. Open the **GitHub Copilot Chat** window (**View → GitHub Copilot Chat**).
3. Switch the chat mode selector at the bottom of the prompt box from **Ask** to **Agent** mode.
   - *MCP tools are only active in **Agent** mode.*
4. Click the **Tools** icon (wrench/sliders) in the Copilot Chat input bar:
   - Expand **`digitalai-agility-scrum`** and confirm the **21 `agility_*` tools** are listed and checked.
   - *(Tip: You can also open your `.mcp.json` file in Visual Studio and click the **Start** / **Restart** CodeLens link above `"digitalai-agility-scrum"`.)*
5. Run a quick verification prompt in Copilot Chat (**Agent** mode):
   > `Run agility_test_connection to verify my Digital.ai Agility connection.`

If both `step1_baseUrlMetaCheck` (`meta.v1/Story`) and `step2_tokenQueryCheck` (`query.v1`) return `"ok": true`, you are ready to go!

---

## Example Prompts to Try in Visual Studio Copilot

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
| **Tools do not appear in Copilot Chat** | Confirm Copilot Chat is switched to **Agent** mode (not *Ask*), check JSON syntax in `%USERPROFILE%\.mcp.json`, and verify double backslashes `\\` in the `.exe` path. |
| **Server fails to start / Access Denied** | Run `Unblock-File C:\mcp\DigitalAiAgilityStdio\*` in PowerShell to remove Windows Mark-of-the-Web flags from downloaded files. |
| **HTTP 401 Unauthorized** | Confirm `AccessToken` starts with `1.` and has no extra spaces or quotes. If using on-prem IIS with Windows Integrated Authentication, set `"UseOAuthRestEndpoint": true` in `appsettings.json`. |
| **BaseUrl not configured error** | Verify `appsettings.json` sits in the exact same folder as `DigitalAi.Agility.Mcp.Stdio.exe` and contains `"Agility": { "BaseUrl": "..." }`. |
| **Inspect server startup logs** | Open **View → Output** in Visual Studio and select **GitHub Copilot** (or **MCP**) from the **Show output from** dropdown. The server writes diagnostic logs to `stderr` so they appear in the Output pane without breaking JSON-RPC on `stdout`. |
| **Quick standalone command-line test** | Run this in PowerShell from any folder to confirm the `.exe` launches and loads `appsettings.json`:<br>`'{"jsonrpc":"2.0","id":1,"method":"resources/read","params":{"uri":"agility://config/status"}}' \| C:\mcp\DigitalAiAgilityStdio\DigitalAi.Agility.Mcp.Stdio.exe` |
