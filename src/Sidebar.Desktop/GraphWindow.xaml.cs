using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Sidebar.Presentation;

namespace Sidebar.Desktop;

public partial class GraphWindow : Window
{
    private GraphModel Model => (GraphModel)DataContext;

    public GraphWindow(GraphModel graph)
    {
        InitializeComponent();
        Plot.Inspected += ShowInspection;
        ShowGraph(graph);
    }

    public void FocusPlot() => Keyboard.Focus(Plot);
    public void SelectMetric(Metric metric) => ShowGraph(Model.Select(metric));

    private void ShowGraph(GraphModel graph)
    {
        DataContext = graph;
        var range = graph.Data.Minutes switch { 1 => One, 5 => Five, _ => Fifteen };
        range.IsChecked = true;
        Plot.ShowGraph(graph);
        if (IsLoaded)
        {
            UpdateLayout();
            Top = Math.Max(SystemParameters.WorkArea.Top, Math.Min(Top, SystemParameters.WorkArea.Bottom - ActualHeight));
        }
    }

    private void SetRange(object sender, RoutedEventArgs e)
    {
        var minutes = int.Parse((string)((RadioButton)sender).Tag);
        if (minutes != Model.Data.Minutes) ShowGraph(Model.Range(minutes));
    }

    private void PlotFocused(object sender, KeyboardFocusChangedEventArgs e)
    {
        FocusFrame.SetResourceReference(Border.BorderBrushProperty, "Accent");
        Plot.InspectCurrent();
    }

    private void PlotBlurred(object sender, KeyboardFocusChangedEventArgs e) =>
        FocusFrame.BorderBrush = Brushes.Transparent;

    private void ShowInspection(string? value)
    {
        Inspection.Text = value ?? "Use the arrow keys or point at a reading to inspect it.";
        if (value is not null && Plot.IsKeyboardFocused)
            UIElementAutomationPeer.CreatePeerForElement(Inspection)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private void HandleEscape(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        Close();
    }

    private void Dismiss(object sender, RoutedEventArgs e) => Close();
}
