using Clickwright.Core.Actions;
using Clickwright.Core.Clicking;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;

namespace Clickwright.Core.Settings;

public static class StepDataMapper
{
    public static StepData? ToData(SequenceStep step) => step switch
    {
        ActionStep { Action: MouseButtonAction mouse } click => new StepData
        {
            Type = "click",
            Button = mouse.Button,
            X = click.Position?.X,
            Y = click.Position?.Y
        },
        ActionStep { Action: KeyAction key } => new StepData { Type = "key", Key = key },
        PauseStep pause => new StepData { Type = "pause", Milliseconds = Milliseconds(pause.Duration) },
        MoveStep move => new StepData
        {
            Type = "move",
            X = move.Target.X,
            Y = move.Target.Y,
            Milliseconds = Milliseconds(move.Duration)
        },
        DragStep drag => new StepData
        {
            Type = "drag",
            Button = drag.Button,
            X = drag.From.X,
            Y = drag.From.Y,
            ToX = drag.To.X,
            ToY = drag.To.Y,
            Milliseconds = Milliseconds(drag.Duration)
        },
        PathStep path => new StepData
        {
            Type = "path",
            Points = [.. path.Points.Select(ToPointData)]
        },
        _ => null
    };

    public static SequenceStep? FromData(StepData data)
    {
        var duration = TimeSpan.FromMilliseconds(data.Milliseconds);

        return data.Type switch
        {
            "click" when Enum.IsDefined(data.Button) =>
                new ActionStep(new MouseButtonAction(data.Button), ReadPoint(data.X, data.Y)),
            "key" when data.Key != null =>
                new ActionStep(data.Key),
            "pause" when IsValid(duration) =>
                new PauseStep(duration),
            "move" when IsValid(duration) && ReadPoint(data.X, data.Y) is { } target =>
                new MoveStep(target, duration),
            "drag" when Enum.IsDefined(data.Button) && IsValid(duration)
                && ReadPoint(data.X, data.Y) is { } from && ReadPoint(data.ToX, data.ToY) is { } to =>
                new DragStep(data.Button, from, to, duration),
            "path" when ReadPath(data.Points) is { } points && PathStep.IsValid(points) =>
                new PathStep(points),
            _ => null
        };
    }

    private static int Milliseconds(TimeSpan duration) => (int)duration.TotalMilliseconds;

    private static bool IsValid(TimeSpan duration) =>
        duration >= ClickInterval.Minimum && duration <= PauseStep.Maximum;

    private static ScreenPoint? ReadPoint(int? x, int? y) =>
        x is { } px && y is { } py ? new ScreenPoint(px, py) : null;

    private static PathPointData ToPointData(PathPoint point) => new()
    {
        X = point.Position.X,
        Y = point.Position.Y,
        Milliseconds = Milliseconds(point.Delay)
    };

    private static List<PathPoint>? ReadPath(List<PathPointData>? points) =>
        points?.Select(point =>
                new PathPoint(new ScreenPoint(point.X, point.Y), TimeSpan.FromMilliseconds(point.Milliseconds)))
            .ToList();
}