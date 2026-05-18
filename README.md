# Windows WM

轻量级 Windows 窗口管理工具，通过全局快捷键隐藏/恢复指定窗口，支持远程桌面环境下的快捷键穿透。

## 功能

- **全局快捷键**：可自定义快捷键组合，随时切换目标窗口的显示状态
- **指定窗口**：支持按进程名、窗口标题、窗口类名匹配目标窗口
- **启动即隐藏**：程序启动后自动隐藏目标窗口
- **恢复前置**：窗口恢复显示时自动聚焦并置于最前
- **无界面后台运行**：无窗口、无系统托盘，纯后台进程
- **快捷方式控制**：编译后生成启动/重启/关闭快捷方式

## 编译

```bash
dotnet build
```

编译后输出目录自动生成 `启动.lnk`、`重启.lnk`、`关闭.lnk`。

## 配置

编辑 `config.json`：

```json
{
  "hotkey": {
    "key": "F12",
    "modifiers": ["Ctrl", "Alt"]
  },
  "targetWindow": {
    "matchBy": "processName",
    "value": "notepad.exe"
  }
}
```

| 配置项 | 说明 |
|-------|------|
| `key` | 主按键，如 `F12`、`A`、`1`、`Escape` |
| `modifiers` | 修饰键数组，可选 `Ctrl`、`Alt`、`Shift`、`Win` |
| `matchBy` | 匹配方式：`processName`（进程名）、`windowTitle`（窗口标题）、`windowClass`（窗口类名） |
| `value` | 匹配值 |

配置错误或文件缺失时，默认使用 `Ctrl+Alt+F12` + 当前前景窗口。

## 使用

1. 修改 `config.json` 设置目标窗口和快捷键
2. 运行 `Windows WM.exe` 或双击 `启动.lnk`
3. 按配置的快捷键切换窗口隐藏/显示
4. 双击 `关闭.lnk` 终止后台进程

## 技术要点

- 使用 `WH_KEYBOARD_LL` 低级键盘钩子实现全局快捷键，可在远程桌面客户端聚焦时工作
- 使用命名 Mutex 确保单实例运行
- 窗口隐藏状态通过句柄缓存，恢复时自动调用 `SetForegroundWindow` + `BringWindowToTop`
