using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

/// <summary>
/// One point of a recorded path and how long to wait before the cursor gets there
/// </summary>
public readonly record struct PathPoint(ScreenPoint Position, TimeSpan Delay);