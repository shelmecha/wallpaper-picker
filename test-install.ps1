# Installs and removes the app for real. Meant for GitHub's throwaway machines, so it refuses to run elsewhere.
$ErrorActionPreference='Stop'
if(!$env:GITHUB_ACTIONS){throw 'This would uninstall your own copy. It only runs on GitHub.'}
Set-Location $PSScriptRoot
function Confirm-That($Ok,$What){if(!$Ok){throw "FAILED $What"};"PASS $What"}
$app="$env:LOCALAPPDATA\Programs\Wallpaper Picker"
$menu='HKCU:\Software\Classes\DesktopBackground\Shell'
$entry='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Wallpaper Picker'
.\install.ps1
Confirm-That (Test-Path "$app\WallpaperPicker.exe") 'app installed'
Confirm-That ((Test-Path "$app\ai\realesrgan-ncnn-vulkan.exe") -and (Test-Path "$app\ai\models\realesrgan-x4plus-anime.bin")) 'improving works without a download'
Confirm-That (!(Test-Path "$menu\Display")) 'right-click menu untouched by default'
.\install.ps1 -Library "C:\walls" -DesktopMenu
Confirm-That (Test-Path "$menu\.SpotlightNextImage\command") 'right-click entries added on request'
Confirm-That ([IO.File]::ReadAllText("$env:LOCALAPPDATA\Wallpaper Picker\library.txt") -eq "C:\walls") 'library folder saved'
Confirm-That ((Get-ItemProperty $entry).DisplayVersion -match '^\d+\.\d+\.\d+$') 'listed in Settings'
foreach($arguments in ' ','--sync'){
    $run=Start-Process "$app\WallpaperPicker.exe" $arguments -PassThru
    for($i=0;$i -lt 40 -and !$run.MainWindowHandle -and !$run.HasExited;$i++){Start-Sleep -Milliseconds 250;$run.Refresh()}
    Confirm-That (!$run.HasExited) "app stays open when started with '$arguments'"
    Stop-Process $run -Force
    Start-Sleep 1
}
cmd /c (Get-ItemProperty $entry).UninstallString
Confirm-That (!(Test-Path $app) -and !(Test-Path "$menu\Display") -and !(Test-Path "$menu\.SpotlightNextImage") -and !(Test-Path $entry) -and !(Test-Path HKCU:\Software\Classes\wallpaperpicker)) 'everything removed'
Confirm-That (Test-Path "$env:LOCALAPPDATA\Wallpaper Picker\library.txt") 'settings kept'
