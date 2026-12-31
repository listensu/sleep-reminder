# 共享核心

`src/SleepReminder.Core/` 为纯 .NET 11 类库，不引用 WinUI 或移动平台 SDK。

- `ReminderSchedule` 负责时间输入校验、下一次提醒、延后及过期判断。
- `ReminderEngine` 根据传入的时间处理启动、保存、单次暂停、到点、延后和响应。由平台层保存返回的新状态，并在有正式提醒时打开窗口。预览响应不改变状态。
- `ReminderSettings` 和 `ReminderResponse` 定义设置及响应记录。`ReminderPlan` 保留原就寝时间、延后截止时间及跳过标记。
- `JsonSettingsStore` 负责 JSON 读写。平台传入路径并调用 `LoadOrRecover`，原文件解析失败时先备份再恢复为暂停状态。读取或备份失败时禁止覆盖。

WinUI 项目通过项目引用使用核心库。

## 测试

在 `sleep-reminder` 目录执行

```powershell
./test.ps1
```

测试覆盖时间边界、跨年延后、重复启动后的调度、预览隔离、暂停与撤销、过期判断、旧数据兼容及异常文件恢复。
