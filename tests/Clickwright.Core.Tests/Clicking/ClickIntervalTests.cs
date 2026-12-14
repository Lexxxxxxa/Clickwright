using Clickwright.Core.Clicking;

namespace Clickwright.Core.Tests.Clicking;

public class ClickIntervalTests
{
    private static TimeSpan Ms(int value) => TimeSpan.FromMilliseconds(value);

    [Fact]
    public void Constructor_DurationBelowMinimum_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ClickInterval(TimeSpan.Zero));

    [Fact]
    public void Constructor_NegativeJitter_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ClickInterval(Ms(100), Ms(-1)));

    [Fact]
    public void Next_WithoutJitter_ReturnsDuration() =>
        Assert.Equal(Ms(100), new ClickInterval(Ms(100)).Next(new Random(1)));

    [Theory]
    [InlineData(100, 20, 80, 120)]
    [InlineData(5, 50, 1, 55)]
    public void Next_WithJitter_StaysInRange(int duration, int jitter, int min, int max)
    {
        var interval = new ClickInterval(Ms(duration), Ms(jitter));
        var random = new Random(1);

        for (var i = 0; i < 1000; i++)
        {
            Assert.InRange(interval.Next(random), Ms(min), Ms(max));
        }
    }

    [Theory]
    [InlineData("0", "0", "0", "1", 1)]
    [InlineData("0", "0", "1", "0", 1_000)]
    [InlineData("1", "30", "0", "0", 5_400_000)]
    [InlineData("", "", "", "100", 100)]
    [InlineData("999999", "999999", "999999", "999999", 3_660_997_338_999)]
    public void TryParse_ValidText_ReturnsDuration(
        string hours, string minutes, string seconds, string milliseconds, long expectedMilliseconds)
    {
        Assert.True(ClickInterval.TryParse(hours, minutes, seconds, milliseconds, out var duration));
        Assert.Equal(TimeSpan.FromMilliseconds(expectedMilliseconds), duration);
    }

    [Theory]
    [InlineData("0", "0", "0", "0")]
    [InlineData("", "", "", "")]
    [InlineData("-1", "0", "0", "5")]
    [InlineData("1000000", "0", "0", "0")]
    [InlineData("0", "0", "0", "1000000")]
    [InlineData("0", "0", "0", "abc")]
    [InlineData("1.5", "0", "0", "1")]
    [InlineData(" 5", "0", "0", "1")]
    public void TryParse_InvalidText_ReturnsFalse(
        string hours, string minutes, string seconds, string milliseconds) =>
        Assert.False(ClickInterval.TryParse(hours, minutes, seconds, milliseconds, out _));
}