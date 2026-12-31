# 早睡提醒 v0.5.0 · Windows x64

从 [GitHub Releases](https://github.com/listensu/sleep-reminder/releases/latest) 下载 Windows x64 便携版 ZIP 或安装版 EXE。发布页提供 SHA-256 校验文件。程序未签名，Windows 可能显示发布者或 SmartScreen 提示。

## C# 桌面版

主窗口和提醒弹窗的标题栏跟随系统明暗主题。两个窗口均启用逐显示器 DPI 感知。

### 推荐字体与下载

**我们推荐使用苹方简体（PingFang SC）或 MiSans。** 保持“自动（优先苹方）”即可优先使用苹方，未安装时会切换到 MiSans。

| 字体 | 下载与来源 |
| --- | --- |
| 苹方简体（PingFang SC） | [下载常规体 Regular](https://raw.githubusercontent.com/ZWolken/PingFang/92cad0e8cfce61ddae4a220739a250d95f22fb78/PingFangSC-Regular.otf) · [查看全部字重](https://github.com/ZWolken/PingFang/tree/92cad0e8cfce61ddae4a220739a250d95f22fb78) |
| MiSans | [小米官方下载与许可协议](https://hyperos.mi.com/font/zh/download/)，请选择简体中文的 MiSans 字体包。 |

苹方链接指向 [ZWolken 的第三方 Windows 转换版](https://github.com/ZWolken/PingFang)，简体文件名以 `PingFangSC-` 开头。苹果将苹方列为[系统字体](https://developer.apple.com/fonts/system-fonts/?q=PingFang)。上述转换版的 Windows 使用授权尚未核实，使用前请确认许可范围。早睡提醒不附带字体文件。

在 Windows 中，右键点击字体文件，选择“安装”，然后关闭并重新打开早睡提醒。未安装的字体会标灰。如果两款推荐字体都不可用，自动模式会依次尝试 Noto Sans SC、微软雅黑 UI 和系统默认字体。

在“界面字体”中选择字体，主窗口和“测试提醒”会实时预览。点击“保存设置”后，正式提醒和下次启动都会使用这项选择。系统标题栏字体由 Windows 控制。

### 启动与使用

- **[便携版 ZIP](https://github.com/listensu/sleep-reminder/releases/download/v0.5.0/SleepReminder-0.5.0-Portable-win-x64.zip)**。完整解压 ZIP 后，打开 `sleep-reminder` 文件夹，双击 `SleepReminder.WinUI.exe`。便携版自带 .NET 11 运行时和 Windows App SDK 组件。请保留 EXE 同目录的 DLL 和资源文件。
- **安装版 EXE**。安装完成后，从开始菜单打开「早睡提醒」。如果电脑缺少 .NET 11 运行时，安装器会在完成页勾选微软下载选项。点击「完成」即可打开[微软 .NET 11 下载页](https://dotnet.microsoft.com/zh-cn/download/dotnet/11.0)。选择 **.NET Runtime 11 的 Windows x64 安装程序**，装好后再打开早睡提醒。

- 选择小时和分钟，开启每日提醒并保存。勾选“周末使用不同的就寝时间”可单独设置周六和周日。按就寝当天选择计划，周五晚上过 0 点后是周六。
- 可选在正式提醒前 30 分钟收到一次预提醒。点“知道了”保留正式提醒，点“今晚暂停”会跳过同一晚的正式提醒。也可关闭提示音。升级后沿用已有就寝时间，预提醒默认关闭。
- 关闭主窗口会收起到系统托盘。点托盘图标或再次打开软件，会唤回原窗口。主窗口和托盘菜单都有“退出程序”。
- “登录 Windows 后在后台启动”默认关闭。勾选后即时生效，下次登录时直接进入托盘。移动便携版目录后，可取消勾选再勾选，以更新启动路径。
- 默认用置顶弹窗提醒。勾选“使用 Windows 系统通知”并保存后，通知上也可以选择“去休息”“延后 10 分钟”和“关闭”。系统通知不可用时会改用弹窗。Windows 勿扰可能把提醒静默放入通知中心。
- “测试提醒”可预览当前选中的提醒方式。预览里的操作不会改变计划或写入记录。正式提醒到点时会接替预览。
- “今晚暂停”立即跳过当前已保存的那一次提醒，到点前可撤销，下一晚自动恢复。要长期停止，请关闭“每日提醒”并保存。
- 正式延后可以跨午夜和重启保留。重复保存同一计划会保留延后和暂停，更改时间或停用会清除旧安排。
- 退出期间错过的正式提醒，在 30 分钟内重新启动时只询问一次是否补发。预提醒过后重启时直接等正式提醒。如果同时错过两种提醒，只处理正式提醒。
- 设置及响应保存在 `%LOCALAPPDATA%\SleepReminder\settings.json`。检测到无效文件时会在同目录保留 `.bak`，并暂停提醒。确认时间后重新开启并保存。

### 就寝记录

- 从主窗口、系统托盘或安装版的开始菜单打开「就寝记录」。先选择计划日期，再填实际就寝时间。若 23:00 的计划拖到凌晨 00:30，选原计划日期，把实际就寝日期设为「次日」。
- 近七晚可查看计划时间、自报时间、提前或延后的分钟数，以及正式提醒的触发和响应次数。点击一晚可以补填或修改。旧版的响应记录会保留，触发次数从本版开始统计。未填的就寝时间显示为「—」。
- 点击「去休息」只记录提醒响应。实际就寝时间由你填写，记录只保存在本机。
- 可删除单晚自报，也可在确认后清空当前提醒、响应和就寝记录。提醒计划、启停、静音和字体等设置会保留。此前自行备份的记录和软件生成的 `.bak` 文件仍在各自的备份位置。

## 开发与打包

在 Windows 上安装 [`.NET 11 SDK`](https://dotnet.microsoft.com/zh-cn/download/dotnet/11.0) 和 WinUI 开发工具，然后在项目根目录执行下列 PowerShell 命令。构建和测试使用 `global.json` 指定的 SDK。生成安装包还需 Inno Setup 7。

```powershell
./test.ps1
./winui/build.ps1
./tools/package.ps1 -Portable
./winui/build-installer.ps1 -CompilerPath "<ISCC.exe 的绝对路径>"
```

相关资料见 [WinUI 说明](winui/README.md) 和 [共享核心](dotnet/README.md)。

## 许可证

本项目源代码采用 [GNU 通用公共许可证第 3 版](LICENSE)（SPDX：`GPL-3.0-only`）。第三方依赖和字体各自适用其许可证。
