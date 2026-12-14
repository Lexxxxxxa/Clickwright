using System.Globalization;

namespace Clickwright.Core.Clicking;

public sealed record ClickInterval
{
    public const int MaxPart = 999_999;

    public static readonly TimeSpan Minimum = TimeSpan.FromMilliseconds(1);

    public ClickInterval(TimeSpan duration, TimeSpan jitter = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, Minimum);
        ArgumentOutOfRangeException.ThrowIfLessThan(jitter, TimeSpan.Zero);

        Duration = duration;
        Jitter = jitter;
    }

    public TimeSpan Duration { get; }

    public TimeSpan Jitter { get; }

    public static bool TryParse(
        string? hours, string? minutes, string? seconds, string? milliseconds, out TimeSpan duration)
    {
        duration = default;

        if (!TryReadPart(hours, out var h)
            || !TryReadPart(minutes, out var m)
            || !TryReadPart(seconds, out var s)
            || !TryReadPart(milliseconds, out var ms))
        {
            return false;
        }

        var value = TimeSpan.FromMilliseconds(h * 3_600_000L + m * 60_000L + s * 1_000L + ms);

        if (value < Minimum)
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

    private static bool TryReadPart(string? text, out int value)
    {
        if (string.IsNullOrEmpty(text))
        {
            value = 0;
            return true;
        }

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value)
            && value <= MaxPart;
    }
}