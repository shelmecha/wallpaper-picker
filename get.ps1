# Downloads the latest release, checks it, and installs it for the current account:
#   irm https://github.com/shelmecha/wallpaper-picker/releases/latest/download/get.ps1 | iex
& {
    $ErrorActionPreference='Stop'
    $ProgressPreference='SilentlyContinue'
    [Net.ServicePointManager]::SecurityProtocol=[Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $from='https://github.com/shelmecha/wallpaper-picker/releases/latest/download'
    $temp=Join-Path ([IO.Path]::GetTempPath()) ('wallpaper-picker-'+[guid]::NewGuid())
    New-Item $temp -ItemType Directory | Out-Null
    try{
        $zip=Join-Path $temp 'WallpaperPicker.zip'
        Invoke-WebRequest "$from/WallpaperPicker.zip" -OutFile $zip -UseBasicParsing
        Invoke-WebRequest "$from/WallpaperPicker.zip.sha256" -OutFile "$zip.sha256" -UseBasicParsing
        $expected=([IO.File]::ReadAllText("$zip.sha256") -split '\s')[0]
        $actual=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($zip))).Replace('-','')
        if($actual -ne $expected){throw 'The download is damaged. Please try again.'}
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [IO.Compression.ZipFile]::ExtractToDirectory($zip,"$temp\files")
        powershell -NoProfile -ExecutionPolicy Bypass -File "$temp\files\install.ps1" -Ask -Open
    }finally{Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue}
}
