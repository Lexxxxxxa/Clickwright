using Clickwright.Core.Clicking;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

public sealed class SequenceEngine(IInputSender sender, IDelay delay)
{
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
}