using AutoRebootWindowsServer.Core;

var tests = new (string Name, Action Body)[]
{
    ("配置文件可读写并保留 exe 数组", ConfigRoundTrip),
    ("调度器到期时请求重启并推进下一次时间", SchedulerRequestsRebootAndAdvancesNextTime),
    ("模拟重启后不会立刻二次重启且会启动配置程序", RestartLikeFlowDoesNotLoopAndLaunchesApps),
    ("自启动注册表命令正确带 --startup 参数", StartupCommandIsQuoted),
    ("单实例守卫会拒绝第二个实例", SingleInstanceGuardRejectsSecondInstance)
};

var failed = 0;
foreach (var test in tests)
{
    try
    {
        test.Body();
        Console.WriteLine($"PASS  {test.Name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"FAIL  {test.Name}");
        Console.WriteLine($"      {ex.GetType().Name}: {ex.Message}");
    }
}

if (failed > 0)
{
    Environment.ExitCode = 1;
}

static void ConfigRoundTrip()
{
    var now = DateTimeOffset.Parse("2026-05-06T08:00:00Z");
    var path = NewTempConfigPath();
    var service = new ConfigService(path);
    var config = new AppConfig
    {
        RebootEnabled = true,
        RebootFrequencyValue = 2,
        RebootFrequencyUnit = RebootFrequencyUnit.Hours,
        NextRebootUtc = now.AddHours(2),
        StartupExecutables = ["C:\\Tools\\A.exe", "C:\\Tools\\B.exe", "C:\\Tools\\A.exe"]
    };

    service.Save(config);
    var loaded = service.LoadOrCreate(now);

    Assert(loaded.RebootEnabled, "自动重启开关丢失");
    Assert(loaded.RebootFrequencyValue == 2, "频率值丢失");
    Assert(loaded.RebootFrequencyUnit == RebootFrequencyUnit.Hours, "频率单位丢失");
    Assert(loaded.StartupExecutables.Count == 2, "exe 数组未去重");
    Assert(loaded.StartupExecutables[0] == "C:\\Tools\\A.exe", "exe 数组顺序异常");
}

static void SchedulerRequestsRebootAndAdvancesNextTime()
{
    var now = DateTimeOffset.Parse("2026-05-06T08:00:00Z");
    var clock = new MutableClock(now);
    var path = NewTempConfigPath();
    var service = new ConfigService(path);
    var rebooter = new FakeRebootExecutor();
    var scheduler = new RebootScheduler(service, clock, rebooter);
    var config = new AppConfig
    {
        RebootEnabled = true,
        RebootFrequencyValue = 10,
        RebootFrequencyUnit = RebootFrequencyUnit.Minutes,
        RebootWarningSeconds = 15,
        NextRebootUtc = now.AddSeconds(-1)
    };

    var result = scheduler.CheckAndRun(config);

    Assert(result.Status == RebootCheckStatus.RebootRequested, "没有请求重启");
    Assert(rebooter.Requests.Count == 1, "重启请求次数不正确");
    Assert(rebooter.Requests[0].DelaySeconds == 15, "重启提示秒数不正确");
    Assert(config.NextRebootUtc == now.AddMinutes(10), "下一次重启时间没有推进");
}

static void RestartLikeFlowDoesNotLoopAndLaunchesApps()
{
    var firstBoot = DateTimeOffset.Parse("2026-05-06T08:00:00Z");
    var clock = new MutableClock(firstBoot);
    var path = NewTempConfigPath();
    var service = new ConfigService(path);
    var rebooter = new FakeRebootExecutor();
    var scheduler = new RebootScheduler(service, clock, rebooter);
    var launcher = new FakeStartupLauncher();
    var launchCoordinator = new StartupLaunchCoordinator(launcher);
    var config = new AppConfig
    {
        RebootEnabled = true,
        RebootFrequencyValue = 30,
        RebootFrequencyUnit = RebootFrequencyUnit.Minutes,
        NextRebootUtc = firstBoot.AddSeconds(-1),
        StartupExecutables =
        [
            "C:\\Apps\\Worker A.exe",
            "C:\\Apps\\Worker B.exe"
        ]
    };
    service.Save(config);

    var loadedBeforeRestart = service.LoadOrCreate(firstBoot);
    var firstResult = scheduler.CheckAndRun(loadedBeforeRestart);
    Assert(firstResult.Status == RebootCheckStatus.RebootRequested, "首次到期没有请求重启");

    clock.UtcNow = firstBoot.AddSeconds(45);
    var loadedAfterRestart = service.LoadOrCreate(clock.UtcNow);
    var secondResult = scheduler.CheckAndRun(loadedAfterRestart);
    launchCoordinator.LaunchConfiguredExecutables(loadedAfterRestart);

    Assert(secondResult.Status == RebootCheckStatus.Waiting, "模拟重启后发生了二次重启");
    Assert(rebooter.Requests.Count == 1, "重启请求发生重复");
    Assert(launcher.Launched.SequenceEqual(config.StartupExecutables), "自启动 exe 数组没有全部启动");
}

static void StartupCommandIsQuoted()
{
    var command = StartupManager.BuildRunCommand(@"C:\Program Files\Auto Reboot\AutoRebootWindowsServer.exe");
    Assert(command == "\"C:\\Program Files\\Auto Reboot\\AutoRebootWindowsServer.exe\" --startup", "自启动命令引号或参数错误");
}

static void SingleInstanceGuardRejectsSecondInstance()
{
    var name = $@"Local\AutoRebootWindowsServer_Test_{Guid.NewGuid():N}";
    using var first = SingleInstanceGuard.Acquire(name);
    using var second = SingleInstanceGuard.Acquire(name);

    Assert(first.HasOwnership, "第一个实例没有获得锁");
    Assert(!second.HasOwnership, "第二个实例没有被拒绝");
}

static string NewTempConfigPath()
{
    var directory = Path.Combine(Path.GetTempPath(), "AutoRebootWindowsServer.SmokeTests", Guid.NewGuid().ToString("N"));
    return Path.Combine(directory, "config.json");
}

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

sealed class MutableClock : IClock
{
    public MutableClock(DateTimeOffset utcNow)
    {
        UtcNow = utcNow;
    }

    public DateTimeOffset UtcNow { get; set; }
}

sealed class FakeRebootExecutor : IRebootExecutor
{
    public List<(int DelaySeconds, string Reason)> Requests { get; } = [];

    public void RequestReboot(int delaySeconds, string reason)
    {
        Requests.Add((delaySeconds, reason));
    }
}

sealed class FakeStartupLauncher : IStartupExecutableLauncher
{
    public List<string> Launched { get; } = [];

    public void Launch(string executablePath)
    {
        Launched.Add(executablePath);
    }
}
