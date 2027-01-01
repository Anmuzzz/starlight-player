# Собирает установщик Starlight Player для Windows (Inno Setup).
# Требуется:
#   1) собранная Windows-версия в windows\bin (.\windows\build.ps1 после .\scripts\fetch-tools.ps1)
#   2) Inno Setup 6 (https://jrsoftware.org/isdl.php; можно поставить так: winget install JRSoftware.InnoSetup)
#
# Пример:  powershell -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
param(
    [string]$Version = '2.0.0',
    [string]$BinDir,
    [string]$OutputDir,
    [string]$IsccPath
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
if (!$BinDir) { $BinDir = Join-Path $repo 'windows\bin' }
if (!$OutputDir) { $OutputDir = Join-Path $repo 'dist' }
if (!(Test-Path -LiteralPath (Join-Path $BinDir 'Starlight Player.exe'))) {
    throw "Не найдена собранная версия: $BinDir\Starlight Player.exe. Сначала выполните .\scripts\fetch-tools.ps1 и .\windows\build.ps1"
}
if (!$IsccPath) {
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
        'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
        'C:\Program Files\Inno Setup 6\ISCC.exe'
    )
    $IsccPath = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (!$IsccPath) { $cmd = Get-Command iscc -ErrorAction SilentlyContinue; if ($cmd) { $IsccPath = $cmd.Source } }
}
if (!$IsccPath -or !(Test-Path -LiteralPath $IsccPath)) {
    throw 'Не найден ISCC.exe (Inno Setup 6). Установите: winget install JRSoftware.InnoSetup'
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$iss = Join-Path $repo 'installer\StarlightPlayer.iss'
$icon = Join-Path $repo 'windows\star.ico'
$numeric = "$Version.0"

Write-Host "Собираю установщик Starlight Player $Version из $BinDir ..."
& $IsccPath "/Qp" "/DMyAppVersion=$Version" "/DMyAppVersionNumeric=$numeric" "/DSourceDir=$BinDir" "/DOutputDir=$OutputDir" "/DSetupIcon=$icon" $iss
if ($LASTEXITCODE -ne 0) { throw 'ISCC завершился с ошибкой' }

$setup = Join-Path $OutputDir "Starlight-Player-$Version-Setup.exe"
if (!(Test-Path -LiteralPath $setup)) { throw "Установщик не найден: $setup" }
Get-Item -LiteralPath $setup | Select-Object FullName, Length, LastWriteTime
