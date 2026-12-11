# Builds the whole docs site the same way the deploy does (landing page, /api/ and /guide/)
# and serves it on one local address, so it matches https://docs.rentallexchange.com.
# Usage (from C:\Source\RentAll\RentAll.Api):  .\preview-docs.ps1   then open http://127.0.0.1:8000/
# Re-run after editing pages; for live reload while writing, use mkdocs serve on a single site instead.
param([int]$Port = 8000)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $env:TEMP 'rentall-docs-preview'

if (Test-Path $out) { Remove-Item $out -Recurse -Force }

Write-Host 'Building API reference...'
py -m mkdocs build -q -f "$root\docs\mkdocs.yml" -d "$out\api"
if ($LASTEXITCODE -ne 0) { throw 'API reference build failed.' }

Write-Host 'Building User Guide...'
py -m mkdocs build -q -f "$root\user-guide\mkdocs.yml" -d "$out\guide"
if ($LASTEXITCODE -ne 0) { throw 'User Guide build failed.' }

Set-Content -Path "$out\guide\index.html" -Value '<html><head><meta http-equiv="refresh" content="0;url=/guide/welcome/"></head></html>'
Copy-Item -Path "$root\docs-site\*" -Destination $out -Recurse -Force

Write-Host ''
Write-Host "Docs running at http://127.0.0.1:$Port/  (Ctrl+C to stop)"
py -m http.server $Port --bind 127.0.0.1 --directory $out
