# Windows WM

轻量级 Windows 窗口管理工具，通过全局快捷键隐藏/恢复指定窗口。

## 功能

- **全局快捷键**：自定义快捷键切换目标窗口隐藏/显示
- **指定窗口**：支持按进程名、窗口标题、窗口类名匹配
- **启动即隐藏**：程序启动后自动隐藏目标窗口
- **恢复最前**：窗口恢复时自动获取焦点并置顶
- **锁屏隐藏**：系统锁定时自动隐藏目标窗口
- **失焦隐藏**（可选）：窗口失去焦点后自动隐藏
- **超时关闭**（可选）：窗口隐藏超过设定时间后自动关闭
- **无界面运行**：无窗口、无托盘图标，纯后台进程

## 编译

```bash
dotnet build                    # Debug 构建
dotnet build -c Release          # Release 构建
```

输出目录：`bin/Release/net8.0-windows/`

## 使用

### 1. 配置

编辑 `%APPDATA%\WindowsWM\config.json`：

```json
{
  "hotkey": {
    "key": "F12",
    "modifiers": ["Ctrl", "Alt"]
  },
  "targetWindow": {
    "matchBy": "processName",
    "value": "notepad.exe"
  },
  "autoHideOnFocusLost": false,
  "autoCloseAfterMinutes": 0
}
```

| 配置项 | 说明 | 默认值 |
|--------|------|--------|
| `hotkey.key` | 主按键，如 `F12`、`A`、`Escape` | `"F12"` |
| `hotkey.modifiers` | 修饰键数组，可选 `Ctrl`、`Alt`、`Shift`、`Win` | `["Ctrl", "Alt"]` |
| `targetWindow.matchBy` | 匹配方式：`processName`、`windowTitle`、`windowClass` | `"processName"` |
| `targetWindow.value` | 匹配值 | `""` |
| `autoHideOnFocusLost` | 窗口失焦后自动隐藏 | `false` |
| `autoCloseAfterMinutes` | 隐藏 N 分钟后自动关闭（0=关闭此功能） | `0` |

### 2. 运行

```bash
./Windows\ WM.exe                          # 直接运行
./Windows\ WM.exe --action start           # 启动服务
./Windows\ WM.exe --action stop            # 停止服务
./Windows\ WM.exe --action restart         # 重启服务
```

### 3. 使用流程

1. 修改 `config.json` 设置目标窗口和快捷键
2. 运行程序
3. 按快捷键切换目标窗口的隐藏/显示状态

## 配置示例

### 基本用法：Ctrl+Alt+Q 隐藏/显示计算器

```json
{
  "hotkey": { "key": "Q", "modifiers": ["Ctrl", "Alt"] },
  "targetWindow": { "matchBy": "processName", "value": "calc.exe" }
}
```

### 失焦自动隐藏

```json
{
  "hotkey": { "key": "F12", "modifiers": ["Ctrl", "Alt"] },
  "targetWindow": { "matchBy": "windowTitle", "value": "Chrome" },
  "autoHideOnFocusLost": true
}
```

### 隐藏 5 分钟后自动关闭

```json
{
  "hotkey": { "key": "F12", "modifiers": ["Ctrl", "Alt"] },
  "targetWindow": { "matchBy": "processName", "value": "notepad.exe" },
  "autoCloseAfterMinutes": 5
}
```

## 技术

- **.NET 8.0** (Windows)
- **Raw Input API**：全局键盘捕获
- **Win32 P/Invoke**：窗口操作
- **命名 Mutex**：单实例保证

## 配置路径

配置文件存储在 `%APPDATA%\WindowsWM\config.json`，重新编译不会丢失用户配置。首次启动时会自动从旧位置（可执行文件同目录）迁移。
