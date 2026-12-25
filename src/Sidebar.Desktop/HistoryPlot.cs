using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using Sidebar.Presentation;

namespace Sidebar.Desktop;

public sealed class HistoryPlot : FrameworkElement
{
    private GraphModel? _graph;
    private int? _index;
    public event Action<string?>? Inspected;
    private Rect Area => new(42, 12, Math.Max(1, ActualWidth - 60), Math.Max(1, ActualHeight - 41));
    private Brush ColorFor(string key) => (Brush)FindResource(key);

    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    public void ShowGraph(GraphModel graph)
    {
        _graph = graph;
        Inspect(null);
        InvalidateVisual();
    }

    private void Inspect(int? index)
    {
        _index = index;
        Inspected?.Invoke(index.HasValue ? _graph!.Inspect(index.Value) : null);
        InvalidateVisual();
    }

    public void InspectCurrent()
    {
        if (_graph is not null && _graph.Data.Observations.Count > 0)
            Inspect(_index ?? _graph.Data.Observations.Count - 1);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_graph is null || _graph.Data.Observations.Count == 0) return;
        var last = _graph.Data.Observations.Count - 1;
        switch (e.Key)
        {
            case Key.Home: Inspect(0); break;
            case Key.End: Inspect(last); break;
            case Key.Left: Inspect(Math.Max(0, (_index ?? last) - 1)); break;
            case Key.Right: Inspect(Math.Min(last, (_index ?? -1) + 1)); break;
            default: return;
        }
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var position = e.GetPosition(this);
        var index = Area.Contains(position) ? _graph?.Plot.HitTest((position.X - Area.Left) / Area.Width) : null;
        if (index != _index) Inspect(index);
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (!IsKeyboardFocused) Inspect(null);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        if (_graph is not { } graph) return;
        var rect = Area;
        var line = new Pen(ColorFor("Accent"), 1.8);
        var grid = new Pen(ColorFor("GridLine"), 1);
        var warning = ColorFor("Incident");
        var text = ColorFor("Secondary");
        var scale = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var typeface = new Typeface("Segoe UI");
        var plot = graph.Plot;
        Point Map(PlotData.PlotPoint p) => new(rect.Left + p.X * rect.Width, rect.Top + p.Y * rect.Height);
        double Y(double value) => rect.Bottom - value / plot.Maximum * rect.Height;

        void Label(string value, double x, double y, double anchor)
        {
            var label = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                typeface, 12, text, scale);
            var left = Math.Clamp(x - label.Width * anchor, 0, Math.Max(0, ActualWidth - label.Width));
            dc.DrawText(label, new Point(left, y - label.Height / 2));
        }

        for (int tick = 0; tick <= 4; tick++)
        {
            var value = plot.Maximum * tick / 4d;
            var y = Y(value);
            dc.DrawLine(grid, new Point(rect.Left, y), new Point(rect.Right, y));
            Label(value.ToString("0.##", CultureInfo.InvariantCulture), rect.Left - 8, y, 1);
        }
        int divisions = rect.Width < 360 ? 2 : 5;
        for (int tick = 0; tick <= divisions; tick++)
        {
            var time = graph.StartMs + (graph.Data.NowMs - graph.StartMs) * tick / divisions;
            Label(graph.Time(time, graph.Data.Minutes == 1), rect.Left + rect.Width * tick / divisions,
                rect.Bottom + 17, (double)tick / divisions);
        }

        if (graph.Threshold is double threshold && threshold >= 0 && threshold <= plot.Maximum)
        {
            var pen = new Pen(warning, 1.5) { DashStyle = DashStyles.Dash };
            dc.DrawLine(pen, new Point(rect.Left, Y(threshold)), new Point(rect.Right, Y(threshold)));
        }
        var markers = graph.Incidents.Where(i => i.MarkerMs.HasValue).Select(i => i.MarkerMs!.Value).ToHashSet();
        foreach (var segment in plot.Segments)
        {
            var first = Map(segment[0]);
            if (segment.Count == 1) dc.DrawEllipse(line.Brush, null, first, 3, 3);
            else
            {
                var path = new StreamGeometry();
                using (var context = path.Open())
                {
                    context.BeginFigure(first, false, false);
                    for (int i = 1; i < segment.Count; i++) context.LineTo(Map(segment[i]), true, false);
                }
                path.Freeze();
                dc.DrawGeometry(null, line, path);
            }

            foreach (var point in segment)
            {
                if (!markers.Contains(graph.Data.Observations[point.Index].AtMs)) continue;
                var center = Map(point);
                dc.DrawEllipse(warning, new Pen(ColorFor("Surface"), 2), center, 5, 5);
                Label("Alert", center.X, center.Y < rect.Top + 20 ? center.Y + 17 : center.Y - 17, .5);
            }
        }
        if (_index is int selected)
        {
            var point = graph.Data.Observations[selected];
            var x = rect.Left + plot.XAt(point.AtMs) * rect.Width;
            dc.DrawLine(new Pen(text, 1), new Point(x, rect.Top), new Point(x, rect.Bottom));
            if (point.Value is double value)
                dc.DrawEllipse(line.Brush, new Pen(ColorFor("Surface"), 2), new Point(x, Y(value)), 5, 5);
        }
    }
}
