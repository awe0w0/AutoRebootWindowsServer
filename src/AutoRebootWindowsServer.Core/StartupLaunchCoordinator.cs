namespace AutoRebootWindowsServer.Core;

public sealed record LaunchAttempt(string Path, bool Success, string Message);

public interface IStartupExecutableLauncher
{
    void Launch(string executablePath);
}

public sealed class StartupLaunchCoordinator
{
    private readonly IStartupExecutableLauncher _launcher;

    public StartupLaunchCoordinator(IStartupExecutableLauncher launcher)
    {
        _launcher = launcher;
    }

    public IReadOnlyList<LaunchAttempt> LaunchConfiguredExecutables(AppConfig config)
    {
        config.Normalize();
        var results = new List<LaunchAttempt>();

        foreach (var executable in config.StartupExecutables)
        {
            try
            {
                _launcher.Launch(executable);
                results.Add(new LaunchAttempt(executable, true, "已启动"));
            }
            catch (Exception ex)
            {
                results.Add(new LaunchAttempt(executable, false, ex.Message));
            }
        }

        return results;
    }
}
