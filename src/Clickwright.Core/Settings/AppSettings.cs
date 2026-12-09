using Clickwright.Core.Actions;

namespace Clickwright.Core.Settings;

public sealed record AppSettings
{
    public static KeyAction DefaultStartStopKey { get; } = new(0x75);

    public KeyAction StartStopKey { get; init; } = DefaultStartStopKey;

    public AppTheme Theme { get; init; } = AppTheme.Midnight;

    public bool MinimizeToTray { get; init; }

    public ClickPreferences Click { get; init; } = new();

    public SequencePreferences Sequence { get; init; } = new();
}