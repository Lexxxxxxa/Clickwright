using System.Globalization;

namespace Clickwright.Core.Clicking;

public sealed record ClickInterval
{
    public static readonly TimeSpan Minimum = TimeSpan.FromMilliseconds(1);

    public static readonly TimeSpan Maximum = TimeSpan.FromHours(24);

    public ClickInterval(TimeSpan duration, TimeSpan jitter = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, Minimum);
        ArgumentOutOfRangeException.ThrowIfLessThan(jitter, TimeSpan.Zero);

        Duration = duration;
        Jitter = jitter;
    }

    public TimeSpan Duration { get; }

    public TimeSpan Jitter { get; }

    public static bool TryParseMilliseconds(string text, out TimeSpan duration)
    {
        duration = default;

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds))
        {
            return false;
        }

        var value = TimeSpan.FromMilliseconds(milliseconds);

        if (value < Minimum || value > Maximum)
        {
            return false;
        }

        duration = value;
        return true;
    }

    public TimeSpan Next(Random random)
    {
        if (Jitter == TimeSpan.Zero)
        {
            return Duration;
        }

        var offset = (long)((random.NextDouble() * 2 - 1) * Jitter.Ticks);
        return TimeSpan.FromTicks(Math.Max(Minimum.Ticks, Duration.Ticks + offset));
    }
}