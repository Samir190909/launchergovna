param(
    [switch]$ForceIcon
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root "src"
$dist = Join-Path $root "dist"
$icon = Join-Path $src "app.ico"
$preview = Join-Path $root "docs\app-icon.png"
$manifest = Join-Path $src "app.manifest"
$output = Join-Path $dist "CNF-Launcher.exe"

New-Item -ItemType Directory -Path $dist -Force | Out-Null
if ($ForceIcon -or -not (Test-Path -LiteralPath $icon)) {
    & "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "tools\New-AppIcon.ps1") -Output $icon -Preview $preview
    if ($LASTEXITCODE -ne 0) { throw "Icon generation failed." }
}

$csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) { throw ".NET Framework 4.x C# compiler was not found: $csc" }
$sources = @(Get-ChildItem -LiteralPath $src -Filter "*.cs" | Sort-Object Name | ForEach-Object { $_.FullName })
$arguments = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/optimize+",
    "/debug-",
    "/warn:4",
    "/langversion:5",
    "/win32icon:$icon",
    "/win32manifest:$manifest",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/out:$output"
) + $sources

& $csc $arguments
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE." }

$item = Get-Item -LiteralPath $output
$hash = Get-FileHash -LiteralPath $output -Algorithm SHA256
Write-Host ("Built {0} ({1:N0} bytes)" -f $item.FullName, $item.Length)
Write-Host ("SHA-256 {0}" -f $hash.Hash)
