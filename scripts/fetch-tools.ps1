# Скачивает бинарные зависимости, которые не хранятся в git:
#   windows\lib\yt-dlp.exe        — загрузка аудио и метаданных
#   windows\lib\ffmpeg.exe        — конвертация в AAC (сборка gyan.dev essentials, GPL)
#   windows\tools\roslyn\*        — компилятор C# (Microsoft.Net.Compilers.Toolset) для build.ps1
# Запуск:  powershell -ExecutionPolicy Bypass -File .\scripts\fetch-tools.ps1
param(
    [string]$YtDlpVersion = '2026.12.12',
    [string]$FfmpegVersion = '9.0.2',
    [string]$RoslynVersion = '5.13.0',
    [switch]$Force
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$repo = Split-Path $PSScriptRoot -Parent
$win = Join-Path $repo 'windows'
$lib = Join-Path $win 'lib'
$roslyn = Join-Path $win 'tools\roslyn'
New-Item -ItemType Directory -Force -Path $lib, $roslyn | Out-Null
$tmp = Join-Path ([System.IO.Path]::GetTempPath()) ('starlight-tools-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null

function Get-File([string]$Url, [string]$OutFile) {
    Write-Host "Скачиваю $Url"
    Invoke-WebRequest -Uri $Url -OutFile $OutFile -UseBasicParsing -TimeoutSec 600
}

try {
    # yt-dlp
    $ytdlp = Join-Path $lib 'yt-dlp.exe'
    if ($Force -or !(Test-Path -LiteralPath $ytdlp)) {
        Get-File "https://github.com/yt-dlp/yt-dlp/releases/download/$YtDlpVersion/yt-dlp.exe" $ytdlp
    } else { Write-Host 'yt-dlp.exe уже есть' }

    # ffmpeg
    $ffmpeg = Join-Path $lib 'ffmpeg.exe'
    if ($Force -or !(Test-Path -LiteralPath $ffmpeg)) {
        $zip = Join-Path $tmp "ffmpeg-$FfmpegVersion.zip"
        Get-File "https://www.gyan.dev/ffmpeg/builds/packages/ffmpeg-$FfmpegVersion-essentials_build.zip" $zip
        Expand-Archive -LiteralPath $zip -DestinationPath (Join-Path $tmp 'ffmpeg') -Force
        $exe = Get-ChildItem -LiteralPath (Join-Path $tmp 'ffmpeg') -Recurse -Filter 'ffmpeg.exe' | Select-Object -First 1
        if (!$exe) { throw 'ffmpeg.exe не найден в архиве' }
        Copy-Item -LiteralPath $exe.FullName -Destination $ffmpeg -Force
    } else { Write-Host 'ffmpeg.exe уже есть' }

    # Roslyn (Microsoft.Net.Compilers.Toolset)
    $csc = Join-Path $roslyn 'csc.exe'
    if ($Force -or !(Test-Path -LiteralPath $csc)) {
        $nupkg = Join-Path $tmp 'roslyn.zip'
        Get-File "https://api.nuget.org/v3-flatcontainer/microsoft.net.compilers.toolset/$RoslynVersion/microsoft.net.compilers.toolset.$RoslynVersion.nupkg" $nupkg
        $extract = Join-Path $tmp 'roslyn'
        Expand-Archive -LiteralPath $nupkg -DestinationPath $extract -Force
        $src = Join-Path $extract 'tasks\net472'
        if (!(Test-Path -LiteralPath (Join-Path $src 'csc.exe'))) { throw 'csc.exe не найден в пакете Roslyn' }
        Copy-Item -Path (Join-Path $src '*') -Destination $roslyn -Recurse -Force
    } else { Write-Host 'Roslyn уже есть' }

    Write-Host ''
    Write-Host 'Готово. Теперь можно собрать Windows-версию:  .\windows\build.ps1'
}
finally {
    Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
}
