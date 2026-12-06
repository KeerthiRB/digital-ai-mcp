param(
    [string]$Runtime = "win-x64",
    [string]$Configuration = "Release",
    [string]$OutputRoot = "publish"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "src\DigitalAi.Agility.Mcp.Stdio\DigitalAi.Agility.Mcp.Stdio.csproj"
$publishDir = Join-Path $repoRoot "$OutputRoot\DigitalAi.Agility.Mcp.Stdio-$Runtime"
$zipPath = Join-Path $repoRoot "$OutputRoot\DigitalAi.Agility.Mcp.Stdio-$Runtime.zip"

# Prefer 64-bit dotnet CLI when available on Windows
$dotnetExe = "dotnet"
if (Test-Path "C:\Program Files\dotnet\dotnet.exe") {
    $dotnetExe = "C:\Program Files\dotnet\dotnet.exe"
}

Write-Host "Publishing DigitalAi.Agility.Mcp.Stdio ($Configuration | $Runtime | self-contained)..."
if (Test-Path $publishDir) {
    Remove-Item -Recurse -Force $publishDir
}
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

& $dotnetExe publish $projectPath `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

# Include Visual Studio Copilot setup guide & sample mcp.json alongside the EXE, DLLs, and appsettings.json
$setupGuide = Join-Path $repoRoot "docs\VISUAL_STUDIO_COPILOT_SETUP.md"
if (Test-Path $setupGuide) {
    Copy-Item $setupGuide (Join-Path $publishDir "VISUAL_STUDIO_COPILOT_SETUP.md") -Force
}

$vsConfig = Join-Path $repoRoot "config-examples\visual-studio-mcp.json"
if (Test-Path $vsConfig) {
    Copy-Item $vsConfig (Join-Path $publishDir "mcp.json.example") -Force
}

if (Test-Path $zipPath) {
    Remove-Item -Force $zipPath
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($publishDir, $zipPath)

$exePath = Join-Path $publishDir "DigitalAi.Agility.Mcp.Stdio.exe"
$dllPath = Join-Path $publishDir "DigitalAi.Agility.Mcp.Stdio.dll"
$appSettingsPath = Join-Path $publishDir "appsettings.json"

Write-Host ""
Write-Host "Self-contained STDIO release package ready:"
Write-Host "  Folder:       $publishDir"
Write-Host "  Archive:      $zipPath"
Write-Host "  EXE exists:   $(Test-Path $exePath)"
Write-Host "  DLL exists:   $(Test-Path $dllPath)"
Write-Host "  appsettings:  $(Test-Path $appSettingsPath)"
