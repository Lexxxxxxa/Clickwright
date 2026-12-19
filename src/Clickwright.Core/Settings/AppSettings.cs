using Clickwright.Core.Actions;
using System.Globalization;
using System.Text.Json.Serialization;

namespace Clickwright.Core.Settings;

public sealed record AppSettings
{
    public const int MaxSequences = 20;

    public static KeyAction DefaultStartStopKey { get; } = new(0x75);

    public static KeyAction DefaultRecordKey { get; } = new(0x77);

    public KeyAction StartStopKey { get; init; } = DefaultStartStopKey;

    public KeyAction RecordKey { get; init; } = DefaultRecordKey;

    public AppTheme Theme { get; init; } = AppTheme.Midnight;

    public bool MinimizeToTray { get; init; }

    public AppLanguage? Language { get; init; }

    public bool RecordMovement { get; init; }

    public bool PanelOpen { get; init; }

    [JsonIgnore]
    public AppLanguage EffectiveLanguage =>
        Language ?? LanguageDetector.FromCulture(CultureInfo.CurrentUICulture);

    public ClickPreferences Click { get; init; } = new();

    public List<SequencePreferences> Sequences { get; init; } = [];

    public int SelectedSequence { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SequencePreferences? Sequence { get; init; }

    public AppSettings Normalized()
    {
        var sequences = (Sequences ?? [])
            .Where(item => item?.Steps != null)
            .Take(MaxSequences)
            .ToList();

        if (sequences.Count == 0)
        {
            sequences.Add(Sequence is { Steps: not null } ? Sequence : new SequencePreferences());
        }

        var takenKeys = new HashSet<KeyAction> { StartStopKey, RecordKey };

        for (var i = 0; i < sequences.Count; i++)
        {
            var hotkey = sequences[i].Hotkey;

            if (hotkey != null && !takenKeys.Add(hotkey))
            {
                hotkey = null;
            }

            sequences[i] = sequences[i] with { Name = CleanName(sequences[i].Name, i), Hotkey = hotkey };
        }

        return this with
        {
            Sequences = sequences,
            SelectedSequence = Math.Clamp(SelectedSequence, 0, sequences.Count - 1),
            Sequence = null
        };
    }

    private static string CleanName(string? name, int index)
    {
        var trimmed = name?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return $"{SequencePreferences.NamePrefix} {index + 1}";
        }

        return trimmed.Length > SequencePreferences.MaxNameLength
            ? trimmed[..SequencePreferences.MaxNameLength]
            : trimmed;
    }
}