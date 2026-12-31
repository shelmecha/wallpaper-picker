param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$proc=Get-Process -Id $PID
$proc.PriorityClass='BelowNormal'
$cores=[Math]::Min(62,[Math]::Max(1,[Math]::Floor([Environment]::ProcessorCount/2)))
$proc.ProcessorAffinity=[IntPtr][long]([Math]::Pow(2,$cores)-1)
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
New-Item bin -ItemType Directory -Force | Out-Null
# Fonts travel inside the exe, where WPF finds them as pack://application:,,,/fonts/.
$fonts=Join-Path $PSScriptRoot 'bin\fonts.resources'
$writer=New-Object System.Resources.ResourceWriter $fonts
foreach($font in Get-ChildItem fonts\*.ttf){$writer.AddResource('fonts/'+$font.Name.ToLowerInvariant(),(New-Object IO.MemoryStream (,[IO.File]::ReadAllBytes($font.FullName))))}
$writer.Close()
$opts=@('/nologo','/codepage:65001','/win32icon:picker.ico','/resource:Picker.xaml','/resource:picker.ico','/r:System.Web.Extensions.dll','/r:System.Xaml.dll',"/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\PresentationFramework.dll",'Library.cs','Picker.cs','Improve.cs','Sync.cs','Version.cs')
if($Test){
    & "$fx\csc.exe" /target:exe /out:bin\Checks.exe /main:Checks "/resource:$fonts,Checks.g.resources" @opts Checks.cs
    if($LASTEXITCODE){throw 'Build failed'}
    & .\bin\Checks.exe
    if($LASTEXITCODE){throw 'Checks failed'}
    return
}
& "$fx\csc.exe" /target:winexe /out:bin\WallpaperPicker.exe "/resource:$fonts,WallpaperPicker.g.resources" @opts
if($LASTEXITCODE){throw 'Build failed'}
& .\get-ai.ps1
