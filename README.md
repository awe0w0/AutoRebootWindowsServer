# AutoRebootWindowsServer

用于 Windows Server 的桌面守护程序，提供定时自动重启、托盘后台驻留、登录自启动和启动程序数组管理能力。

## 软件界面

![软件界面截图](Images/Snipaste_2026-05-06_16-41-29.png)

## 功能说明

- 按配置文件中的频率自动请求服务器重启，支持在界面中直接修改。
- 支持将程序注册到当前用户登录自启动，启动后默认可驻留托盘后台运行。
- 支持在程序以 `--startup` 模式启动时，按顺序拉起配置文件中的可执行文件数组。
- 支持托盘图标双击或右键菜单打开主窗口、打开配置文件、退出程序。
- 通过全局互斥体限制为单实例运行，重复打开会提示并退出。
- 提供独立的 smoke test 项目，覆盖配置读写、重启调度、自启动命令生成和单实例行为。

## 目录结构

- `src/AutoRebootWindowsServer`：WinForms 主程序。
- `src/AutoRebootWindowsServer.Core`：配置、调度、自启动、单实例等核心逻辑。
- `tests/AutoRebootWindowsServer.SmokeTests`：控制台自测程序。
- `scripts/New-AppIcon.ps1`：图标生成脚本。
- `Images/`：README 使用的界面截图等文档资源。

## 运行环境

- Windows 10 / Windows Server（需要桌面环境）。
- .NET SDK `8.0.403`，或兼容 `global.json` 的 .NET 8 SDK。
- 运行用户需要具备执行 `shutdown.exe /r` 的系统重启权限。
- 如果启用登录自启动，程序会写入当前用户的 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`。

## 配置文件

默认配置文件路径：

`%ProgramData%\AutoRebootWindowsServer\config.json`

也可以通过命令行参数覆盖：

`AutoRebootWindowsServer.exe --config=C:\Path\config.json`

配置示例：

```json
{
  "RebootEnabled": true,
  "RebootFrequencyValue": 24,
  "RebootFrequencyUnit": "Hours",
  "RebootWarningSeconds": 60,
  "NextRebootUtc": "2026-05-07T07:36:57.8670519+00:00",
  "LastRebootRequestUtc": null,
  "StartupExecutables": [
    "D:\\ZHLS\\5.6\\QH_StartScript.exe",
    "D:\\ZHLS\\5.6_Only2F\\QH_StartScript.exe"
  ]
}
```

字段说明：

- `RebootEnabled`：是否启用自动重启。
- `RebootFrequencyValue`：重启周期数值。
- `RebootFrequencyUnit`：重启周期单位，支持 `Minutes`、`Hours`、`Days`。
- `RebootWarningSeconds`：正式执行系统重启前的等待秒数。
- `NextRebootUtc`：下一次计划重启时间，使用 UTC 保存。
- `LastRebootRequestUtc`：上一次发起重启请求的时间，使用 UTC 保存。
- `StartupExecutables`：程序登录自启动后需要依次拉起的 exe 路径数组。

## 使用方法

1. 构建或发布程序。
2. 运行 `AutoRebootWindowsServer.exe`。
3. 在主界面设置自动重启频率、重启提示时间和启动程序数组。
4. 需要登录自启动时，勾选界面中的自启动选项。
5. 程序后台运行后，可通过任务栏通知区域托盘图标双击或右键重新打开窗口。

## 构建方式

还原并构建解决方案：

```powershell
dotnet restore AutoRebootWindowsServer.sln
dotnet build AutoRebootWindowsServer.sln -c Release -m:1
```

运行自测：

```powershell
dotnet run --project tests\AutoRebootWindowsServer.SmokeTests\AutoRebootWindowsServer.SmokeTests.csproj -c Release
```

发布为 `win-x64` 自包含单文件：

```powershell
dotnet publish src\AutoRebootWindowsServer\AutoRebootWindowsServer.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist\win-x64
```

## 克隆后重新构建

在具备上述环境的 Windows 机器上执行：

```powershell
dotnet restore AutoRebootWindowsServer.sln
dotnet build AutoRebootWindowsServer.sln -c Release -m:1
dotnet run --project tests\AutoRebootWindowsServer.SmokeTests\AutoRebootWindowsServer.SmokeTests.csproj -c Release
```

仓库中不包含任何必须提交的构建产物，拉下源码即可重新构建。

## 许可证

本项目采用 MIT License，详见 [LICENSE](LICENSE)。

## 开源说明

本仓库包含项目源码，以及构建和运行时所需的项目级配置文件。构建过程依赖 .NET SDK 和 Windows 平台 API，相关第三方平台组件仍遵循其各自许可证。
