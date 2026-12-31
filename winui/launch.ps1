$ErrorActionPreference = "Stop"
$release = Join-Path $PSScriptRoot "artifacts\win-x64"
$exe = Join-Path $release "SleepReminder.WinUI.exe"
try {
    if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) {
        & (Join-Path $PSScriptRoot "build.ps1")
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    foreach ($name in @("SleepReminder.WinUI.exe", "SleepReminder.WinUI.dll", "SleepReminder.Core.dll",
                        "coreclr.dll", "App.xbf", "MainWindow.xbf", "ReminderWindow.xbf", "JournalWindow.xbf", "SleepReminder.WinUI.pri")) {
        if (-not (Test-Path -LiteralPath (Join-Path $release $name) -PathType Leaf)) {
            throw "发布文件不完整，缺少 $name。请完整解压发布包，或运行 winui\build.ps1 重新构建。"
        }
    }

    Start-Process -FilePath $exe -WorkingDirectory $release
    exit 0
} catch {
    Write-Host $_.Exception.Message
    exit 1
}
