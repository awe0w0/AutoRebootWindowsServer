using System.Text.Json.Serialization;

namespace AutoRebootWindowsServer.Core;

public enum RebootFrequencyUnit
{
    Minutes = 0,
    Hours = 1,
    Days = 2
}

public sealed class AppConfig
{
    public bool RebootEnabled { get; set; }

    public int RebootFrequencyValue { get; set; } = 24;

    public RebootFrequencyUnit RebootFrequencyUnit { get; set; } = RebootFrequencyUnit.Hours;

    public int RebootWarningSeconds { get; set; } = 60;

    public DateTimeOffset? NextRebootUtc { get; set; }

    public DateTimeOffset? LastRebootRequestUtc { get; set; }

    public List<string> StartupExecutables { get; set; } = [];

    [JsonIgnore]
    public TimeSpan RebootInterval
    {
        get
        {
            var value = Math.Clamp(RebootFrequencyValue, 1, 3650);
            return RebootFrequencyUnit switch
            {
                RebootFrequencyUnit.Minutes => TimeSpan.FromMinutes(value),
                RebootFrequencyUnit.Hours => TimeSpan.FromHours(value),
                RebootFrequencyUnit.Days => TimeSpan.FromDays(value),
                _ => TimeSpan.FromHours(value)
            };
        }
    }

    public void Normalize()
    {
        RebootFrequencyValue = Math.Clamp(RebootFrequencyValue, 1, 3650);

        if (!Enum.IsDefined(RebootFrequencyUnit))
        {
            RebootFrequencyUnit = RebootFrequencyUnit.Hours;
        }

        RebootWarningSeconds = Math.Clamp(RebootWarningSeconds, 0, 3600);
        StartupExecutables = StartupExecutables
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => path.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public string FrequencyText()
    {
        var unit = RebootFrequencyUnit switch
        {
            RebootFrequencyUnit.Minutes => "分钟",
            RebootFrequencyUnit.Hours => "小时",
            RebootFrequencyUnit.Days => "天",
            _ => "小时"
        };

        return $"{RebootFrequencyValue} {unit}";
    }
}
