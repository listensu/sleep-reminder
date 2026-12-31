$ErrorActionPreference = "Stop"
& (Join-Path $PSScriptRoot "winui\launch.ps1")
exit $LASTEXITCODE
