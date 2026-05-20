# Windows WM

轻量级 Windows 窗口管理工具，通过全局快捷键隐藏/恢复指定窗口。

## 功能

- **全局快捷键**：自定义快捷键切换目标窗口隐藏/显示
- **指定窗口**：支持按进程名、窗口标题、窗口类名匹配
- **启动即隐藏**：程序启动后自动隐藏目标窗口
- **恢复最前**：窗口恢复时自动获取焦点并置顶
- **自动全屏**：窗口从隐藏状态恢复时，若未处于全屏则自动触发全屏
- **锁屏隐藏**：系统锁定时自动隐藏目标窗口
- **最小化隐藏**：目标窗口被最小化时自动隐藏
- **退出全屏隐藏**：目标窗口退出全屏时自动隐藏
- **超时关闭**（可选）：窗口隐藏超过设定时间后自动关闭
- **开机自启**（可选）：通过注册表设置开机自动运行
- **无界面运行**：无窗口、无托盘图标，纯后台进程

## 编译

```bash
dotnet build                    # Debug 构建
dotnet build -c Release          # Release 构建
```

输出目录：`output/`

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
  "autoCloseAfterMinutes": 0,
  "autoStartOnBoot": false,
  "autoFullscreenOnShow": true,
  "autoHideOnFullscreenExit": true
}
```

| 配置项 | 说明 | 默认值 |
|--------|------|--------|
| `hotkey.key` | 主按键，如 `F12`、`A`、`Escape` | `"F12"` |
| `hotkey.modifiers` | 修饰键数组，可选 `Ctrl`、`Alt`、`Shift`、`Win` | `["Ctrl", "Alt"]` |
| `targetWindow.matchBy` | 匹配方式：`processName`、`windowTitle`、`windowClass` | `"processName"` |
| `targetWindow.value` | 匹配值 | `""` |
| `autoCloseAfterMinutes` | 隐藏 N 分钟后自动关闭（0=关闭此功能） | `0` |
| `autoStartOnBoot` | 开机自启（通过注册表 `HKCU\...\Run` 实现） | `false` |
| `autoFullscreenOnShow` | 窗口从隐藏恢复时自动触发全屏 | `true` |
| `autoHideOnFullscreenExit` | 窗口退出全屏时自动隐藏 | `true` |

### 2. 运行

```bash
./output/Windows\ WM.exe                          # 直接运行
./output/Windows\ WM.exe --action start           # 启动服务
./output/Windows\ WM.exe --action stop            # 停止服务
./output/Windows\ WM.exe --action restart         # 重启服务
./output/Windows\ WM.exe --action fullscreen      # 触发目标窗口全屏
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

### 开机自启 + 隐藏 5 分钟后自动关闭

```json
{
  "hotkey": { "key": "F12", "modifiers": ["Ctrl", "Alt"] },
  "targetWindow": { "matchBy": "processName", "value": "notepad.exe" },
  "autoCloseAfterMinutes": 5,
  "autoStartOnBoot": true
}
```

## 隐藏逻辑

| 触发条件 | 说明 |
|---------|------|
| 快捷键 | 按配置的快捷键切换隐藏/显示 |
| 系统锁定 | 用户锁屏时自动隐藏目标窗口 |
| 窗口最小化 | 目标窗口被最小化时自动隐藏 |
| 退出全屏 | 目标窗口退出全屏状态时自动隐藏 |
| 超时关闭 | 窗口隐藏超过设定时间后关闭进程 |

## 技术

- **.NET 8.0** (Windows)
- **Low Level Keyboard Hook** (`WH_KEYBOARD_LL`)：全局键盘捕获，兼容应用全屏场景
- **Win32 P/Invoke**：窗口操作
- **命名 Mutex**：单实例保证

## 配置路径

配置文件存储在 `%APPDATA%\WindowsWM\config.json`，重新编译不会丢失用户配置。首次启动时会自动从旧位置（可执行文件同目录）迁移。
