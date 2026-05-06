using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoRebootWindowsServer.Core;

public sealed class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public ConfigService(string configPath)
    {
        ConfigPath = configPath;
    }

    public string ConfigPath { get; }

    public AppConfig LoadOrCreate(DateTimeOffset nowUtc)
    {
        if (!File.Exists(ConfigPath))
        {
            var created = CreateDefault(nowUtc);
            Save(created);
            return created;
        }

        try
        {
            var json = File.ReadAllText(ConfigPath);
            var config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? CreateDefault(nowUtc);
            config.Normalize();
            EnsureInitialSchedule(config, nowUtc);
            Save(config);
            return config;
        }
        catch (JsonException)
        {
            BackupInvalidConfig();
            var created = CreateDefault(nowUtc);
            Save(created);
            return created;
        }
    }

    public void Save(AppConfig config)
    {
        config.Normalize();
        var directory = Path.GetDirectoryName(ConfigPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = $"{ConfigPath}.tmp";
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, ConfigPath, overwrite: true);
    }

    public static AppConfig CreateDefault(DateTimeOffset nowUtc)
    {
        var config = new AppConfig
        {
            RebootEnabled = false,
            RebootFrequencyValue = 24,
            RebootFrequencyUnit = RebootFrequencyUnit.Hours
        };
        EnsureInitialSchedule(config, nowUtc);
        return config;
    }

    public static void EnsureInitialSchedule(AppConfig config, DateTimeOffset nowUtc)
    {
        config.Normalize();
        if (config.RebootEnabled && config.NextRebootUtc is null)
        {
            config.NextRebootUtc = nowUtc.Add(config.RebootInterval);
        }

        if (!config.RebootEnabled)
        {
            config.NextRebootUtc = null;
        }
    }

    private void BackupInvalidConfig()
    {
        if (!File.Exists(ConfigPath))
        {
            return;
        }

        var backupPath = $"{ConfigPath}.bad-{DateTimeOffset.Now:yyyyMMddHHmmss}";
        File.Move(ConfigPath, backupPath, overwrite: true);
    }
}
