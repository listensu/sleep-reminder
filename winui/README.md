# WinUI 桌面应用

桌面应用使用 C#、XAML 和 Windows App SDK，目标平台为 Windows x64。

## 开发环境

安装 .NET 11 SDK 和 WinUI 开发工具。首次构建时，NuGet 会还原项目依赖。如果仓库旁已有本地 SDK 和依赖缓存，构建脚本会自动使用它们。其他环境使用系统 SDK。

## 构建与运行

### 便携版

在 `winui` 目录运行以下命令。

```powershell
./build.ps1
```

发布文件位于 `artifacts/win-x64/`。可以用 `-OutputDirectory` 指定其他输出目录。构建脚本会补齐 XBF 和 PRI 资源。修改源码后，请重新构建。

要测试构建结果，双击输出目录中的 `SleepReminder.WinUI.exe`。要生成可分发的便携 ZIP，运行以下命令。

```powershell
../tools/package.ps1 -Portable
```

便携版自带 .NET 11 运行时和 Windows App SDK 组件。

### 安装版

安装 Inno Setup 7。在 `winui` 目录运行以下命令。

```powershell
./build-installer.ps1 -CompilerPath "<ISCC.exe 的绝对路径>"
```

脚本使用 `build.ps1 -ExternalDotNet` 生成安装版程序文件。安装版附带 Windows App SDK 组件。运行安装版需要 .NET 11 x64 运行时。如果缺少该运行时，安装器会在完成页提供微软下载选项。

## 项目结构

- `SleepReminder.WinUI/` 包含 WinUI 应用及界面。
- `SleepReminder.WinUI/Services/` 包含 Windows 平台适配，例如存储路径、托盘和启动日志。
- [共享核心](../dotnet/README.md)提供提醒调度、设置模型和 JSON 存储。

## 本地数据与后台运行

设置默认保存在 `%LOCALAPPDATA%\SleepReminder\settings.json`。运行自动化测试时，可在子进程中把 `SLEEP_REMINDER_DATA_DIR` 设为独立的绝对路径，以隔离设置和日志。每个数据目录在同一 Windows 会话内只运行一个实例。

程序运行期间才会发出提醒。关闭主窗口后，程序会继续在系统托盘运行。主窗口和托盘菜单都提供「退出程序」入口。

登录启动默认关闭。系统通知可在设置中开启。Windows 勿扰模式可能影响通知横幅的显示。
