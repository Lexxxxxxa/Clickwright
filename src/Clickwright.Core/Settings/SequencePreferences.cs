using Clickwright.Core.Actions;

namespace Clickwright.Core.Settings;

public sealed record SequencePreferences
{
    public const string NamePrefix = "Sequence";

    public const int MaxNameLength = 30;

    public string Name { get; init; } = NamePrefix + " 1";

    public KeyAction? Hotkey { get; init; }

    public List<StepData> Steps { get; init; } = [];

    public bool UntilStopped { get; init; }

    public string RepeatText { get; init; } = "1";
}