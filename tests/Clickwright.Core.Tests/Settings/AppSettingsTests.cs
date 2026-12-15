using Clickwright.Core.Actions;
using Clickwright.Core.Settings;

namespace Clickwright.Core.Tests.Settings;

public sealed class AppSettingsTests
{
    [Fact]
    public void Wraps_the_old_single_sequence_into_the_list()
    {
        var settings = new AppSettings
        {
            Sequence = new SequencePreferences { RepeatText = "5", UntilStopped = true }
        }.Normalized();

        var sequence = Assert.Single(settings.Sequences);
        Assert.Equal("Sequence 1", sequence.Name);
        Assert.Equal("5", sequence.RepeatText);
        Assert.True(sequence.UntilStopped);
        Assert.Null(settings.Sequence);
    }

    [Fact]
    public void Adds_an_empty_sequence_when_there_is_none()
    {
        var settings = new AppSettings().Normalized();

        var sequence = Assert.Single(settings.Sequences);
        Assert.Equal("Sequence 1", sequence.Name);
        Assert.Empty(sequence.Steps);
    }

    [Fact]
    public void Keeps_the_list_and_ignores_the_old_sequence()
    {
        var settings = new AppSettings
        {
            Sequences = [new SequencePreferences { Name = "SequenceNew" }, new SequencePreferences { Name = "SequenceNew2" }],
            Sequence = new SequencePreferences { Name = "SequenceOld" }
        }.Normalized();

        Assert.Equal(["SequenceNew", "SequenceNew2"], settings.Sequences.Select(item => item.Name));
        Assert.Null(settings.Sequence);
    }

    [Theory]
    [InlineData(-3, 0)]
    [InlineData(1, 1)]
    [InlineData(7, 1)]
    public void Keeps_the_selected_index_inside_the_list(int selected, int expected)
    {
        var settings = new AppSettings
        {
            Sequences = [new SequencePreferences(), new SequencePreferences()],
            SelectedSequence = selected
        }.Normalized();

        Assert.Equal(expected, settings.SelectedSequence);
    }

    [Fact]
    public void Fixes_blank_and_long_names()
    {
        var longName = new string('a', 50);
        var settings = new AppSettings
        {
            Sequences =
            [
                new SequencePreferences { Name = "   " },
                new SequencePreferences { Name = "  SequenceNew  " },
                new SequencePreferences { Name = longName }
            ]
        }.Normalized();

        Assert.Equal("Sequence 1", settings.Sequences[0].Name);
        Assert.Equal("SequenceNew", settings.Sequences[1].Name);
        Assert.Equal(SequencePreferences.MaxNameLength, settings.Sequences[2].Name.Length);
    }

    [Fact]
    public void Limits_the_number_of_sequences()
    {
        var settings = new AppSettings
        {
            Sequences = [.. Enumerable.Range(1, 30).Select(_ => new SequencePreferences())]
        }.Normalized();

        Assert.Equal(AppSettings.MaxSequences, settings.Sequences.Count);
    }

    [Fact]
    public void Keeps_different_hotkeys()
    {
        var settings = new AppSettings
        {
            Sequences =
            [
                new SequencePreferences { Hotkey = new KeyAction(0x70) },
                new SequencePreferences { Hotkey = new KeyAction(0x71) }
            ]
        }.Normalized();

        Assert.Equal(new KeyAction(0x70), settings.Sequences[0].Hotkey);
        Assert.Equal(new KeyAction(0x71), settings.Sequences[1].Hotkey);
    }

    [Fact]
    public void Keeps_only_the_first_of_two_equal_hotkeys()
    {
        var settings = new AppSettings
        {
            Sequences =
            [
                new SequencePreferences { Hotkey = new KeyAction(0x70) },
                new SequencePreferences { Hotkey = new KeyAction(0x70) }
            ]
        }.Normalized();

        Assert.Equal(new KeyAction(0x70), settings.Sequences[0].Hotkey);
        Assert.Null(settings.Sequences[1].Hotkey);
    }

    [Fact]
    public void Drops_a_hotkey_used_by_the_start_stop_or_record_key()
    {
        var settings = new AppSettings
        {
            Sequences =
            [
                new SequencePreferences { Hotkey = AppSettings.DefaultStartStopKey },
                new SequencePreferences { Hotkey = AppSettings.DefaultRecordKey }
            ]
        }.Normalized();

        Assert.All(settings.Sequences, item => Assert.Null(item.Hotkey));
    }
}