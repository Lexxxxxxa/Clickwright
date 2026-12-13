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
    [InlineData("1", 1)]
    [InlineData("100", 100)]
    [InlineData("1000", 1000)]
    [InlineData("86400000", 86_400_000)]
    public void TryParseMilliseconds_ValidText_ReturnsDuration(string text, int milliseconds)
    {
        Assert.True(ClickInterval.TryParseMilliseconds(text, out var duration));
        Assert.Equal(Ms(milliseconds), duration);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1.5")]
    [InlineData(" 5")]
    [InlineData("abc")]
    [InlineData("86400001")]
    [InlineData("99999999999")]
    public void TryParseMilliseconds_InvalidText_ReturnsFalse(string text) =>
        Assert.False(ClickInterval.TryParseMilliseconds(text, out _));
}