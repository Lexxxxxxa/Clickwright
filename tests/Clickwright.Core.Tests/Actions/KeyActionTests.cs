using Clickwright.Core.Actions;

namespace Clickwright.Core.Tests.Actions;

public class KeyActionTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(255)]
    public void Constructor_KeyCodeOutOfRange_Throws(int keyCode) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new KeyAction(keyCode));

    [Fact]
    public void Constructor_ValidKeyCode_StoresValues()
    {
        var action = new KeyAction(0x43, KeyModifiers.Control);

        Assert.Equal(0x43, action.KeyCode);
        Assert.Equal(KeyModifiers.Control, action.Modifiers);
    }
}