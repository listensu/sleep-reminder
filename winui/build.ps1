param(
    [string]$OutputDirectory,
    [switch]$ExternalDotNet
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "..\tools\dev-env.ps1")
$project = Join-Path $PSScriptRoot "SleepReminder.WinUI\SleepReminder.WinUI.csproj"
$releaseType = if ($ExternalDotNet) { "win-x64-installer" } else { "win-x64" }
$output = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) }
          else { Join-Path (Join-Path $PSScriptRoot "artifacts") $releaseType }
$selfContained = if ($ExternalDotNet) { "false" } else { "true" }

# Publishing into a previous output directory does not remove its obsolete files.
if ((Get-ChildItem -LiteralPath $output -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object Name -Match '^(onnxruntime.*|directml|microsoft\.windows\.ai\..*)\.dll$') -or
    ($ExternalDotNet -and (Test-Path -LiteralPath (Join-Path $output "coreclr.dll")))) {
    throw "The output directory contains files from another publish. Choose a clean -OutputDirectory."
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "Install the .NET 11 SDK and WinUI development tools first."
}
$sdks = & dotnet --list-sdks
if (-not $sdks) {
    throw "No .NET SDK found. Install the .NET 11 SDK and Visual Studio WinUI application development tools."
}
Push-Location $PSScriptRoot
try {
    & dotnet publish $project -c Release -r win-x64 --self-contained $selfContained -p:Platform=x64 -o $output
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }
    # The self-contained host merges the app manifest with WinUI registrations.
    $hostBytes = [IO.File]::ReadAllBytes((Join-Path $output "SleepReminder.WinUI.exe"))
    $hostText = [Text.Encoding]::UTF8.GetString($hostBytes)
    if ($hostText -notmatch '<dpiAwareness\b[^>]*>\s*PerMonitorV2\b') {
        throw "Published executable is missing its PerMonitorV2 manifest."
    }
    # Unpackaged publishing may omit the application's compiled XAML resources.
    $buildOutput = Join-Path $PSScriptRoot "SleepReminder.WinUI\bin\x64\Release\net11.0-windows10.0.19041.0\win-x64"
    foreach ($name in @("App.xbf", "MainWindow.xbf", "ReminderWindow.xbf", "JournalWindow.xbf", "SleepReminder.WinUI.pri")) {
        $source = Join-Path $buildOutput $name
        if (-not (Test-Path -LiteralPath $source)) { throw "Missing compiled resource: $source" }
        Copy-Item -LiteralPath $source -Destination (Join-Path $output $name) -Force
    }
    $depsPath = Join-Path $output "SleepReminder.WinUI.deps.json"
    if ((Get-Content -LiteralPath $depsPath -Raw) -match 'Microsoft\.WindowsAppSDK\.(AI|ML|Search|Widgets)/|ONNXRuntime|DirectML\.dll') {
        throw "The publish still references an unused Windows App SDK component."
    }
    $hasDotNetRuntime = Test-Path -LiteralPath (Join-Path $output "coreclr.dll")
    if ($hasDotNetRuntime -eq [bool]$ExternalDotNet) {
        throw "The publish does not match the requested .NET runtime mode."
    }
} finally {
    Pop-Location
}
