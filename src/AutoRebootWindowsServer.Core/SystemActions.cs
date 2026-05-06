using System.Diagnostics;

namespace AutoRebootWindowsServer.Core;

public sealed class WindowsRebootExecutor : IRebootExecutor
{
    public void RequestReboot(int delaySeconds, string reason)
    {
        var safeReason = reason.Replace("\"", "'");
        var startInfo = new ProcessStartInfo
        {
            FileName = "shutdown.exe",
            Arguments = $"/r /t {Math.Max(0, delaySeconds)} /c \"{safeReason}\"",
            CreateNoWindow = true,
            UseShellExecute = false
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("shutdown.exe 启动失败");

        process.WaitForExit(5000);
        if (process.HasExited && process.ExitCode != 0)
        {
            throw new InvalidOperationException($"shutdown.exe 返回错误码 {process.ExitCode}");
        }
    }
}

public sealed class WindowsStartupExecutableLauncher : IStartupExecutableLauncher
{
    public void Launch(string executablePath)
    {
        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException("可执行文件不存在", executablePath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = Path.GetDirectoryName(executablePath) ?? AppContext.BaseDirectory,
            UseShellExecute = true
        };

        Process.Start(startInfo);
    }
}
