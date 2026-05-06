using AutoRebootWindowsServer.Core;

namespace AutoRebootWindowsServer;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var singleInstance = SingleInstanceGuard.Acquire();
        if (!singleInstance.HasOwnership)
        {
            MessageBox.Show(
                "程序已在运行。请从任务栏右下角托盘图标打开窗口。",
                "Auto Reboot Windows Server",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        ApplicationConfiguration.Initialize();

        var options = AppCommandLineOptions.Parse(args);
        var configPath = ConfigPathResolver.Resolve(args);
        var configService = new ConfigService(configPath);
        var config = configService.LoadOrCreate(DateTimeOffset.UtcNow);
        var scheduler = new RebootScheduler(configService, new SystemClock(), new WindowsRebootExecutor());
        var launcher = new StartupLaunchCoordinator(new WindowsStartupExecutableLauncher());
        var startupManager = new StartupManager();

        using var context = new TrayApplicationContext(
            configService,
            config,
            scheduler,
            launcher,
            startupManager,
            options);

        Application.Run(context);
    }
}
