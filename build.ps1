$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcDir = Join-Path $root "src"
$installerDir = Join-Path $root "installer"
$dist = Join-Path $root "dist"

# Версия берётся из src\AssemblyInfo.cs
$asmInfo = Get-Content (Join-Path $srcDir "AssemblyInfo.cs") -Raw -Encoding UTF8
$m = [regex]::Match($asmInfo, 'AssemblyFileVersion\("([0-9\.]+)"\)')
$fullVersion = "1.0.0.0"
if ($m.Success) { $fullVersion = $m.Groups[1].Value }
$parts = $fullVersion.Split('.')
$version = ($parts[0..([Math]::Min(2, $parts.Length - 1))] -join '.')
Write-Host ("=== Naladchik build " + $version + " ===")

# 1. Иконка и приложение
if (-not (Test-Path (Join-Path $root "Naladchik.ico"))) {
    & (Join-Path $srcDir "make-icon.ps1")
}
& (Join-Path $srcDir "build.ps1")
if ($LASTEXITCODE -ne 0) { throw "App build failed" }

# 2. Каталог dist
if (Test-Path $dist) {
    Get-ChildItem $dist -File -ErrorAction SilentlyContinue | Remove-Item -Force
} else {
    New-Item -ItemType Directory -Path $dist | Out-Null
}

# 3. Портативная версия
$stageRoot = Join-Path $root ".build\portable"
$stage = Join-Path $stageRoot "Naladchik"
if (Test-Path $stageRoot) { Remove-Item $stageRoot -Recurse -Force }
New-Item -ItemType Directory -Path $stage -Force | Out-Null
Copy-Item (Join-Path $root "Naladchik.exe") $stage
Copy-Item (Join-Path $root "Naladchik.ico") $stage
Copy-Item (Join-Path $root "README.md") $stage
Copy-Item (Join-Path $root "LICENSE") $stage
$portableZip = Join-Path $dist ("Naladchik-Portable-" + $version + ".zip")
Compress-Archive -Path $stage -DestinationPath $portableZip -Force
Write-Host ("Portable: " + $portableZip)

# 4. Установщик (Inno Setup 6)
$iscc = $null
$candidates = @(
    (Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) "Inno Setup 6\ISCC.exe"),
    (Join-Path ([Environment]::GetFolderPath('ProgramFiles')) "Inno Setup 6\ISCC.exe"),
    (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe"),
    (Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) "Inno Setup 7\ISCC.exe")
)
foreach ($c in $candidates) {
    if ($c -and (Test-Path $c)) { $iscc = $c; break }
}
if (-not $iscc) {
    $cmd = Get-Command iscc -ErrorAction SilentlyContinue
    if ($cmd) { $iscc = $cmd.Source }
}
if ($iscc) {
    & (Join-Path $installerDir "make-setup-images.ps1") -Version $version
    & $iscc "/Qp" ("/DMyAppVersion=" + $version) ("/DMyAppVersionFull=" + $fullVersion) (Join-Path $installerDir "Naladchik.iss")
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup compile failed" }
    Write-Host ("Installer: " + (Join-Path $dist ("Naladchik-Setup-" + $version + ".exe")))
} else {
    Write-Warning "Inno Setup 6 не найден — установщик не собран. Установите Inno Setup 6 (jrsoftware.org) и повторите сборку."
}

# 5. Контрольные суммы
$files = Get-ChildItem $dist -File | Where-Object { $_.Name -ne "SHA256SUMS.txt" } | Sort-Object Name
$lines = @()
foreach ($f in $files) {
    $hash = (Get-FileHash -Algorithm SHA256 $f.FullName).Hash.ToLowerInvariant()
    $lines += ($hash + "  " + $f.Name)
}
[System.IO.File]::WriteAllLines((Join-Path $dist "SHA256SUMS.txt"), [string[]]$lines, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "=== dist ==="
Get-ChildItem $dist -File | ForEach-Object { "  {0}  ({1:N0} B)" -f $_.Name, $_.Length }
