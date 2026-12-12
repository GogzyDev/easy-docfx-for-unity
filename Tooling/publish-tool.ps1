# Builds EasyDocFX.Tool into the package's Tools~ folder, where the editor looks for it.
# Extra arguments go to "dotnet publish", e.g. ./publish-tool.ps1 -c Debug
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root 'Packages/com.gogzydev.easy-docfx/Tools~'

if (Test-Path $output) { Remove-Item $output -Recurse -Force }
dotnet publish (Join-Path $root 'Tooling/EasyDocFX.Tool/EasyDocFX.Tool.csproj') -c Release --no-self-contained -o $output @args
exit $LASTEXITCODE
