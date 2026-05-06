using AutoRebootWindowsServer.Core;

namespace AutoRebootWindowsServer;

internal sealed class MainForm : Form
{
    private readonly ConfigService _configService;
    private readonly StartupManager _startupManager;
    private readonly IRebootExecutor _rebootExecutor;
    private readonly string _executablePath;
    private Label _nextRebootLabel = null!;
    private Label _startupStateLabel = null!;
    private Label _configPathLabel = null!;
    private Label _statusLabel = null!;
    private CheckBox _rebootEnabledCheck = null!;
    private NumericUpDown _frequencyValueInput = null!;
    private ComboBox _frequencyUnitCombo = null!;
    private NumericUpDown _warningSecondsInput = null!;
    private CheckBox _autoStartCheck = null!;
    private ListBox _executablesList = null!;
    private TextBox _logBox = null!;
    private bool _loading;
    private AppConfig _config;

    public MainForm(
        ConfigService configService,
        AppConfig config,
        StartupManager startupManager,
        IRebootExecutor rebootExecutor)
    {
        _configService = configService;
        _config = config;
        _startupManager = startupManager;
        _rebootExecutor = rebootExecutor;
        _executablePath = Application.ExecutablePath;

        Text = "Auto Reboot Windows Server";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(860, 580);
        Size = new Size(920, 640);
        BackColor = UiColors.Window;
        Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        Icon = AppIcons.LoadApplicationIcon();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18),
            BackColor = UiColors.Window
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 148));
        Controls.Add(root);

        var header = CreateHeader();
        root.Controls.Add(header, 0, 0);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 14, 0, 10),
            BackColor = UiColors.Window
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
        root.Controls.Add(body, 0, 1);

        _nextRebootLabel = CreateMutedLabel();
        _rebootEnabledCheck = new CheckBox
        {
            Text = "启用按频率自动重启",
            AutoSize = true,
            ForeColor = UiColors.Text,
            Margin = new Padding(0, 0, 0, 14)
        };
        _frequencyValueInput = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 3650,
            Width = 120,
            BorderStyle = BorderStyle.FixedSingle
        };
        _frequencyUnitCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 110
        };
        _frequencyUnitCombo.Items.AddRange(["分钟", "小时", "天"]);
        _warningSecondsInput = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 3600,
            Width = 120,
            BorderStyle = BorderStyle.FixedSingle
        };

        var scheduleSection = CreateScheduleSection();
        body.Controls.Add(scheduleSection, 0, 0);

        _startupStateLabel = CreateMutedLabel();
        _autoStartCheck = new CheckBox
        {
            Text = "随当前用户登录自启动，并以后台托盘方式运行",
            AutoSize = true,
            ForeColor = UiColors.Text,
            Margin = new Padding(0, 0, 0, 14)
        };
        _autoStartCheck.CheckedChanged += AutoStartCheckChanged;
        _executablesList = new ListBox
        {
            Dock = DockStyle.Fill,
            IntegralHeight = false,
            BorderStyle = BorderStyle.FixedSingle,
            HorizontalScrollbar = true
        };

        var startupSection = CreateStartupSection();
        body.Controls.Add(startupSection, 1, 0);

        _logBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        root.Controls.Add(CreateLogSection(), 0, 2);

        LoadFromConfig();
    }

    public event EventHandler<AppConfig>? ConfigSaved;

    public void AppendLog(string line)
    {
        if (_logBox.IsDisposed)
        {
            return;
        }

        _logBox.AppendText(line + Environment.NewLine);
    }

    public void RefreshStatus()
    {
        _config.Normalize();
        _startupStateLabel.Text = _startupManager.IsEnabled()
            ? "已写入 HKCU Run，自启动时会带 --startup 参数并默认隐藏窗口。"
            : "未启用登录自启动。";
        _statusLabel.Text = _config.RebootEnabled ? "重启已启用" : "重启未启用";
        _statusLabel.BackColor = _config.RebootEnabled ? UiColors.Accent : UiColors.Muted;
        UpdateNextRebootLabel();
    }

    private Control CreateHeader()
    {
        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(18, 14, 18, 12)
        };

        var title = new Label
        {
            Text = "Windows Server 自动重启守护器",
            AutoSize = true,
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            ForeColor = UiColors.Text,
            Location = new Point(18, 12)
        };

        var subtitle = new Label
        {
            Text = "托盘驻留、定时重启、登录自启和程序数组启动",
            AutoSize = true,
            Font = new Font(Font.FontFamily, 9.5F),
            ForeColor = UiColors.Muted,
            Location = new Point(21, 50)
        };

        _statusLabel = new Label
        {
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 9F, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = UiColors.Accent,
            Size = new Size(128, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(710, 22)
        };

        _configPathLabel = new Label
        {
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font(Font.FontFamily, 8.5F),
            ForeColor = UiColors.Muted,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(430, 55),
            Size = new Size(390, 22)
        };

        header.Resize += (_, _) =>
        {
            _statusLabel.Left = header.ClientSize.Width - _statusLabel.Width - 18;
            _configPathLabel.Left = Math.Max(320, header.ClientSize.Width - _configPathLabel.Width - 18);
        };

        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        header.Controls.Add(_statusLabel);
        header.Controls.Add(_configPathLabel);
        return header;
    }

    private Control CreateScheduleSection()
    {
        var section = CreateSectionPanel("重启频率");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 7,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        layout.Controls.Add(_rebootEnabledCheck, 0, 0);
        layout.SetColumnSpan(_rebootEnabledCheck, 2);

        layout.Controls.Add(CreateFieldLabel("频率"), 0, 1);
        var frequencyPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White
        };
        frequencyPanel.Controls.Add(_frequencyValueInput);
        frequencyPanel.Controls.Add(_frequencyUnitCombo);
        layout.Controls.Add(frequencyPanel, 1, 1);

        layout.Controls.Add(CreateFieldLabel("重启前提示"), 0, 2);
        var warningPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White
        };
        warningPanel.Controls.Add(_warningSecondsInput);
        warningPanel.Controls.Add(new Label
        {
            Text = "秒",
            AutoSize = true,
            Padding = new Padding(8, 6, 0, 0),
            ForeColor = UiColors.Muted
        });
        layout.Controls.Add(warningPanel, 1, 2);

        layout.Controls.Add(CreateFieldLabel("下一次"), 0, 3);
        layout.Controls.Add(_nextRebootLabel, 1, 3);

        var hint = CreateMutedLabel();
        hint.Text = "保存重启频率后，将从当前时间重新计算下一次重启。到期时程序会先写入下一次时间，再调用 shutdown.exe，避免重启后重复触发。";
        hint.Dock = DockStyle.Fill;
        hint.Padding = new Padding(0, 8, 0, 0);
        layout.Controls.Add(hint, 0, 4);
        layout.SetColumnSpan(hint, 2);

        var saveButton = CreatePrimaryButton("保存配置");
        saveButton.Click += (_, _) => SaveConfigFromUi(resetSchedule: true);
        layout.Controls.Add(saveButton, 0, 5);
        layout.SetColumnSpan(saveButton, 2);

        var rebootNowButton = CreateSecondaryButton("立即重启服务器");
        rebootNowButton.Click += (_, _) => RequestRebootNow();
        layout.Controls.Add(rebootNowButton, 0, 6);
        layout.SetColumnSpan(rebootNowButton, 2);

        section.Controls.Add(layout);
        return section;
    }

    private Control CreateStartupSection()
    {
        var section = CreateSectionPanel("登录自启与启动程序");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        layout.Controls.Add(_autoStartCheck, 0, 0);
        layout.Controls.Add(_startupStateLabel, 0, 1);
        layout.Controls.Add(_executablesList, 0, 2);

        var pathButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White
        };
        var addButton = CreateSecondaryButton("添加 exe");
        addButton.Width = 108;
        addButton.Click += (_, _) => AddExecutables();
        var removeButton = CreateSecondaryButton("移除选中");
        removeButton.Width = 108;
        removeButton.Click += (_, _) => RemoveSelectedExecutable();
        pathButtons.Controls.Add(addButton);
        pathButtons.Controls.Add(removeButton);
        layout.Controls.Add(pathButtons, 0, 3);

        var savePathsButton = CreatePrimaryButton("保存程序数组");
        savePathsButton.Click += (_, _) => SaveConfigFromUi(resetSchedule: false);
        layout.Controls.Add(savePathsButton, 0, 4);

        var openConfigButton = CreateSecondaryButton("打开配置文件");
        openConfigButton.Click += (_, _) => OpenConfigFile();
        layout.Controls.Add(openConfigButton, 0, 5);

        section.Controls.Add(layout);
        return section;
    }

    private Control CreateLogSection()
    {
        var section = CreateSectionPanel("运行日志");
        section.Padding = new Padding(14, 34, 14, 12);
        section.Controls.Add(_logBox);
        return section;
    }

    private static Panel CreateSectionPanel(string title)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(14, 44, 14, 14),
            Margin = new Padding(0, 0, 12, 0)
        };
        panel.Paint += (_, args) =>
        {
            using var borderPen = new Pen(UiColors.Border);
            args.Graphics.DrawRectangle(borderPen, 0, 0, panel.Width - 1, panel.Height - 1);
        };

        var titleLabel = new Label
        {
            Text = title,
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
            ForeColor = UiColors.Text,
            Location = new Point(14, 13)
        };
        panel.Controls.Add(titleLabel);
        titleLabel.BringToFront();
        return panel;
    }

    private static Label CreateFieldLabel(string text)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = UiColors.Muted,
            AutoSize = false
        };
    }

    private static Label CreateMutedLabel()
    {
        return new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            ForeColor = UiColors.Muted,
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    private static Button CreatePrimaryButton(string text)
    {
        var button = CreateButton(text);
        button.BackColor = UiColors.Primary;
        button.ForeColor = Color.White;
        return button;
    }

    private static Button CreateSecondaryButton(string text)
    {
        var button = CreateButton(text);
        button.BackColor = Color.White;
        button.ForeColor = UiColors.Text;
        return button;
    }

    private static Button CreateButton(string text)
    {
        return new Button
        {
            Text = text,
            Height = 32,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 5, 8, 5),
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold)
        };
    }

    private void LoadFromConfig()
    {
        _loading = true;
        try
        {
            _config.Normalize();
            _rebootEnabledCheck.Checked = _config.RebootEnabled;
            _frequencyValueInput.Value = _config.RebootFrequencyValue;
            _frequencyUnitCombo.SelectedIndex = UnitToIndex(_config.RebootFrequencyUnit);
            _warningSecondsInput.Value = _config.RebootWarningSeconds;
            _executablesList.Items.Clear();
            foreach (var executable in _config.StartupExecutables)
            {
                _executablesList.Items.Add(executable);
            }

            _autoStartCheck.Checked = _startupManager.IsEnabled();
            _startupStateLabel.Text = _autoStartCheck.Checked
                ? "已写入 HKCU Run，自启动时会带 --startup 参数并默认隐藏窗口。"
                : "未启用登录自启动。";
            _configPathLabel.Text = _configService.ConfigPath;
            _statusLabel.Text = _config.RebootEnabled ? "重启已启用" : "重启未启用";
            _statusLabel.BackColor = _config.RebootEnabled ? UiColors.Accent : UiColors.Muted;
            UpdateNextRebootLabel();
        }
        finally
        {
            _loading = false;
        }
    }

    private void SaveConfigFromUi(bool resetSchedule)
    {
        var previousEnabled = _config.RebootEnabled;
        var previousValue = _config.RebootFrequencyValue;
        var previousUnit = _config.RebootFrequencyUnit;

        _config.RebootEnabled = _rebootEnabledCheck.Checked;
        _config.RebootFrequencyValue = (int)_frequencyValueInput.Value;
        _config.RebootFrequencyUnit = SelectedUnit();
        _config.RebootWarningSeconds = (int)_warningSecondsInput.Value;
        _config.StartupExecutables = _executablesList.Items.Cast<string>().ToList();
        _config.Normalize();

        var scheduleChanged = resetSchedule &&
                              (previousEnabled != _config.RebootEnabled ||
                               previousValue != _config.RebootFrequencyValue ||
                               previousUnit != _config.RebootFrequencyUnit);

        if (!_config.RebootEnabled)
        {
            _config.NextRebootUtc = null;
        }
        else if (scheduleChanged || _config.NextRebootUtc is null)
        {
            _config.NextRebootUtc = DateTimeOffset.UtcNow.Add(_config.RebootInterval);
        }

        _configService.Save(_config);
        ConfigSaved?.Invoke(this, _config);
        LoadFromConfig();
        AppendLog($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  配置已保存。");
    }

    private void AutoStartCheckChanged(object? sender, EventArgs args)
    {
        if (_loading)
        {
            return;
        }

        try
        {
            _startupManager.SetEnabled(_autoStartCheck.Checked, _executablePath);
            LoadFromConfig();
            AppendLog($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  登录自启动已{(_autoStartCheck.Checked ? "启用" : "关闭")}。");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"设置自启动失败：{ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            LoadFromConfig();
        }
    }

    private void AddExecutables()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "选择开机后要启动的 exe",
            Filter = "可执行文件 (*.exe)|*.exe|所有文件 (*.*)|*.*",
            Multiselect = true,
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var existing = _executablesList.Items.Cast<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var fileName in dialog.FileNames)
        {
            if (existing.Add(fileName))
            {
                _executablesList.Items.Add(fileName);
            }
        }
    }

    private void RemoveSelectedExecutable()
    {
        var selected = _executablesList.SelectedItems.Cast<object>().ToList();
        foreach (var item in selected)
        {
            _executablesList.Items.Remove(item);
        }
    }

    private void OpenConfigFile()
    {
        SaveConfigFromUi(resetSchedule: false);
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
            MessageBox.Show($"无法打开配置文件：{ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RequestRebootNow()
    {
        var confirm = MessageBox.Show(
            $"将调用 shutdown.exe 请求服务器在 {(int)_warningSecondsInput.Value} 秒后重启。是否继续？",
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        SaveConfigFromUi(resetSchedule: false);
        try
        {
            if (_config.RebootEnabled)
            {
                _config.LastRebootRequestUtc = DateTimeOffset.UtcNow;
                _config.NextRebootUtc = DateTimeOffset.UtcNow.Add(_config.RebootInterval);
                _configService.Save(_config);
            }

            _rebootExecutor.RequestReboot(_config.RebootWarningSeconds, "AutoRebootWindowsServer manual restart");
            AppendLog($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  已请求立即重启。");
            LoadFromConfig();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"请求重启失败：{ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void UpdateNextRebootLabel()
    {
        if (!_config.RebootEnabled)
        {
            _nextRebootLabel.Text = "未启用";
            return;
        }

        if (_config.NextRebootUtc is null)
        {
            _nextRebootLabel.Text = "保存后生成";
            return;
        }

        _nextRebootLabel.Text = _config.NextRebootUtc.Value.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss");
    }

    private RebootFrequencyUnit SelectedUnit()
    {
        return _frequencyUnitCombo.SelectedIndex switch
        {
            0 => RebootFrequencyUnit.Minutes,
            1 => RebootFrequencyUnit.Hours,
            2 => RebootFrequencyUnit.Days,
            _ => RebootFrequencyUnit.Hours
        };
    }

    private static int UnitToIndex(RebootFrequencyUnit unit)
    {
        return unit switch
        {
            RebootFrequencyUnit.Minutes => 0,
            RebootFrequencyUnit.Hours => 1,
            RebootFrequencyUnit.Days => 2,
            _ => 1
        };
    }

    private static class UiColors
    {
        public static readonly Color Window = Color.FromArgb(245, 247, 251);
        public static readonly Color Text = Color.FromArgb(31, 41, 55);
        public static readonly Color Muted = Color.FromArgb(100, 116, 139);
        public static readonly Color Border = Color.FromArgb(218, 225, 235);
        public static readonly Color Primary = Color.FromArgb(37, 99, 235);
        public static readonly Color Accent = Color.FromArgb(20, 184, 166);
    }
}
