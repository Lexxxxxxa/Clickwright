namespace Clickwright.Core.Settings;

public sealed record SequencePreferences
{
    public List<StepData> Steps { get; init; } = [];

    public bool UntilStopped { get; init; }

    public string RepeatText { get; init; } = "1";
}