# AutoRebootWindowsServer

Windows Server desktop utility for scheduled server restarts, tray-based background execution, and launching a configured executable list after user logon.

## Features

- Scheduled restart interval stored in a JSON config file and editable in the GUI.
- Optional auto-start on user logon through `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- Tray-first behavior: startup can stay in the background and expose only a notification area icon.
- Launches a configured executable array after startup with `--startup`.
- Single-instance protection with a global mutex.
- Smoke-test console project covering config round-trip, restart scheduling, startup command generation, and single-instance behavior.

## Repository Layout

- `src/AutoRebootWindowsServer`: WinForms application.
- `src/AutoRebootWindowsServer.Core`: core scheduling, config, startup, and process-guard logic.
- `tests/AutoRebootWindowsServer.SmokeTests`: self-contained smoke-test runner.
- `scripts/New-AppIcon.ps1`: regenerates the `.ico` asset if needed.

## Environment

- Windows 10 / Windows Server with desktop experience.
- .NET SDK `8.0.403` or compatible with `global.json`.
- For actual restart execution, the running user must have permission to call `shutdown.exe /r`.
- For logon auto-start, the application writes to the current user's `Run` registry key.

## Configuration

Default config path:

`%ProgramData%\AutoRebootWindowsServer\config.json`

Optional override:

`AutoRebootWindowsServer.exe --config=C:\Path\config.json`

Example:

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

## Usage

1. Build or publish the application.
2. Run `AutoRebootWindowsServer.exe`.
3. Configure restart interval, warning time, and startup executable list in the GUI.
4. Enable auto-start if you want the app to launch after user logon in tray mode.
5. After startup, open the main window by double-clicking the tray icon or using the tray context menu.

## Build

Restore and build:

```powershell
dotnet restore AutoRebootWindowsServer.sln
dotnet build AutoRebootWindowsServer.sln -c Release -m:1
```

Run smoke tests:

```powershell
dotnet run --project tests\AutoRebootWindowsServer.SmokeTests\AutoRebootWindowsServer.SmokeTests.csproj -c Release
```

Publish a self-contained single-file build:

```powershell
dotnet publish src\AutoRebootWindowsServer\AutoRebootWindowsServer.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist\win-x64
```

## Rebuild From Clone

After cloning the repository on a compatible Windows machine with the required .NET SDK:

```powershell
dotnet restore AutoRebootWindowsServer.sln
dotnet build AutoRebootWindowsServer.sln -c Release -m:1
dotnet run --project tests\AutoRebootWindowsServer.SmokeTests\AutoRebootWindowsServer.SmokeTests.csproj -c Release
```

No checked-in build output is required.

## License

This project is released under the MIT License. See [LICENSE](LICENSE).

## Open Source Notice

This repository contains original application code and uses the .NET SDK and Windows platform APIs during build and runtime. Third-party platform components remain under their respective licenses.
