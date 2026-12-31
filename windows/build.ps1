$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$target=Join-Path $root 'bin'
$compiler=Join-Path $root 'tools\roslyn\csc.exe'
if(!(Test-Path -LiteralPath $compiler)){$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'}
$wpf=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\WPF'
New-Item -ItemType Directory -Force -Path $target | Out-Null
$references=@(
  (Join-Path $wpf 'PresentationCore.dll'),
  (Join-Path $wpf 'PresentationFramework.dll'),
  (Join-Path $wpf 'WindowsBase.dll'),
  (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\System.Xaml.dll'),
  (Join-Path $root 'lib\NAudio.dll'),
  (Join-Path $root 'lib\TagLibSharp.dll')
)
$referenceArgs=$references | ForEach-Object { '/reference:'+$_ }
& $compiler /nologo /langversion:latest /codepage:65001 /target:winexe /platform:x64 /optimize+ "/win32icon:$root\star.ico" "/out:$target\Starlight Player.exe" @referenceArgs /reference:System.Web.Extensions.dll /reference:System.Net.Http.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Core.dll /reference:System.Xml.dll /reference:System.Xml.Linq.dll /reference:System.Security.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll "$root\Companions.cs" "$root\SoundTools.cs" "$root\Starlight.cs" "$root\ThemePalette.cs" "$root\Models.cs" "$root\CatalogModels.cs" "$root\Catalog.cs" "$root\YtDlp.cs" "$root\CoverLoader.cs" "$root\LyricsService.cs" "$root\TelegramBotService.cs" "$root\AccountStore.cs" "$root\MainViewModel.cs" "$root\MainViewModel.Features.cs" "$root\MainViewModel.Accounts.cs" "$root\MainViewModel.Import.cs" "$root\MainViewModel.Lyrics.cs"
if($LASTEXITCODE -ne 0){throw 'Build failed'}
New-Item -ItemType Directory -Force -Path (Join-Path $target 'lib') | Out-Null
Copy-Item "$root\lib\TagLibSharp.dll","$root\lib\TagLibSharp.xml" $target -Force
Copy-Item "$root\lib\yt-dlp*.exe" (Join-Path $target 'lib') -Force
foreach($old in @('yt-dlp.exe','yt-dlp-bootstrap.exe')){ $stale=Join-Path $target $old; if(Test-Path -LiteralPath $stale){Remove-Item -LiteralPath $stale -Force} }
Copy-Item "$root\fonts" $target -Recurse -Force
Copy-Item "$root\lib\ffmpeg.exe","$root\lib\ffmpeg-license.txt" (Join-Path $target 'lib') -Force
Copy-Item "$root\shark-controls.xaml","$root\companions.xaml","$root\blahaj.png","$root\studio.xaml","$root\lib\NAudio.dll","$root\lib\NAudio-license.txt" $target -Force
Copy-Item "$root\ui.xaml" $target -Force
Copy-Item "$root\star.ico" $target -Force
Get-Item "$target\Starlight Player.exe" | Select-Object FullName,Length
