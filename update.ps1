$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'plugin\com.local.motty.sdPlugin'
$destination = Join-Path $env:APPDATA 'opendeck\plugins\com.local.motty.sdPlugin'
if (!(Test-Path (Join-Path $destination 'manifest.json'))) { throw 'Plugin is not installed; run install.ps1 first.' }
if (Get-Process -Name 'opendeck','MottyDeck' -ErrorAction SilentlyContinue) { throw 'Completely exit OpenDeck and the MottyDeck plugin before updating.' }
$files = @('MottyDeck.exe','MottyDeck.dll','MottyDeck.deps.json','MottyDeck.runtimeconfig.json','manifest.json','en.json','zh_CN.json','icons\motty.png','inspector\index.html')
foreach ($file in $files) {
    $from = Join-Path $source $file
    if (!(Test-Path $from)) { throw "Missing build file: $from" }
}
foreach ($file in $files) {
    Copy-Item -Force (Join-Path $source $file) (Join-Path $destination $file)
}
Write-Host "Updated: $destination"
Write-Host 'Start OpenDeck to load the updated plugin.'
