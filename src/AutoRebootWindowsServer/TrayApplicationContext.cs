using AutoRebootWindowsServer.Core;
using Timer = System.Windows.Forms.Timer;

namespace AutoRebootWindowsServer;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly ConfigService _configService;
    private readonly RebootScheduler _scheduler;
    private readonly StartupLaunchCoordinator _launcher;
    private readonly StartupManager _startupManager;
    private readonly AppCommandLineOptions _options;
    private readonly NotifyIcon _notifyIcon;
    private readonly Timer _schedulerTimer;
    private readonly List<string> _pendingLogLines = [];
    private AppConfig _config;
    private MainForm? _mainForm;
    private bool _exiting;

    public TrayApplicationContext(
        ConfigService configService,
        AppConfig config,
        RebootScheduler scheduler,
        StartupLaunchCoordinator launcher,
        StartupManager startupManager,
        AppCommandLineOptions options)
    {
        _configService = configService;
        _config = config;
        _scheduler = scheduler;
        _launcher = launcher;
        _startupManager = startupManager;
        _options = options;

        _notifyIcon = new NotifyIcon
        {
            Icon = AppIcons.LoadApplicationIcon(),
            Text = "Auto Reboot Windows Server",
            Visible = true,
            ContextMenuStrip = BuildTrayMenu()
        };
        _notifyIcon.DoubleClick += (_, _) => ShowMainForm();

        _schedulerTimer = new Timer { Interval = 30_000 };
        _schedulerTimer.Tick += (_, _) => RunSchedulerCheck();
        _schedulerTimer.Start();

        RunSchedulerCheck();

        if (_options.Startup)
        {
            LaunchConfiguredExecutables();
        }

        if (!_options.Minimized)
        {
            ShowMainForm();
        }
        else
        {
            AddLog("程序已在后台启动，可通过任务栏右下角托盘图标打开窗口。");
        }
    }

    private ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("打开窗口", null, (_, _) => ShowMainForm());
        menu.Items.Add("打开配置文件", null, (_, _) => OpenConfigFile());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ExitApplication());
        return menu;
    }

    private void ShowMainForm()
    {
        if (_mainForm is null || _mainForm.IsDisposed)
        {
            _mainForm = new MainForm(_configService, _config, _startupManager, new WindowsRebootExecutor());
            _mainForm.ConfigSaved += (_, config) =>
            {
                _config = config;
                RunSchedulerCheck();
            };
            _mainForm.FormClosing += (_, args) =>
            {
                if (_exiting || args.CloseReason != CloseReason.UserClosing)
                {
                    return;
                }

                args.Cancel = true;
                _mainForm.Hide();
                AddLog("窗口已隐藏到托盘。");
            };
            _mainForm.Resize += (_, _) =>
            {
                if (_mainForm.WindowState == FormWindowState.Minimized)
                {
                    _mainForm.Hide();
                    AddLog("窗口已最小化到托盘。");
                }
            };

            foreach (var line in _pendingLogLines)
            {
                _mainForm.AppendLog(line);
            }
        }

        _mainForm.Show();
        _mainForm.WindowState = FormWindowState.Normal;
        _mainForm.Activate();
        _mainForm.RefreshStatus();
    }

    private void RunSchedulerCheck()
    {
        var result = _scheduler.CheckAndRun(_config);
        if (result.Status == RebootCheckStatus.RebootRequested)
        {
            _notifyIcon.ShowBalloonTip(
                5000,
                "已请求重启",
                result.Message,
                ToolTipIcon.Info);
            AddLog(result.Message);
        }
        else if (result.Status == RebootCheckStatus.Failed)
        {
            _notifyIcon.ShowBalloonTip(
                7000,
                "自动重启失败",
                result.Error?.Message ?? result.Message,
                ToolTipIcon.Error);
            AddLog($"{result.Message}: {result.Error?.Message}");
        }

        _mainForm?.RefreshStatus();
    }

    private void LaunchConfiguredExecutables()
    {
        var results = _launcher.LaunchConfiguredExecutables(_config);
        if (results.Count == 0)
        {
            AddLog("自启动执行：配置中没有可执行文件。");
            return;
        }

        var successCount = results.Count(result => result.Success);
        var failedCount = results.Count - successCount;

        foreach (var result in results)
        {
            AddLog($"自启动执行：{Path.GetFileName(result.Path)} - {result.Message}");
        }

        var message = failedCount == 0
            ? $"已启动 {successCount} 个配置的程序。"
            : $"已启动 {successCount} 个程序，{failedCount} 个失败。";

        _notifyIcon.ShowBalloonTip(5000, "自启动执行完成", message, failedCount == 0 ? ToolTipIcon.Info : ToolTipIcon.Warning);
    }

    private void OpenConfigFile()
    {
        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = _configService.ConfigPath,
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"无法打开配置文件：{ex.Message}", "Auto Reboot Windows Server", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AddLog(string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}";
        _pendingLogLines.Add(line);
        if (_pendingLogLines.Count > 200)
        {
            _pendingLogLines.RemoveAt(0);
        }

        _mainForm?.AppendLog(line);
    }

    private void ExitApplication()
    {
        _exiting = true;
        _schedulerTimer.Stop();
        _notifyIcon.Visible = false;
        _mainForm?.Close();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _schedulerTimer.Dispose();
            _notifyIcon.Dispose();
        }

        base.Dispose(disposing);
    }
}
