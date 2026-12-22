using Clickwright.App.Controls;
using Clickwright.App.Localization;
using Clickwright.App.Services;
using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;
using Clickwright.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Clickwright.App.ViewModels;

public partial class SequenceViewModel(
    IPointPicker pointPicker, IInputRecorder inputRecorder, SettingsViewModel settings, IHotkeys hotkeys)
    : ObservableObject
{
    private SequenceRecorder? _recorder;

    private PathRecorder? _pathRecorder;

    private readonly Dictionary<StepItem, PathStep> _straightened = [];

    private IReadOnlyList<PathPoint> _pathSource = [];

    private bool _loadingPath;

    private int _nextHotkeyId = HotkeyIds.FirstSequence;

    public event Action? Changed;

    public IReadOnlyList<Option<StepKind>> Kinds { get; } =
    [
        new(StepKind.Click, "Kind.Click"),
        new(StepKind.Key, "Kind.Key"),
        new(StepKind.Pause, "Kind.Pause"),
        new(StepKind.Move, "Kind.Move")
    ];

    public IReadOnlyList<Option<MouseButton>> Buttons { get; } =
    [
        new(MouseButton.Left, "Button.Left"),
        new(MouseButton.Right, "Button.Right"),
        new(MouseButton.Middle, "Button.Middle"),
        new(MouseButton.Back, "Button.Back"),
        new(MouseButton.Forward, "Button.Forward")
    ];

    public IReadOnlyList<Option<bool>> PositionOptions { get; } =
    [
        new(false, "Position.Cursor"),
        new(true, "Position.Fixed")
    ];

    public IReadOnlyList<Option<bool>> RepeatOptions { get; } =
    [
        new(false, "Seq.Times"),
        new(true, "Seq.Forever")
    ];
    public IReadOnlyList<Option<bool>> MoveModes { get; } =
    [
        new(false, "Move.Straight"),
            new(true, "Move.Exact")
    ];

    public ObservableCollection<SequenceItem> Sequences { get; } = [];

    public ObservableCollection<StepItem> Steps { get; } = [];

    [ObservableProperty]
    public partial SequenceItem? SelectedSequence { get; set; }

    [ObservableProperty]
    public partial bool IsRenaming { get; set; }

    [ObservableProperty]
    public partial string EditName { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsClick))]
    [NotifyPropertyChangedFor(nameof(IsKey))]
    [NotifyPropertyChangedFor(nameof(IsPause))]
    [NotifyPropertyChangedFor(nameof(IsMove))]
    [NotifyPropertyChangedFor(nameof(IsStraightMove))]
    [NotifyPropertyChangedFor(nameof(IsExactMove))]
    public partial StepKind Kind { get; set; } = StepKind.Click;

    [ObservableProperty]
    public partial MouseButton Button { get; set; } = MouseButton.Left;

    [ObservableProperty]
    public partial bool UseFixedPoint { get; set; }

    [ObservableProperty]
    public partial string XText { get; set; } = "0";

    [ObservableProperty]
    public partial string YText { get; set; } = "0";

    [ObservableProperty]
    public partial KeyAction? Key { get; set; }

    [ObservableProperty]
    public partial string PauseText { get; set; } = "500";

    [ObservableProperty]
    public partial string MoveText { get; set; } = "400";

    [ObservableProperty]
    public partial string FormError { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditRepeatCount))]
    public partial bool UntilStopped { get; set; }

    [ObservableProperty]
    public partial string RepeatText { get; set; } = "1";

    [ObservableProperty]
    public partial bool IsRecording { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedPath))]
    [NotifyPropertyChangedFor(nameof(HasSelectedPath))]
    [NotifyPropertyChangedFor(nameof(CanRestorePath))]
    public partial StepItem? SelectedStep { get; set; }

    [ObservableProperty]
    public partial int PathDetail { get; set; } = 100;

    [ObservableProperty]
    public partial string PathDurationText { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStraightMove))]
    [NotifyPropertyChangedFor(nameof(IsExactMove))]
    public partial bool ExactMove { get; set; }

    [ObservableProperty]
    public partial bool IsRecordingPath { get; set; }

    public bool IsClick => Kind == StepKind.Click;

    public bool IsKey => Kind == StepKind.Key;

    public bool IsPause => Kind == StepKind.Pause;

    public IReadOnlyList<PathPoint>? SelectedPath => (SelectedStep?.Step as PathStep)?.Points;

    public bool HasSelectedPath => SelectedPath != null;

    public bool CanRestorePath => SelectedStep != null && _straightened.ContainsKey(SelectedStep);

    public bool IsMove => Kind == StepKind.Move;

    public bool IsStraightMove => IsMove && !ExactMove;

    public bool IsExactMove => IsMove && ExactMove;

    public bool CanEditRepeatCount => !UntilStopped;

    public int SelectedIndex => SelectedSequence == null ? 0 : Sequences.IndexOf(SelectedSequence);

    public KeyAction? Hotkey
    {
        get => SelectedSequence?.Hotkey;
        set => ChangeHotkey(value);
    }

    public string RecordButtonText => IsRecording
        ? Loc.Format("Seq.StopRecord", settings.RecordKeyName)
        : Loc.Get("Seq.Record");
    partial void OnIsRecordingChanged(bool value) => OnPropertyChanged(nameof(RecordButtonText));

    partial void OnSelectedSequenceChanging(SequenceItem? oldValue, SequenceItem? newValue)
    {
        StopRecording();
        IsRenaming = false;

        if (oldValue != null)
        {
            oldValue.Data = ReadCurrent();
        }
    }

    partial void OnSelectedSequenceChanged(SequenceItem? value)
    {
        if (value != null)
        {
            ShowSequence(value.Data);
        }

        OnPropertyChanged(nameof(Hotkey));
        RaiseChanged();
    }

    partial void OnUntilStoppedChanged(bool value) => RaiseChanged();

    partial void OnRepeatTextChanged(string value) => RaiseChanged();

    partial void OnSelectedStepChanged(StepItem? value)
    {
        if (value?.Step is PathStep path)
        {
            LoadPath(path);
        }
    }

    partial void OnPathDetailChanged(int value) => RebuildPath();

    partial void OnPathDurationTextChanged(string value) => RebuildPath();

    public bool TryCreateSettings(
        [NotNullWhen(true)] out SequenceSettings? settings, out string error)
    {
        settings = null;

        if (Steps.Count == 0)
        {
            error = Loc.Get("Err.NoSteps");
            return false;
        }

        int? repeat = null;

        if (!UntilStopped)
        {
            if (!int.TryParse(RepeatText, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
                || count < 1 || count > ClickSettings.MaxRepeat)
            {
                error = Loc.Get("Err.Repeat");
                return false;
            }

            repeat = count;
        }

        settings = new SequenceSettings([.. Steps.Select(item => item.Step)], repeat);
        error = "";
        return true;
    }

    public IReadOnlyList<SequencePreferences> ToPreferencesList()
    {
        SelectedSequence?.Data = ReadCurrent();

        return [.. Sequences.Select(item => item.ToPreferences())];
    }

    public void Restore(IReadOnlyList<SequencePreferences> sequences, int selected)
    {
        Steps.CollectionChanged += (_, _) => RaiseChanged();
        Sequences.CollectionChanged += (_, _) => RaiseChanged();

        Sequences.Clear();

        foreach (var data in sequences)
        {
            Sequences.Add(new SequenceItem(data, _nextHotkeyId++));
        }

        SelectedSequence = Sequences[selected];
        UpdateSequenceKeys();
        NotifySequenceCommands();
    }

    public void RegisterHotkeys()
    {
        foreach (var item in Sequences)
        {
            if (item.Hotkey is { } key && !hotkeys.TryRegister(item.HotkeyId, key))
            {
                item.Hotkey = null;
                settings.ErrorMessage = Taken(key);
            }
        }

        UpdateSequenceKeys();
        OnPropertyChanged(nameof(Hotkey));
    }

    public bool SelectByHotkeyId(int id)
    {
        var item = Sequences.FirstOrDefault(entry => entry.HotkeyId == id);

        if (item == null)
        {
            return false;
        }

        SelectedSequence = item;
        return true;
    }

    public void StopRecording(bool dropLastInput = false)
    {
        if (_pathRecorder != null)
        {
            FinishMovePath();
            return;
        }

        var recorder = _recorder;
        _recorder = null;

        if (recorder == null)
        {
            return;
        }

        inputRecorder.Stop();
        IsRecording = false;

        if (dropLastInput)
        {
            recorder.DropLast();
        }

        foreach (var step in recorder.Steps)
        {
            var item = MakeItem(step);

            if (item != null)
            {
                Steps.Add(item);
            }
        }
    }

    public void RefreshLanguage()
    {
        OptionList.RefreshAll(Kinds, Buttons, PositionOptions, RepeatOptions, MoveModes);
        OnPropertyChanged(nameof(RecordButtonText));
        FormError = "";

        foreach (var item in Steps)
        {
            var fresh = MakeItem(item.Step);

            if (fresh != null)
            {
                item.Description = fresh.Description;
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanAddSequence))]
    private void AddSequence()
    {
        var item = new SequenceItem(
            new SequencePreferences { Name = NextSequenceName() }, _nextHotkeyId++);
        Sequences.Add(item);
        SelectedSequence = item;
        NotifySequenceCommands();
        RenameSequence();
    }

    [RelayCommand]
    private void RenameSequence()
    {
        if (SelectedSequence == null)
        {
            return;
        }

        EditName = SelectedSequence.Name;
        IsRenaming = true;
    }

    [RelayCommand]
    private void ConfirmRename()
    {
        var name = EditName.Trim();

        if (SelectedSequence != null && name.Length > 0)
        {
            SelectedSequence.Name = name.Length > SequencePreferences.MaxNameLength
                ? name[..SequencePreferences.MaxNameLength]
                : name;
        }

        IsRenaming = false;
        RaiseChanged();
    }

    [RelayCommand]
    private void CancelRename() => IsRenaming = false;

    [RelayCommand(CanExecute = nameof(CanDeleteSequence))]
    private void DeleteSequence()
    {
        if (SelectedSequence == null)
        {
            return;
        }

        var removed = SelectedSequence;
        var index = Sequences.IndexOf(removed);
        SelectedSequence = Sequences[index == 0 ? 1 : index - 1];
        Sequences.Remove(removed);
        hotkeys.Unregister(removed.HotkeyId);
        UpdateSequenceKeys();
        NotifySequenceCommands();
    }

    [RelayCommand]
    private void ClearHotkey() => Hotkey = null;

    private bool CanAddSequence() => Sequences.Count < AppSettings.MaxSequences;

    private bool CanDeleteSequence() => Sequences.Count > 1;

    [RelayCommand]
    private void ToggleMoveRecording()
    {
        if (IsRecordingPath)
        {
            StopRecording();
            return;
        }

        if (IsRecording)
        {
            return;
        }

        if (Steps.Count >= SequenceSettings.MaxSteps)
        {
            FormError = Loc.Format("Err.TooManySteps", SequenceSettings.MaxSteps);
            return;
        }

        var recorder = new PathRecorder(TimeProvider.System);
        _pathRecorder = recorder;

        try
        {
            inputRecorder.Start(
                settings.RecordKey,
                (_, _) => { },
                (_, _, _) => { },
                recorder.Move,
                () => StopRecording());
        }
        catch (Win32Exception exception)
        {
            _pathRecorder = null;
            FormError = Loc.Format("Err.RecordStart", exception.Message);
            return;
        }

        FormError = "";
        IsRecordingPath = true;
    }

    private void FinishMovePath()
    {
        var recorder = _pathRecorder;
        _pathRecorder = null;
        inputRecorder.Stop();
        IsRecordingPath = false;

        if (recorder?.Build() is { } path)
        {
            var item = MakePathItem(path);
            Steps.Add(item);
            SelectedStep = item;
            settings.PanelOpen = true;
            FormError = "";
        }
        else
        {
            FormError = Loc.Get("Err.NoMovement");
        }
    }

    [RelayCommand]
    private void ToggleRecording()
    {
        if (IsRecording)
        {
            StopRecording();
            return;
        }

        var freePlaces = SequenceSettings.MaxSteps - Steps.Count;

        if (freePlaces < 1)
        {
            FormError = Loc.Format("Err.TooManySteps", SequenceSettings.MaxSteps);
            return;
        }

        _recorder = new SequenceRecorder(TimeProvider.System, freePlaces, settings.RecordMovement);

        try
        {
            inputRecorder.Start(
                settings.RecordKey, OnRecordedInput, OnRecordedMouse, OnRecordedMove, () => StopRecording());
        }
        catch (Win32Exception exception)
        {
            _recorder = null;
            FormError = Loc.Format("Err.RecordStart", exception.Message);
            return;
        }

        FormError = "";
        IsRecording = true;
    }

    private void OnRecordedInput(InputAction action, ScreenPoint? position)
    {
        if (action is KeyAction key && key == settings.StartStopKey)
        {
            return;
        }

        _recorder?.Add(action, position);

        if (_recorder is { IsFull: true })
        {
            StopRecording();
        }
    }

    private void OnRecordedMouse(MouseButton button, ScreenPoint position, bool isDown)
    {
        if (isDown)
        {
            _recorder?.Press(button, position);
        }
        else
        {
            _recorder?.Release(button, position);
        }

        if (_recorder is { IsFull: true })
        {
            StopRecording();
        }
    }

    private void OnRecordedMove(ScreenPoint position) => _recorder?.Move(position);

    [RelayCommand]
    private void AddStep()
    {
        if (Steps.Count >= SequenceSettings.MaxSteps)
        {
            FormError = Loc.Format("Err.TooManySteps", SequenceSettings.MaxSteps);
            return;
        }

        if (Kind == StepKind.Move && ExactMove)
        {
            ToggleMoveRecording();
            return;
        }

        StepItem? item;

        if (Kind == StepKind.Click)
        {
            item = CreateClickStep();
        }
        else if (Kind == StepKind.Key)
        {
            item = CreateKeyStep();
        }
        else if (Kind == StepKind.Move)
        {
            item = CreateMoveStep();
        }
        else
        {
            item = CreatePauseStep();
        }

        if (item == null)
        {
            return;
        }

        Steps.Add(item);
        FormError = "";
    }

    [RelayCommand]
    private void RemoveStep(StepItem item) => Steps.Remove(item);

    [RelayCommand]
    private void RemoveSelectedStep()
    {
        if (SelectedStep != null)
        {
            Steps.Remove(SelectedStep);
        }
    }

    [RelayCommand]
    private void MakeStraight()
    {
        if (SelectedStep is not { Step: PathStep path } item)
        {
            return;
        }

        var straight = PathEditor.Straighten(path);
        _straightened[item] = path;
        item.Step = straight;
        item.Description = DescribeMove(straight);
        NotifyPathChanged();
    }

    [RelayCommand]
    private void RestorePath()
    {
        if (SelectedStep is not { } item || !_straightened.Remove(item, out var path))
        {
            return;
        }

        item.Step = path;
        item.Description = DescribePath(path);
        LoadPath(path);
        NotifyPathChanged();
    }

    [RelayCommand]
    private void ClearSteps()
    {
        Steps.Clear();
        FormError = "";
    }

    [RelayCommand]
    private void PickPoint()
    {
        if (pointPicker.Pick() is { } point)
        {
            XText = point.X.ToString(CultureInfo.InvariantCulture);
            YText = point.Y.ToString(CultureInfo.InvariantCulture);
        }
    }

    private void ChangeHotkey(KeyAction? key)
    {
        var item = SelectedSequence;

        if (item == null || key == item.Hotkey)
        {
            return;
        }

        if (key == null)
        {
            hotkeys.Unregister(item.HotkeyId);
            item.Hotkey = null;
            FormError = "";
            UpdateSequenceKeys();
            OnPropertyChanged(nameof(Hotkey));
            RaiseChanged();
            return;
        }

        if (KeyText.IsModifier(System.Windows.Input.KeyInterop.KeyFromVirtualKey(key.KeyCode)))
        {
            RevertHotkey();
            return;
        }

        var taken = key == settings.StartStopKey
            || key == settings.RecordKey
            || Sequences.Any(other => other != item && other.Hotkey == key);

        if (taken || !hotkeys.TryRegister(item.HotkeyId, key))
        {
            FormError = Taken(key);
            RevertHotkey();
            return;
        }

        item.Hotkey = key;
        FormError = "";
        UpdateSequenceKeys();
        OnPropertyChanged(nameof(Hotkey));
        RaiseChanged();
    }

    private void RevertHotkey() =>
        SynchronizationContext.Current?.Post(_ => OnPropertyChanged(nameof(Hotkey)), null);

    private void UpdateSequenceKeys() =>
        settings.SequenceKeys = [.. Sequences.Select(item => item.Hotkey).OfType<KeyAction>()];

    private void RaiseChanged() => Changed?.Invoke();

    private void NotifySequenceCommands()
    {
        AddSequenceCommand.NotifyCanExecuteChanged();
        DeleteSequenceCommand.NotifyCanExecuteChanged();
    }

    private string NextSequenceName()
    {
        for (var number = Sequences.Count + 1; ; number++)
        {
            var name = $"{SequencePreferences.NamePrefix} {number}";

            if (!Sequences.Any(item => item.Name == name))
            {
                return name;
            }
        }
    }

    private SequencePreferences ReadCurrent()
    {
        var data = Steps
            .Select(item => StepDataMapper.ToData(item.Step))
            .OfType<StepData>()
            .ToList();

        return new SequencePreferences
        {
            Steps = data,
            UntilStopped = UntilStopped,
            RepeatText = RepeatText
        };
    }

    private void ShowSequence(SequencePreferences preferences)
    {
        _straightened.Clear();
        Steps.Clear();

        foreach (var data in preferences.Steps.Take(SequenceSettings.MaxSteps))
        {
            var item = ReadStep(data);

            if (item != null)
            {
                Steps.Add(item);
            }
        }

        UntilStopped = preferences.UntilStopped;
        RepeatText = preferences.RepeatText;
        FormError = "";
    }

    private StepItem? CreateClickStep()
    {
        ScreenPoint? position = null;

        if (UseFixedPoint)
        {
            var styles = NumberStyles.AllowLeadingSign;

            if (!int.TryParse(XText, styles, CultureInfo.InvariantCulture, out var x) ||
                !int.TryParse(YText, styles, CultureInfo.InvariantCulture, out var y))
            {
                FormError = Loc.Get("Err.Coordinates");
                return null;
            }

            position = new ScreenPoint(x, y);
        }

        return MakeClickItem(Button, position);
    }

    private StepItem? CreateKeyStep()
    {
        if (Key == null)
        {
            FormError = Loc.Get("Err.ChooseKey");
            return null;
        }

        return MakeKeyItem(Key);
    }

    private StepItem? CreatePauseStep()
    {
        var maxMilliseconds = (int)PauseStep.Maximum.TotalMilliseconds;

        if (!int.TryParse(PauseText, NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds) ||
            milliseconds < 1 ||
            milliseconds > maxMilliseconds)
        {
            FormError = Loc.Format("Err.Pause", maxMilliseconds);
            return null;
        }

        return MakePauseItem(milliseconds);
    }

    private StepItem? CreateMoveStep()
    {
        var styles = NumberStyles.AllowLeadingSign;

        if (!int.TryParse(XText, styles, CultureInfo.InvariantCulture, out var x) ||
            !int.TryParse(YText, styles, CultureInfo.InvariantCulture, out var y))
        {
            FormError = Loc.Get("Err.Coordinates");
            return null;
        }

        var maxMilliseconds = (int)PauseStep.Maximum.TotalMilliseconds;

        if (!int.TryParse(MoveText, NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds) ||
            milliseconds < 1 ||
            milliseconds > maxMilliseconds)
        {
            FormError = Loc.Format("Err.MoveTime", maxMilliseconds);
            return null;
        }

        var step = new MoveStep(new ScreenPoint(x, y), TimeSpan.FromMilliseconds(milliseconds));
        return MakeMoveItem(step);
    }
    private void RebuildPath()
    {
        if (_loadingPath || SelectedStep is not { Step: PathStep } item)
        {
            return;
        }

        var maxMilliseconds = (int)PauseStep.Maximum.TotalMilliseconds;

        if (!int.TryParse(PathDurationText, NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds) ||
            milliseconds < 1 ||
            milliseconds > maxMilliseconds)
        {
            return;
        }

        var thinned = PathEditor.Thin(_pathSource, PathDetail);
        var step = new PathStep(PathEditor.Stretch(thinned, TimeSpan.FromMilliseconds(milliseconds)));

        item.Step = step;
        item.Description = DescribePath(step);
        OnPropertyChanged(nameof(SelectedPath));
        RaiseChanged();
    }

    private void LoadPath(PathStep path)
    {
        _loadingPath = true;
        _pathSource = path.Points;
        PathDetail = 100;
        PathDurationText = ((int)path.Duration.TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
        _loadingPath = false;
    }

    private void NotifyPathChanged()
    {
        OnPropertyChanged(nameof(SelectedPath));
        OnPropertyChanged(nameof(HasSelectedPath));
        OnPropertyChanged(nameof(CanRestorePath));
        RaiseChanged();
    }

    private StepItem? ReadStep(StepData data)
    {
        var step = StepDataMapper.FromData(data);

        return step == null ? null : MakeItem(step);
    }

    private StepItem? MakeItem(SequenceStep step)
    {
        if (step is PauseStep pause)
        {
            return MakePauseItem((int)pause.Duration.TotalMilliseconds);
        }

        if (step is MoveStep move)
        {
            return MakeMoveItem(move);
        }

        if (step is PathStep path)
        {
            return MakePathItem(path);
        }

        if (step is ActionStep action)
        {
            if (action.Action is MouseButtonAction mouse)
            {
                return MakeClickItem(mouse.Button, action.Position);
            }

            if (action.Action is KeyAction key)
            {
                return MakeKeyItem(key);
            }
        }

        return null;
    }

    private StepItem MakeClickItem(MouseButton button, ScreenPoint? position)
    {
        var buttonName = Buttons.First(option => option.Value == button).Label;
        var placeName = Loc.Get("Step.Cursor");

        if (position != null)
        {
            placeName = $"{position.Value.X}, {position.Value.Y}";
        }

        var step = new ActionStep(new MouseButtonAction(button), position);
        return new StepItem(step, Loc.Format("Step.ClickAt", buttonName, placeName));
    }

    private StepItem MakeDragItem(DragStep step)
    {
        var buttonName = Buttons.First(option => option.Value == step.Button).Label;

        return new StepItem(
            step, Loc.Format("Step.Drag", buttonName, DescribePoint(step.From), DescribePoint(step.To)));
    }

    private static StepItem MakePathItem(PathStep step) => new(step, DescribePath(step));

    private static string DescribePath(PathStep step) =>
        Loc.Format("Step.Path", step.Points.Count, (int)step.Duration.TotalMilliseconds);

    private static StepItem MakeMoveItem(MoveStep step) => new(step, DescribeMove(step));

    private static string DescribeMove(MoveStep step) =>
        Loc.Format("Step.Move", DescribePoint(step.Target), (int)step.Duration.TotalMilliseconds);

    private static StepItem MakeKeyItem(KeyAction key) =>
        new(new ActionStep(key), Loc.Format("Step.Press", KeyText.Describe(key)));

    private static StepItem MakePauseItem(int milliseconds) =>
        new(new PauseStep(TimeSpan.FromMilliseconds(milliseconds)), Loc.Format("Step.Wait", milliseconds));

    private static string DescribePoint(ScreenPoint point) => $"{point.X}, {point.Y}";

    private static string Taken(KeyAction key) =>
        Loc.Format("Err.KeyTaken", KeyText.Describe(key));
}