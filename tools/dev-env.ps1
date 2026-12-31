# Optional workspace-only SDK. A normal system SDK works on other machines.
$toolRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\..\.sleep-build"))
$localSdk = Join-Path $toolRoot "sdk"
if (Test-Path -LiteralPath (Join-Path $localSdk "dotnet.exe")) {
    $env:DOTNET_ROOT = $localSdk
    if (($env:Path -split ";") -notcontains $localSdk) { $env:Path = "$localSdk;$env:Path" }
    $env:DOTNET_CLI_HOME = Join-Path $toolRoot "home"
    $env:NUGET_PACKAGES = Join-Path $toolRoot "packages"
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
}
