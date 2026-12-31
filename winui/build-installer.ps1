param(
    [string]$CompilerPath,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot "artifacts"),
    [string]$PayloadDirectory = (Join-Path $PSScriptRoot "artifacts\win-x64-installer")
)

$ErrorActionPreference = "Stop"
if (-not $CompilerPath) {
    $compiler = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if (-not $compiler) {
        throw "Inno Setup compiler not found. Pass -CompilerPath with the full ISCC.exe path."
    }
    $CompilerPath = $compiler.Source
}
$compilerExe = (Resolve-Path -LiteralPath $CompilerPath).Path
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$payload = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($PayloadDirectory)
$project = [xml](Get-Content -LiteralPath (Join-Path $PSScriptRoot "SleepReminder.WinUI\SleepReminder.WinUI.csproj") -Raw)
$version = $project.Project.PropertyGroup.Version

& (Join-Path $PSScriptRoot "build.ps1") -ExternalDotNet -OutputDirectory $payload
$runtimePath = Join-Path $payload "SleepReminder.WinUI.runtimeconfig.json"
$runtime = (Get-Content -LiteralPath $runtimePath -Raw | ConvertFrom-Json).runtimeOptions.framework
if ($runtime.name -ne "Microsoft.NETCore.App" -or $runtime.version -ne "11.0.0") {
    throw "Update the installer's runtime check and download link to match the app runtime."
}

& $compilerExe "/DAppVersion=$version" "/DPayloadDir=$payload" "/O$output" (Join-Path $PSScriptRoot "SleepReminder.iss")
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE." }
