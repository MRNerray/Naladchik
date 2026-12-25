$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { Write-Error "csc.exe not found"; exit 1 }

if (-not (Test-Path (Join-Path $root "Naladchik.ico"))) {
    & (Join-Path $root "src\make-icon.ps1")
}

$sources = Get-ChildItem -Path (Join-Path $root "src") -Filter "*.cs" | ForEach-Object { $_.FullName }

$compilerArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/codepage:65001",
    "/out:$root\Naladchik.exe",
    "/win32icon:$root\Naladchik.ico",
    "/win32manifest:$root\src\app.manifest",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Management.dll"
) + $sources

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) { Write-Error "Compilation failed"; exit $LASTEXITCODE }
Write-Host "Build OK: $root\Naladchik.exe"
