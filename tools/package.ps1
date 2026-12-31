param(
    [string]$Destination,
    [switch]$Portable
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot "..")).Path
$release = Join-Path $root "winui/artifacts/win-x64"
$destinationPath = if ($Destination) {
    $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
} elseif ($Portable) {
    $projectPath = Join-Path $root "winui/SleepReminder.WinUI/SleepReminder.WinUI.csproj"
    $project = [xml](Get-Content -LiteralPath $projectPath -Raw)
    $version = $project.Project.PropertyGroup.Version
    Join-Path (Split-Path -Parent $root) "SleepReminder-$version-Portable-win-x64.zip"
} else {
    Join-Path (Split-Path -Parent $root) "sleep-reminder-handoff.zip"
}
if ($destinationPath.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Choose a ZIP path outside the project directory."
}
foreach ($name in @("SleepReminder.WinUI.exe", "SleepReminder.WinUI.dll", "SleepReminder.Core.dll",
                    "coreclr.dll", "App.xbf", "MainWindow.xbf", "ReminderWindow.xbf", "JournalWindow.xbf", "SleepReminder.WinUI.pri")) {
    if (-not (Test-Path -LiteralPath (Join-Path $release $name) -PathType Leaf)) {
        throw "Missing publish file: $name. Run winui/build.ps1 first."
    }
}

$packageFiles = @(
    Get-Item -LiteralPath (Join-Path $root "README.md")
    $license = Join-Path $root "LICENSE"
    if (Test-Path -LiteralPath $license -PathType Leaf) { Get-Item -LiteralPath $license }
    if (-not $Portable) {
        Get-Item -LiteralPath (Join-Path $root ".gitignore"), (Join-Path $root "global.json")
        Get-ChildItem -LiteralPath $root -File | Where-Object { $_.Extension -in ".ps1", ".bat" }
        Get-ChildItem -LiteralPath $PSScriptRoot -File -Filter "*.ps1"
        Get-ChildItem -LiteralPath (Join-Path $root "winui") -File -Force
        $sourceFolders = @((Join-Path $root "dotnet"), (Join-Path $root "winui/SleepReminder.WinUI"))
        Get-ChildItem -LiteralPath $sourceFolders -Recurse -File -Force | Where-Object {
            $relative = $_.FullName.Substring($root.Length + 1).Replace([IO.Path]::DirectorySeparatorChar, [char]'/')
            $relative -notmatch '/(bin|obj)/'
        }
    }
    Get-ChildItem -LiteralPath $release -Recurse -File
)
$releasePrefix = $release + [IO.Path]::DirectorySeparatorChar
$temp = "$destinationPath.$([Guid]::NewGuid().ToString('N')).tmp"
try {
    $archive = [IO.Compression.ZipFile]::Open($temp, [IO.Compression.ZipArchiveMode]::Create, [Text.Encoding]::UTF8)
    try {
        foreach ($file in ($packageFiles | Sort-Object FullName)) {
            $relativeRoot = $root
            if ($Portable -and $file.FullName.StartsWith($releasePrefix, [StringComparison]::OrdinalIgnoreCase)) {
                $relativeRoot = $release
            }
            $relative = $file.FullName.Substring($relativeRoot.Length + 1).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive, $file.FullName, "sleep-reminder/$relative", [IO.Compression.CompressionLevel]::Optimal)
        }
    } finally {
        $archive.Dispose()
    }
    if ([IO.File]::Exists($destinationPath)) {
        [IO.File]::Replace($temp, $destinationPath, [System.Management.Automation.Language.NullString]::Value)
    } else {
        [IO.File]::Move($temp, $destinationPath)
    }
} finally {
    [IO.File]::Delete($temp)
}
Get-Item -LiteralPath $destinationPath
