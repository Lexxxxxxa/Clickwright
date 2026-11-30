using Clickwright.Core.Actions;
using Clickwright.Core.Clicking;

namespace Clickwright.Core.Engine;

public sealed record ClickSettings
{
    public const int MaxRepeat = 1_000_000;

    public ClickSettings(
        InputAction action,
        ClickInterval interval,
        ClickMode mode = ClickMode.Single,
        int? repeat = null,
        ScreenPoint? position = null)
    {
        if (repeat is < 1 or > MaxRepeat)
        {
            throw new ArgumentOutOfRangeException(nameof(repeat));
        }

        if (position is not null && action is KeyAction)
        {
            throw new ArgumentException("A key action cannot have a position.", nameof(position));
        }

        Action = action;
        Interval = interval;
        Mode = mode;
        Repeat = repeat;
        Position = position;
    }

    public InputAction Action { get; }

    public ClickInterval Interval { get; }

    public ClickMode Mode { get; }

    /// <summary>
    /// Null means "until stopped"
    /// </summary>
    public int? Repeat { get; }

    /// <summary>
    /// Null means "at the current cursor position"
    /// </summary>
    public ScreenPoint? Position { get; }
}