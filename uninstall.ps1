# Removes the app and brings the original entries back to the right-click menu.
# Wallpapers, import records and titles are kept.
$ErrorActionPreference='Stop'
$app=Join-Path $env:LOCALAPPDATA 'Programs\Wallpaper Picker'
$exe=Join-Path $app 'WallpaperPicker.exe'
Get-Process WallpaperPicker -ErrorAction SilentlyContinue | Where-Object Path -eq $exe | Stop-Process -Force
Get-Process realesrgan-ncnn-vulkan -ErrorAction SilentlyContinue | Where-Object Path -like "$app\*" | Stop-Process -Force
foreach($name in 'Display','.SpotlightNextImage'){
    $slot="HKCU:\Software\Classes\DesktopBackground\Shell\$name"
    if((Test-Path "$slot\command") -and (Get-Item "$slot\command").GetValue('') -in "`"$exe`"","`"$exe`" --sync"){Remove-Item $slot -Recurse}
}
$shell=New-Object -ComObject WScript.Shell
foreach($place in 'Programs','DesktopDirectory'){
    $file=Join-Path ([Environment]::GetFolderPath($place)) 'Wallpaper Picker.lnk'
    if((Test-Path -LiteralPath $file) -and $shell.CreateShortcut($file).TargetPath -eq $exe){Remove-Item -LiteralPath $file}
}
$link='HKCU:\Software\Classes\wallpaperpicker'
if((Test-Path "$link\shell\open\command") -and (Get-Item "$link\shell\open\command").GetValue('').StartsWith("`"$exe`"")){Remove-Item $link -Recurse}
$entry='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Wallpaper Picker'
if(Test-Path $entry){Remove-Item $entry -Recurse}
Set-Location $env:TEMP
Start-Sleep 1
if(Test-Path -LiteralPath $app){Remove-Item -LiteralPath $app -Recurse -Force}
