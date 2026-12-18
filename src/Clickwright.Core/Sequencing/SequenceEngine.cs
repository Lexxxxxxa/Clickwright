using Clickwright.Core.Actions;
using Clickwright.Core.Clicking;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

public sealed class SequenceEngine(IInputSender sender, IDelay delay)
{
    private static readonly TimeSpan GlideStep = TimeSpan.FromMilliseconds(10);

    public async Task RunAsync(SequenceSettings settings, CancellationToken cancellationToken)
    {
        await delay.WaitAsync(ClickEngine.StartDelay, cancellationToken);

        for (var i = 0; settings.Repeat is null || i < settings.Repeat; i++)
        {
            foreach (var step in settings.Steps)
            {
                cancellationToken.ThrowIfCancellationRequested();

                switch (step)
                {
                    case ActionStep action:
                        Perform(action);
                        break;
                    case PauseStep pause:
                        await delay.WaitAsync(pause.Duration, cancellationToken);
                        break;
                    case MoveStep move:
                        await GlideAsync(sender.GetPosition(), move.Target, move.Duration, cancellationToken);
                        break;
                    case DragStep drag:
                        await DragAsync(drag, cancellationToken);
                        break;
                    case PathStep path:
                        await FollowAsync(path, cancellationToken);
                        break;
                    default:
                        throw new NotSupportedException($"Unknown step: {step.GetType().Name}");
                }
            }

            await delay.WaitAsync(ClickInterval.Minimum, cancellationToken);
        }
    }

    private void Perform(ActionStep step)
    {
        if (step.Position is { } point)
        {
            sender.MoveTo(point);
        }

        try
        {
            sender.Press(step.Action);
        }
        finally
        {
            sender.Release(step.Action);
        }
    }

    private async Task DragAsync(DragStep step, CancellationToken cancellationToken)
    {
        var action = new MouseButtonAction(step.Button);

        sender.MoveTo(step.From);
        sender.Press(action);

        try
        {
            await GlideAsync(step.From, step.To, step.Duration, cancellationToken);
        }
        finally
        {
            sender.Release(action);
        }
    }

    private async Task FollowAsync(PathStep step, CancellationToken cancellationToken)
    {
        foreach (var point in step.Points)
        {
            if (point.Delay > TimeSpan.Zero)
            {
                await delay.WaitAsync(point.Delay, cancellationToken);
            }

            sender.MoveTo(point.Position);
        }
    }

    private async Task GlideAsync(
        ScreenPoint from, ScreenPoint to, TimeSpan duration, CancellationToken cancellationToken)
    {
        var count = Math.Max(1, (int)(duration / GlideStep));
        var wait = duration / count;

        for (var i = 1; i <= count; i++)
        {
            await delay.WaitAsync(wait, cancellationToken);
            sender.MoveTo(Between(from, to, (double)i / count));
        }
    }

    private static ScreenPoint Between(ScreenPoint from, ScreenPoint to, double progress) =>
        new(
            (int)Math.Round(from.X + (to.X - from.X) * progress),
            (int)Math.Round(from.Y + (to.Y - from.Y) * progress));
}