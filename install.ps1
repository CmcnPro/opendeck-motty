$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'plugin\com.local.motty.sdPlugin'
$destination = Join-Path $env:APPDATA 'opendeck\plugins\com.local.motty.sdPlugin'
if (!(Test-Path (Join-Path $source 'MottyDeck.exe'))) { throw 'Build the plugin first with dotnet publish.' }
if (Test-Path $destination) { throw "Destination already exists: $destination. Back it up and remove it before installing." }
New-Item -ItemType Directory -Force -Path (Split-Path $destination) | Out-Null
Copy-Item -Recurse $source $destination
Write-Host "Installed: $destination"
Write-Host 'Completely exit and restart OpenDeck.'
