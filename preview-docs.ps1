# Builds the whole docs site the same way the deploy does (landing page, /api/ and /guide/)
# and serves it at /docs on one local address, like https://api.rentallexchange.com/docs/.
# Usage (from C:\Source\RentAll\RentAll.Api):  .\preview-docs.ps1   then open http://127.0.0.1:8000/docs/
# Re-run after editing pages; for live reload while writing, use mkdocs serve on a single site instead.
param([int]$Port = 8000)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $env:TEMP 'rentall-docs-preview'

if (Test-Path $out) { Remove-Item $out -Recurse -Force }

Write-Host 'Building API reference...'
py -m mkdocs build -q -f "$root\docs\mkdocs.yml" -d "$out\docs\api"
if ($LASTEXITCODE -ne 0) { throw 'API reference build failed.' }

Write-Host 'Building User Guide...'
py -m mkdocs build -q -f "$root\user-guide\mkdocs.yml" -d "$out\docs\guide"
if ($LASTEXITCODE -ne 0) { throw 'User Guide build failed.' }

Set-Content -Path "$out\docs\guide\index.html" -Value '<html><head><meta http-equiv="refresh" content="0;url=welcome/"></head></html>'
Copy-Item -Path "$root\docs-site\*" -Destination "$out\docs" -Recurse -Force

Write-Host ''
Write-Host "Docs running at http://127.0.0.1:$Port/docs/  (Ctrl+C to stop; no login locally, every page shown)"
py -m http.server $Port --bind 127.0.0.1 --directory $out
