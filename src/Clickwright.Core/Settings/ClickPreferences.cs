using Clickwright.Core.Actions;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Settings;

/// <summary>
/// The Click tab as the user left it. Texts are stored as typed and checked again on start
/// </summary>
public sealed record ClickPreferences
{
    public string HoursText { get; init; } = "0";

    public string MinutesText { get; init; } = "0";

    public string SecondsText { get; init; } = "0";

    public string MillisecondsText { get; init; } = "100";

    public bool UseKeyboard { get; init; }

    public string MouseAction { get; init; } = "Left";

    public KeyAction? Key { get; init; }

    public ClickMode Mode { get; init; } = ClickMode.Single;

    public bool UntilStopped { get; init; }

    public string RepeatText { get; init; } = "10";

    public bool UseFixedPoint { get; init; }

    public string XText { get; init; } = "0";

    public string YText { get; init; } = "0";
}