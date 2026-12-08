using Clickwright.Core.Actions;

namespace Clickwright.Core.Settings;

public sealed record StepData
{
    public string Type { get; init; } = "";

    public MouseButton Button { get; init; }

    public int? X { get; init; }

    public int? Y { get; init; }

    public KeyAction? Key { get; init; }

    public int Milliseconds { get; init; }
}