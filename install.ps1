# Installs for the current account. No administrator rights needed.
#   -Library      where pictures are kept (default: Pictures\Wallpapers). Remembered between installs.
#   -DesktopMenu  adds two desktop right-click entries. Replaces "Display settings" in that menu.
param([string]$Library,[switch]$DesktopMenu)
$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot 'bin\WallpaperPicker.exe'
$app=Join-Path $env:LOCALAPPDATA 'Programs\Wallpaper Picker'
$exe=Join-Path $app 'WallpaperPicker.exe'
if(!(Test-Path -LiteralPath $bin)){throw 'Run build.ps1 first.'}

# Check everything before changing anything.
if($Library){
    if($Library -notmatch '^([A-Za-z]:\\|\\\\[^\\]+\\[^\\]+\\)[^\\]'){throw 'Use a full folder path for -Library, such as D:\Wallpapers.'}
    $Library=[IO.Path]::GetFullPath($Library).TrimEnd('\')
    if(!(Test-Path -LiteralPath ([IO.Path]::GetPathRoot($Library)))){throw "The drive for $Library is not available."}
}
$slots='HKCU:\Software\Classes\DesktopBackground\Shell'
if($DesktopMenu){
    foreach($name in 'Display','.SpotlightNextImage'){
        if(!(Test-Path "$slots\$name")){continue}
        $command=if(Test-Path "$slots\$name\command"){(Get-Item "$slots\$name\command").GetValue('')}
        if($command -notin "`"$exe`"","`"$exe`" --sync"){throw "This right-click entry has already been customized: $slots\$name"}
    }
}
$shell=New-Object -ComObject WScript.Shell
$start=Join-Path ([Environment]::GetFolderPath('Programs')) 'Wallpaper Picker.lnk'
$desktop=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Wallpaper Picker.lnk'
foreach($file in $start,$desktop){
    if((Test-Path -LiteralPath $file) -and $shell.CreateShortcut($file).TargetPath -notin $exe,$bin){throw "Existing shortcut belongs to another app: $file"}
}

Get-Process WallpaperPicker -ErrorAction SilentlyContinue | Where-Object Path -in $exe,$bin | Stop-Process -Force
New-Item $app -ItemType Directory -Force | Out-Null
for($try=1;;$try++){
    try{Copy-Item -LiteralPath $bin,(Join-Path $PSScriptRoot 'picker.ico') -Destination $app -Force;break}
    catch{if($try -ge 10){throw};Start-Sleep -Milliseconds 500}
}

if($Library){
    $data=Join-Path $env:LOCALAPPDATA 'Wallpaper Picker'
    New-Item $Library,$data -ItemType Directory -Force | Out-Null
    [IO.File]::WriteAllText((Join-Path $data 'library.txt'),$Library)
}

# Start always gets a shortcut. A desktop one is only updated if it exists. Nothing runs at sign-in.
$targets=@($start)
if(Test-Path -LiteralPath $desktop){$targets+=$desktop}
foreach($file in $targets){
    $link=$shell.CreateShortcut($file)
    $link.TargetPath=$exe; $link.Arguments=''; $link.WorkingDirectory=$app; $link.IconLocation="$exe,0"
    $link.Save()
}

# Windows 11 only shows its own entries beside Personalize. These account-level overrides
# reuse two of its slots: Display settings and Spotlight's next picture. The machine-wide originals are untouched.
function Set-MenuEntry($Name,$Text,$Command,$Blank){
    $slot="$slots\$Name"
    New-Item "$slot\command" -Force | Out-Null
    Set-ItemProperty $slot '(default)' $Text
    Set-ItemProperty $slot Icon (Join-Path $app 'picker.ico')
    Set-ItemProperty $slot Position 'Bottom'
    # An empty value hides the machine-wide one, which would otherwise win.
    foreach($value in $Blank){Set-ItemProperty $slot $value ''}
    Set-ItemProperty "$slot\command" '(default)' $Command
    Set-ItemProperty "$slot\command" DelegateExecute ''
}
if($DesktopMenu){
    Set-MenuEntry 'Display' 'Change wallpaper' "`"$exe`"" @('SettingsUri')
    Set-MenuEntry '.SpotlightNextImage' 'Sync new wallpaper downloads' "`"$exe`" --sync" @('ExplorerCommandHandler','CommandStateSync')
}
"Installed in $app"
