param(
    [string]$Runtime = "win-x64",
    [string]$Configuration = "Release",
    [string]$OutputRoot = "publish",
    [switch]$SingleFile
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "src\DigitalAi.Agility.Mcp.Stdio\DigitalAi.Agility.Mcp.Stdio.csproj"
$publishDir = if ($SingleFile) {
    Join-Path $repoRoot "prebuilt\stdio-$Runtime"
} else {
    Join-Path $repoRoot "$OutputRoot\DigitalAi.Agility.Mcp.Stdio-$Runtime"
}
$zipPath = Join-Path $repoRoot "$OutputRoot\DigitalAi.Agility.Mcp.Stdio-$Runtime.zip"

# Prefer 64-bit dotnet CLI when available on Windows
$dotnetExe = "dotnet"
if (Test-Path "C:\Program Files\dotnet\dotnet.exe") {
    $dotnetExe = "C:\Program Files\dotnet\dotnet.exe"
}

$modeLabel = if ($SingleFile) { "self-contained single-file EXE" } else { "self-contained EXE + DLLs" }
Write-Host "Publishing DigitalAi.Agility.Mcp.Stdio ($Configuration | $Runtime | $modeLabel)..."
if (Test-Path $publishDir) {
    Remove-Item -Recurse -Force $publishDir
}
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

$publishArgs = @(
    "publish", $projectPath,
    "-c", $Configuration,
    "-r", $Runtime,
    "--self-contained", "true",
    "-p:DebugType=none",
    "-p:DebugSymbols=false",
    "-o", $publishDir
)

if ($SingleFile) {
    $publishArgs += "-p:PublishSingleFile=true"
    $publishArgs += "-p:IncludeNativeLibrariesForSelfExtract=true"
    $publishArgs += "-p:EnableCompressionInSingleFile=true"
} else {
    $publishArgs += "-p:PublishSingleFile=false"
}

& $dotnetExe @publishArgs

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

# Include Visual Studio Copilot setup guide & sample mcp.json alongside the EXE and appsettings.json
$setupGuide = Join-Path $repoRoot "docs\VISUAL_STUDIO_COPILOT_SETUP.md"
if (Test-Path $setupGuide) {
    Copy-Item $setupGuide (Join-Path $publishDir "VISUAL_STUDIO_COPILOT_SETUP.md") -Force
}

$vsConfig = Join-Path $repoRoot "config-examples\visual-studio-mcp.json"
if (Test-Path $vsConfig) {
    Copy-Item $vsConfig (Join-Path $publishDir "mcp.json.example") -Force
}

if (-not $SingleFile) {
    if (Test-Path $zipPath) {
        Remove-Item -Force $zipPath
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($publishDir, $zipPath)
}

$exePath = Join-Path $publishDir "DigitalAi.Agility.Mcp.Stdio.exe"
$appSettingsPath = Join-Path $publishDir "appsettings.json"

Write-Host ""
Write-Host "Self-contained STDIO package ready:"
Write-Host "  Folder:       $publishDir"
if (-not $SingleFile) {
    Write-Host "  Archive:      $zipPath"
}
Write-Host "  EXE exists:   $(Test-Path $exePath)"
Write-Host "  appsettings:  $(Test-Path $appSettingsPath)"
