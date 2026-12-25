using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace Sidebar.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        ApplyPalette();
        SystemParameters.StaticPropertyChanged += RefreshPalette;
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemParameters.StaticPropertyChanged -= RefreshPalette;
        base.OnExit(e);
    }

    private void RefreshPalette(object? sender, PropertyChangedEventArgs e) => ApplyPalette();

    internal void ApplyPalette()
    {
        void Set(string key, string color, Brush contrast)
        {
            Resources[key] = SystemParameters.HighContrast
                ? contrast : new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        }

        Set("Rail", "#D9000000", SystemColors.WindowBrush);
        Set("Reading", "#FFFFFF", SystemColors.WindowTextBrush);
        Set("Label", "#D4D7DA", SystemColors.WindowTextBrush);
        Set("Selection", "#414449", SystemColors.HighlightBrush);
        Set("SelectionText", "#FFFFFF", SystemColors.HighlightTextBrush);
        Set("Hover", "#40808080", SystemColors.WindowBrush);
        Set("Warning", "#FF887F", SystemColors.WindowTextBrush);
        Set("Surface", "#FFFFFF", SystemColors.WindowBrush);
        Set("Ink", "#1B222A", SystemColors.WindowTextBrush);
        Set("Secondary", "#4A5865", SystemColors.WindowTextBrush);
        Set("GridLine", "#D4DDE4", SystemColors.WindowTextBrush);
        Set("Accent", "#0067A8", SystemColors.HighlightBrush);
        Set("Incident", "#A93227", SystemColors.WindowTextBrush);
    }
}
