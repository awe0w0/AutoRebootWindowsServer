namespace AutoRebootWindowsServer.Core;

public static class ConfigPathResolver
{
    private const string ConfigArgumentPrefix = "--config=";

    public static string Resolve(string[] args)
    {
        var explicitPath = args
            .FirstOrDefault(arg => arg.StartsWith(ConfigArgumentPrefix, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return Path.GetFullPath(explicitPath[ConfigArgumentPrefix.Length..].Trim('"'));
        }

        var environmentPath = Environment.GetEnvironmentVariable("AUTO_REBOOT_SERVER_CONFIG");
        if (!string.IsNullOrWhiteSpace(environmentPath))
        {
            return Path.GetFullPath(environmentPath);
        }

        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        if (string.IsNullOrWhiteSpace(programData))
        {
            programData = AppContext.BaseDirectory;
        }

        return Path.Combine(programData, "AutoRebootWindowsServer", "config.json");
    }
}
