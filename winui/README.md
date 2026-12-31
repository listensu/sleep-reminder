# WinUI 3 版本

应用使用 C#、XAML 和 Windows App SDK，面向 Windows x64，支持就寝提醒、延后及响应记录。便携版自带 .NET 11 运行时和 Windows App SDK 组件。安装版也附带 Windows App SDK 组件，首次运行需要系统已安装 .NET 11 x64 运行时。

## 构建

需要 .NET 11 SDK。构建脚本使用系统 SDK。如果仓库旁已有本地 SDK 和依赖缓存，脚本会自动加载。首次构建需要从 NuGet 还原依赖。

在本目录执行 `./build.ps1`，输出位于 `artifacts/win-x64/`。可加 `-OutputDirectory` 指定独立验证目录。发布脚本会补齐 XBF 和 PRI 资源。修改源码后需重新构建。构建后可双击输出目录里的 `SleepReminder.WinUI.exe`，也可运行 `../tools/package.ps1 -Portable` 生成可直接启动的便携 ZIP。

使用 `./build-installer.ps1 -CompilerPath "<ISCC.exe 的绝对路径>"` 可生成安装器，需 Inno Setup 7。脚本使用 `build.ps1 -ExternalDotNet` 生成安装版文件。安装完成时检测 .NET 11 Runtime x64，并在缺少时提供微软下载链接。

## 结构

- `SleepReminder.WinUI/` 包含 WinUI 应用及界面。
- `SleepReminder.WinUI/Services/` 包含 Windows 存储路径适配和启动日志。
- [共享核心](../dotnet/README.md) 包含调度、设置模型和 JSON 存储。
- 设置保存在 `%LOCALAPPDATA%\SleepReminder\settings.json`。自动化测试可在子进程中设置 `SLEEP_REMINDER_DATA_DIR` 为独立的绝对路径，隔离设置和日志。每个数据目录在当前会话只运行一个实例。

## 限制

程序运行期间才会提醒。关闭主窗口后会留在托盘，窗口和托盘菜单均提供明确的退出入口。登录启动默认关闭。系统通知为可选提醒方式，Windows 勿扰可能影响通知横幅的呈现。
