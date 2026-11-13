using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Project2.ViewModels;

namespace Project2.Controls;

// A small line chart of one generator run: the current score (gray) and the best score so far (orange)
// against the number of evaluated worlds. Drawn by hand in OnRender, so no chart library is needed.
public class ScoreChart : FrameworkElement
{
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points), typeof(IEnumerable), typeof(ScoreChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnPointsChanged));

    public IEnumerable? Points
    {
        get => (IEnumerable?)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    private static readonly Pen AxisPen = Frozen(new Pen(Brushes.Gray, 1));
    private static readonly Pen CurrentPen = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(150, 150, 150)), 1));
    private static readonly Pen BestPen = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(214, 120, 40)), 2));

    private const double Left = 36, Right = 4, Top = 4, Bottom = 16; // room for the labels

    // A new point in the collection must redraw the chart, not only a whole new collection
    private static void OnPointsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (ScoreChart)d;
        if (e.OldValue is INotifyCollectionChanged oldPoints)
            oldPoints.CollectionChanged -= chart.OnCollectionChanged;
        if (e.NewValue is INotifyCollectionChanged newPoints)
            newPoints.CollectionChanged += chart.OnCollectionChanged;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        var points = Points?.OfType<ScorePoint>().ToList() ?? new List<ScorePoint>();
        var plot = new Rect(Left, Top,
                            Math.Max(0, ActualWidth - Left - Right),
                            Math.Max(0, ActualHeight - Top - Bottom));

        dc.DrawLine(AxisPen, plot.BottomLeft, plot.TopLeft);
        dc.DrawLine(AxisPen, plot.BottomLeft, plot.BottomRight);

        if (points.Count < 2 || plot.Width <= 0 || plot.Height <= 0)
        {
            dc.DrawText(Label("Nog geen gegevens"), new Point(Left + 4, Top));
            return;
        }

        // Both lines share one scale: 0 to the highest best score, 0 to the last iteration
        double maxX = Math.Max(1, points[^1].Iteration);
        double maxY = Math.Max(1, points.Max(p => p.Best));
        Point ToScreen(double x, double y) =>
            new(plot.Left + x / maxX * plot.Width, plot.Bottom - Math.Max(0, y) / maxY * plot.Height);

        DrawPolyline(dc, CurrentPen, points.Select(p => ToScreen(p.Iteration, p.Current)));
        DrawPolyline(dc, BestPen, points.Select(p => ToScreen(p.Iteration, p.Best)));

        var top = Label(maxY.ToString("0", CultureInfo.CurrentCulture));
        dc.DrawText(top, new Point(Left - 4 - top.Width, Top));
        var zero = Label("0");
        dc.DrawText(zero, new Point(Left - 4 - zero.Width, plot.Bottom - zero.Height));
        var right = Label($"{maxX.ToString("N0", CultureInfo.CurrentCulture)} werelden");
        dc.DrawText(right, new Point(plot.Right - right.Width, plot.Bottom + 1));
    }

    private static void DrawPolyline(DrawingContext dc, Pen pen, IEnumerable<Point> points)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            bool first = true;
            foreach (var point in points)
            {
                if (first)
                {
                    context.BeginFigure(point, isFilled: false, isClosed: false);
                    first = false;
                }
                else
                {
                    context.LineTo(point, isStroked: true, isSmoothJoin: false);
                }
            }
        }
        geometry.Freeze();
        dc.DrawGeometry(null, pen, geometry);
    }

    private FormattedText Label(string text) => new(
        text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"),
        10, Brushes.Gray, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze(); // shared, read-only drawing objects: faster and thread-safe
        return freezable;
    }
}