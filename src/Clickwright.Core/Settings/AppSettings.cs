using Clickwright.Core.Actions;
using System.Globalization;
using System.Text.Json.Serialization;

namespace Clickwright.Core.Settings;

public sealed record AppSettings
{
    public static KeyAction DefaultStartStopKey { get; } = new(0x75);

    public static KeyAction DefaultRecordKey { get; } = new(0x77);

    public KeyAction StartStopKey { get; init; } = DefaultStartStopKey;

    public KeyAction RecordKey { get; init; } = DefaultRecordKey;

    public AppTheme Theme { get; init; } = AppTheme.Midnight;

    public bool MinimizeToTray { get; init; }

    public AppLanguage? Language { get; init; }

    [JsonIgnore]
    public AppLanguage EffectiveLanguage =>
        Language ?? LanguageDetector.FromCulture(CultureInfo.CurrentUICulture);

    public ClickPreferences Click { get; init; } = new();

    public SequencePreferences Sequence { get; init; } = new();
}