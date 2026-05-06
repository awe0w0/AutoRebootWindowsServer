namespace AutoRebootWindowsServer;

internal sealed record AppCommandLineOptions(bool Startup, bool Minimized)
{
    public static AppCommandLineOptions Parse(string[] args)
    {
        var startup = args.Any(IsStartupArg);
        var minimized = startup || args.Any(arg =>
            arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase) ||
            arg.Equals("/minimized", StringComparison.OrdinalIgnoreCase));

        return new AppCommandLineOptions(startup, minimized);
    }

    private static bool IsStartupArg(string arg)
    {
        return arg.Equals("--startup", StringComparison.OrdinalIgnoreCase) ||
               arg.Equals("/startup", StringComparison.OrdinalIgnoreCase);
    }
}
