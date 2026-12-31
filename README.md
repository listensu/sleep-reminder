# 早睡提醒

早睡提醒是一款 Windows x64 桌面应用。你可以设置每天的就寝提醒，手动记录实际就寝时间，并查看最近七晚的记录。

## 下载与启动

v0.5.0 提供便携版和安装版。[查看发布说明](https://github.com/listensu/sleep-reminder/releases/tag/v0.5.0)。

| 版本 | 下载 | 文件校验 |
| --- | --- | --- |
| 便携版 | [下载 ZIP](https://github.com/listensu/sleep-reminder/releases/download/v0.5.0/SleepReminder-0.5.0-Portable-win-x64.zip) | [SHA-256](https://github.com/listensu/sleep-reminder/releases/download/v0.5.0/SleepReminder-0.5.0-Portable-win-x64.zip.sha256) |
| 安装版 | [下载安装程序](https://github.com/listensu/sleep-reminder/releases/download/v0.5.0/SleepReminder-0.5.0-Setup-win-x64.exe) | [SHA-256](https://github.com/listensu/sleep-reminder/releases/download/v0.5.0/SleepReminder-0.5.0-Setup-win-x64.exe.sha256) |

程序未签名。打开程序时，Windows 可能显示 SmartScreen 或发布者提示。

### 便携版

1. 完整解压 ZIP。
2. 打开 `sleep-reminder` 文件夹。
3. 双击 `SleepReminder.WinUI.exe`。

便携版自带 .NET 11 运行时和 Windows App SDK 组件。请保留解压后的文件和目录结构。

### 安装版

双击安装程序，按向导完成安装。装好后，从开始菜单打开「早睡提醒」。

如果电脑缺少 .NET 11 运行时，安装器会在完成页提供下载选项。保留勾选并点击「完成」，然后在[微软 .NET 11 下载页](https://dotnet.microsoft.com/zh-cn/download/dotnet/11.0)选择 Windows x64 版的 **.NET Runtime 11**。装好运行时后，再打开早睡提醒。

## 设置提醒

1. 选择就寝时间的小时和分钟，开启「每日提醒」。
2. 如需单独设置周六和周日，勾选「周末使用不同的就寝时间」。
3. 点击「保存设置」。

提醒计划按就寝当天的日期计算。例如，周五晚上过了午夜，就使用周六的时间。

### 提醒方式

- 勾选「提前 30 分钟提醒一次」，可在就寝前收到预提醒。点击「知道了」后，正式提醒仍会按时发出。点击「今晚暂停」可跳过当晚的正式提醒。升级后会保留原就寝时间，预提醒默认关闭。
- 提醒默认使用置顶弹窗。勾选「使用 Windows 系统通知」并保存后，可直接在通知中选择「去休息」「延后 10 分钟」或「关闭」。系统通知不可用时，程序会改用弹窗。开启 Windows 勿扰后，通知可能只出现在通知中心。
- 取消勾选「播放提示音」可关闭声音。点击「测试提醒」可预览当前选中的提醒方式。测试操作仅作用于预览。正式提醒到点后会接替预览。

### 暂停、延后与补发

- 点击「今晚暂停」，可跳过当前已安排的提醒。到点前可点击「撤销暂停」。下一晚会自动恢复提醒。若要长期停用，关闭「每日提醒」并保存。
- 选择「延后 10 分钟」后，延后状态可跨午夜和重启保留。再次保存同样的就寝时间会保留延后和暂停状态。改动就寝时间或停用提醒后，程序会清除原安排。
- 如果退出期间错过正式提醒，请在原定提醒时间后的 30 分钟内重新打开程序。程序会询问一次是否补发。已错过的预提醒会跳过。

## 就寝记录

可从主窗口、托盘菜单或安装版的开始菜单打开「就寝记录」。

1. 选择「就寝计划日期」。
2. 选择「实际就寝日期」，填写实际时间。
3. 点击「保存就寝记录」。

跨午夜时，按原计划日期记录。例如，周五原计划 23:00 就寝，实际在周六 00:30 就寝。选择周五为计划日期，将实际日期设为「次日」，再填写 00:30。

- 最近七晚的列表显示计划时间、实际时间、提前或延后的分钟数，以及正式提醒的触发和响应次数。点击某一晚，可补填或修改。实际时间未填写时显示「—」。
- 点击「去休息」会记为一次提醒响应。实际就寝时间以手动填写为准。升级后，旧版的响应记录会保留。正式提醒的触发次数从 v0.5.0 开始统计。
- 可删除某晚填写的就寝时间。也可选择「清空所有记录…」，确认后清空当前的就寝记录、提醒触发记录和响应记录。提醒计划、启停、静音和字体设置会保留，已有备份仍可在原位置找到。

## 后台运行与本地数据

关闭主窗口后，程序继续在系统托盘运行。点击托盘图标或再次启动程序，可打开原窗口。要结束程序，请在主窗口或托盘菜单选择「退出程序」。

「登录 Windows 后在后台启动」默认关闭。勾选后立即生效，下次登录时程序会直接进入托盘。移动便携版文件夹后，先取消勾选再重新勾选，以更新启动路径。

设置和就寝记录保存在本机的 `%LOCALAPPDATA%\SleepReminder\settings.json`。文件格式异常时，程序会在同目录生成 `.bak` 备份，并暂停提醒。确认时间后，重新开启提醒并保存设置。

## 界面字体

推荐使用 **苹方简体**（PingFang SC）或 **MiSans**。选择「自动（优先苹方）」时，程序依次尝试苹方、MiSans、Noto Sans SC、微软雅黑 UI 和系统默认字体。

| 字体 | 下载 |
| --- | --- |
| 苹方简体 | [常规体 Regular](https://raw.githubusercontent.com/ZWolken/PingFang/92cad0e8cfce61ddae4a220739a250d95f22fb78/PingFangSC-Regular.otf) · [全部字重](https://github.com/ZWolken/PingFang/tree/92cad0e8cfce61ddae4a220739a250d95f22fb78) |
| MiSans | [小米官方下载与许可协议](https://hyperos.mi.com/font/zh/download/) |

苹方下载指向 [ZWolken 提供的第三方 Windows 转换版](https://github.com/ZWolken/PingFang)。简体字重的文件名以 `PingFangSC-` 开头。苹果将苹方列为[系统字体](https://developer.apple.com/fonts/system-fonts/?q=PingFang)。请在使用转换版前确认授权范围。以上字体需自行下载。

1. 下载所需字体。选用 MiSans 时，下载简体中文字体包。
2. 在 Windows 中右键点击字体文件，选择「安装」，然后重新打开早睡提醒。
3. 在「界面字体」中选择字体。主窗口和「测试提醒」会实时预览。点击「保存设置」后，正式提醒和下次启动都会使用所选字体。

未安装的字体会显示为灰色。标题栏字体由 Windows 控制。主窗口和提醒弹窗的标题栏会跟随系统的浅色或深色模式，两个窗口均支持逐显示器 DPI 缩放。

## 开发与打包

在 Windows 上安装 [.NET 11 SDK](https://dotnet.microsoft.com/zh-cn/download/dotnet/11.0)和 WinUI 开发工具。构建使用 `global.json` 指定的 SDK。

在项目根目录的 PowerShell 中运行测试、构建并生成便携版。

```powershell
./test.ps1
./winui/build.ps1
./tools/package.ps1 -Portable
```

生成安装版需要 Inno Setup 7。

```powershell
./winui/build-installer.ps1 -CompilerPath "<ISCC.exe 的绝对路径>"
```

[WinUI 构建说明](winui/README.md) · [共享核心说明](dotnet/README.md)

## 许可证

项目源码采用 [GNU 通用公共许可证第 3 版](LICENSE)，SPDX 标识为 `GPL-3.0-only`。第三方依赖和字体适用各自的许可证。
