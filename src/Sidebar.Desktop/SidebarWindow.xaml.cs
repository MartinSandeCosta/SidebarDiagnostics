using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Sidebar.Presentation;

namespace Sidebar.Desktop;

public partial class SidebarWindow : Window
{
    private readonly ReplaySession? _session;
    private GraphWindow? _graph;
    private Button? _source;

    public SidebarWindow() : this(Path.Combine(AppContext.BaseDirectory, "session.json")) { }

    internal SidebarWindow(string file, double width = 180)
    {
        InitializeComponent();
        try
        {
            using var input = File.OpenRead(file);
            _session = ReplaySession.Load(input);
            var view = new SidebarModel(_session, width);
            Width = view.Width;
            DataContext = view;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            SessionView.Visibility = Visibility.Collapsed;
            Error.Text = "Sample data could not be loaded. Check session.json beside the app and reopen the sidebar.";
            Error.Visibility = Visibility.Visible;
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width;
        Top = area.Top;
        Height = area.Height;
    }

    private void CloseSidebar(object sender, RoutedEventArgs e) => Close();

    private void OpenMetric(object sender, RoutedEventArgs e)
    {
        if (_session is null || sender is not Button { DataContext: MetricRow row } source) return;
        if (_source is not null) _source.Tag = null;
        _source = source;
        source.Tag = "Selected";
        if (_graph is null)
        {
            _graph = new GraphWindow(new GraphModel(_session, row.Metric)) { Owner = this };
            _graph.Closed += OnGraphClosed;
            var area = SystemParameters.WorkArea;
            _graph.Width = Math.Min(612, Math.Max(1, Left - area.Left - 10));
            _graph.MaxHeight = area.Height;
            _graph.Left = Math.Max(area.Left, Left - _graph.Width - 10);
            _graph.Top = area.Top;
            _graph.Show();
            var center = source.TranslatePoint(new Point(0, source.ActualHeight / 2), this).Y + Top;
            _graph.Top = Math.Clamp(center - _graph.ActualHeight / 2, area.Top,
                Math.Max(area.Top, area.Bottom - _graph.ActualHeight));
        }
        else
        {
            _graph.SelectMetric(row.Metric);
            _graph.Activate();
        }
        _graph.FocusPlot();
    }

    private void OnGraphClosed(object? sender, EventArgs e)
    {
        _graph = null;
        var source = _source;
        _source = null;
        if (source is null) return;
        source.Tag = null;
        if (!IsVisible) return;
        Activate();
        if (source.IsVisible) Keyboard.Focus(source);
        else MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }
}
