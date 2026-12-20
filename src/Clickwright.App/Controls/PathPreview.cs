using System.Windows;
using System.Windows.Media;
using Clickwright.Core.Sequencing;

namespace Clickwright.App.Controls;

public sealed class PathPreview : FrameworkElement
{
    private const double Inset = 12;

    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points),
        typeof(IReadOnlyList<PathPoint>),
        typeof(PathPreview),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke),
        typeof(Brush),
        typeof(PathPreview),
        new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MarkerProperty = DependencyProperty.Register(
        nameof(Marker),
        typeof(Brush),
        typeof(PathPreview),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<PathPoint>? Points
    {
        get => (IReadOnlyList<PathPoint>?)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public Brush Stroke
    {
        get => (Brush)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public Brush Marker
    {
        get => (Brush)GetValue(MarkerProperty);
        set => SetValue(MarkerProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Points is not { Count: >= 2 } points || ActualWidth <= 2 * Inset || ActualHeight <= 2 * Inset)
        {
            return;
        }

        var minX = points.Min(point => point.Position.X);
        var maxX = points.Max(point => point.Position.X);
        var minY = points.Min(point => point.Position.Y);
        var maxY = points.Max(point => point.Position.Y);
        var spanX = Math.Max(1, maxX - minX);
        var spanY = Math.Max(1, maxY - minY);

        var scale = Math.Min((ActualWidth - 2 * Inset) / spanX, (ActualHeight - 2 * Inset) / spanY);
        var offsetX = (ActualWidth - spanX * scale) / 2 - minX * scale;
        var offsetY = (ActualHeight - spanY * scale) / 2 - minY * scale;

        Point Map(PathPoint point) =>
            new(point.Position.X * scale + offsetX, point.Position.Y * scale + offsetY);

        var geometry = new StreamGeometry();

        using (var context = geometry.Open())
        {
            context.BeginFigure(Map(points[0]), false, false);
            context.PolyLineTo([.. points.Skip(1).Select(Map)], true, true);
        }

        geometry.Freeze();

        var pen = new Pen(Stroke, 2)
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };

        drawingContext.DrawGeometry(null, pen, geometry);
        drawingContext.DrawEllipse(null, new Pen(Marker, 1.5), Map(points[0]), 4, 4);
        drawingContext.DrawEllipse(Stroke, null, Map(points[^1]), 4, 4);
    }
}