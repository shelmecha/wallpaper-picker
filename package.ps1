# Builds the files attached to a GitHub release, in the dist folder.
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& .\build.ps1
$version=(Get-Item bin\WallpaperPicker.exe).VersionInfo.ProductVersion
if(Test-Path dist){Remove-Item dist -Recurse -Force}
New-Item dist\files\bin -ItemType Directory -Force | Out-Null
Copy-Item Install.cmd,install.ps1,uninstall.ps1,picker.ico,LICENSE,THIRD-PARTY.txt dist\files
Copy-Item bin\WallpaperPicker.exe,bin\ai dist\files\bin -Recurse
Compress-Archive dist\files\* dist\WallpaperPicker.zip
$hash=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes("$PSScriptRoot\dist\WallpaperPicker.zip"))).Replace('-','')
[IO.File]::WriteAllText("$PSScriptRoot\dist\WallpaperPicker.zip.sha256","$hash  WallpaperPicker.zip`n")
Copy-Item get.ps1 dist
Compress-Archive extension\* dist\BrowserExtension.zip
"Packaged $version"
