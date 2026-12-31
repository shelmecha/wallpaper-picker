# Puts the picture-improving program in bin\ai, where the app looks for it. build.ps1 runs this.
# It is the official Real-ESRGAN release, checked against a fixed fingerprint. Only the four files the app uses are kept.
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$ai=Join-Path $PSScriptRoot 'bin\ai'
$files='realesrgan-ncnn-vulkan.exe','vcomp140.dll','models/realesrgan-x4plus-anime.bin','models/realesrgan-x4plus-anime.param'
if(!($files | Where-Object {!(Test-Path -LiteralPath (Join-Path $ai $_))})){return}
$from='https://github.com/xinntao/Real-ESRGAN/releases/download/v0.2.5.0/realesrgan-ncnn-vulkan-20220424-windows.zip'
$expected='ABC02804E17982A3BE33675E4D471E91EA374E65B70167ABC09E31ACB412802D'
$zip=Join-Path $PSScriptRoot 'bin\ai.zip'
[Net.ServicePointManager]::SecurityProtocol=[Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
'Downloading the picture-improving program (45 MB, first build only)'
Invoke-WebRequest $from -OutFile $zip -UseBasicParsing
$actual=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($zip))).Replace('-','')
if($actual -ne $expected){Remove-Item -LiteralPath $zip; throw 'The picture-improving program is not the expected file, so it was not used.'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
New-Item (Join-Path $ai 'models') -ItemType Directory -Force | Out-Null
$archive=[IO.Compression.ZipFile]::OpenRead($zip)
try{
    foreach($file in $files){
        $entry=$archive.Entries | Where-Object {$_.FullName.Replace('\','/') -eq $file}
        if(!$entry){throw "Missing from the download: $file"}
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,(Join-Path $ai $file),$true)
    }
}finally{$archive.Dispose()}
Remove-Item -LiteralPath $zip
