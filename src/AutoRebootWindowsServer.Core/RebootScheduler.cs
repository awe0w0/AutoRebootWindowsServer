namespace AutoRebootWindowsServer.Core;

public enum RebootCheckStatus
{
    Disabled,
    Scheduled,
    Waiting,
    RebootRequested,
    Failed
}

public sealed record RebootCheckResult(
    RebootCheckStatus Status,
    DateTimeOffset? NextRebootUtc,
    string Message,
    Exception? Error = null);

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public interface IRebootExecutor
{
    void RequestReboot(int delaySeconds, string reason);
}

public sealed class RebootScheduler
{
    private readonly ConfigService _configService;
    private readonly IClock _clock;
    private readonly IRebootExecutor _rebootExecutor;

    public RebootScheduler(ConfigService configService, IClock clock, IRebootExecutor rebootExecutor)
    {
        _configService = configService;
        _clock = clock;
        _rebootExecutor = rebootExecutor;
    }

    public RebootCheckResult CheckAndRun(AppConfig config)
    {
        var nowUtc = _clock.UtcNow;
        config.Normalize();

        if (!config.RebootEnabled)
        {
            if (config.NextRebootUtc is not null)
            {
                config.NextRebootUtc = null;
                _configService.Save(config);
            }

            return new RebootCheckResult(RebootCheckStatus.Disabled, null, "自动重启未启用");
        }

        if (config.NextRebootUtc is null)
        {
            config.NextRebootUtc = nowUtc.Add(config.RebootInterval);
            _configService.Save(config);
            return new RebootCheckResult(RebootCheckStatus.Scheduled, config.NextRebootUtc, "已创建下一次重启计划");
        }

        if (nowUtc < config.NextRebootUtc.Value)
        {
            return new RebootCheckResult(RebootCheckStatus.Waiting, config.NextRebootUtc, "等待下一次重启时间");
        }

        try
        {
            config.LastRebootRequestUtc = nowUtc;
            config.NextRebootUtc = nowUtc.Add(config.RebootInterval);
            _configService.Save(config);
            _rebootExecutor.RequestReboot(config.RebootWarningSeconds, "AutoRebootWindowsServer scheduled restart");

            return new RebootCheckResult(
                RebootCheckStatus.RebootRequested,
                config.NextRebootUtc,
                $"已请求系统在 {config.RebootWarningSeconds} 秒后重启");
        }
        catch (Exception ex)
        {
            return new RebootCheckResult(
                RebootCheckStatus.Failed,
                config.NextRebootUtc,
                "请求系统重启失败",
                ex);
        }
    }
}
