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
Confirm-That (!(Test-Path "$menu\Display")) 'right-click menu untouched by default'
.\install.ps1 -Library "$env:TEMP\walls" -DesktopMenu
Confirm-That (Test-Path "$menu\.SpotlightNextImage\command") 'right-click entries added on request'
Confirm-That ([IO.File]::ReadAllText("$env:LOCALAPPDATA\Wallpaper Picker\library.txt") -eq "$env:TEMP\walls") 'library folder saved'
Confirm-That ((Get-ItemProperty $entry).DisplayVersion -match '^\d+\.\d+\.\d+$') 'listed in Settings'
cmd /c (Get-ItemProperty $entry).UninstallString
Confirm-That (!(Test-Path $app) -and !(Test-Path "$menu\Display") -and !(Test-Path "$menu\.SpotlightNextImage") -and !(Test-Path $entry)) 'everything removed'
Confirm-That (Test-Path "$env:LOCALAPPDATA\Wallpaper Picker\library.txt") 'settings kept'
