# 共享核心

[`SleepReminder.Core`](src/SleepReminder.Core/) 是一份独立的 .NET 11 类库，供 WinUI 项目引用。

## 主要模块

| 模块 | 职责 |
| --- | --- |
| `ReminderSchedule` | 校验时间输入，计算下一次提醒和延后时间，并判断提醒是否过期。 |
| `ReminderEngine` | 根据传入的时间处理启动、保存设置、单次暂停、到点、延后和响应。 |
| `ReminderSettings`、`ReminderResponse` | 定义用户设置和提醒响应记录。 |
| `ReminderPlan` | 保存原就寝时间、延后截止时间和跳过标记。 |
| `BedtimeJournal` | 记录正式提醒的触发和手动填写的就寝时间，并汇总最近七晚的数据。 |
| `JsonSettingsStore` | 读写 JSON 设置，并处理格式异常的设置文件。 |

平台层负责保存引擎返回的状态，并在收到正式提醒事件时显示提醒。预览操作只用于测试界面和提醒方式。

使用 `JsonSettingsStore` 时，平台层传入设置文件路径，再调用 `LoadOrRecover`。文件解析失败时，存储层先备份原文件，再保存暂停提醒的默认设置。读取或备份失败时，应用会禁止覆盖原文件。

## 运行测试

在项目根目录运行以下命令。

```powershell
./test.ps1
```

现有测试覆盖时间边界、跨年延后、重启后的调度、预览隔离、暂停与撤销、过期判断、就寝记录、旧数据兼容和异常文件恢复。
