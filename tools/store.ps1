# Baut das Paket für den Chrome Web Store und Microsoft Edge Add-ons.
#   .\tools\store.ps1            → store\workbench-erweiterung-<version>.zip
# Unterschied zur eingebauten Erweiterung: ohne "key" (die Stores vergeben eine eigene ID) und mit fester Versionsnummer.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$prog = Get-Content (Join-Path $root 'src\Program.cs') -Raw
$version = [regex]::Match($prog, 'Version = "([0-9.]+)"').Groups[1].Value
if (-not $version) { throw 'Version nicht gefunden' }
$pngs = Join-Path $root 'bin\browser'
if (-not (Test-Path (Join-Path $pngs 'icon128.png'))) { throw 'Erst .\build.ps1 laufen lassen (Symbole fehlen)' }

$tmp = Join-Path $env:TEMP ('wb-store-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $tmp | Out-Null
$m = [IO.File]::ReadAllText((Join-Path $root 'browser\manifest.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$m.version = $version
$m.PSObject.Properties.Remove('key')
$m | Add-Member -NotePropertyName homepage_url -NotePropertyValue 'https://github.com/Baougam/workbench' -Force
[IO.File]::WriteAllText((Join-Path $tmp 'manifest.json'), ($m | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding $false))
Copy-Item (Join-Path $root 'browser\background.js') $tmp
Copy-Item (Join-Path $pngs '*.png') $tmp

$ziel = Join-Path $root 'store'
New-Item -ItemType Directory -Force $ziel | Out-Null
$zip = Join-Path $ziel "workbench-erweiterung-$version.zip"
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive -Path (Join-Path $tmp '*') -DestinationPath $zip
Remove-Item $tmp -Recurse -Force
Write-Host "Fertig: $zip"
