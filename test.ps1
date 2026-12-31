$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "tools\dev-env.ps1")

Push-Location -LiteralPath $PSScriptRoot
try {
    & dotnet test "dotnet\tests\SleepReminder.Core.Tests\SleepReminder.Core.Tests.csproj" -c Release
    exit $LASTEXITCODE
} finally {
    Pop-Location
}
