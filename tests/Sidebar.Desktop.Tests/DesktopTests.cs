using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Sidebar.Presentation;

namespace Sidebar.Desktop.Tests;

public sealed class DesktopTests
{
    // One WPF Application per process. Exercise real controls and templates on an STA.
    [Fact]
    public async Task Replay_windows_and_error_recovery()
    {
        var complete = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                RunWindowsChecks();
                complete.SetResult();
            }
            catch (Exception ex) { complete.SetException(ex); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await complete.Task.WaitAsync(TimeSpan.FromSeconds(30));
    }

    private static void RunWindowsChecks()
    {
        var app = new App();
        app.InitializeComponent();
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        app.ApplyPalette();
        try
        {
            var sidebar = new SidebarWindow();
            sidebar.Show();
            sidebar.UpdateLayout();
            Assert.Equal(180, sidebar.Width);
            var buttons = Children<Button>(sidebar).Where(b => b.DataContext is MetricRow).ToArray();
            Assert.Equal(6, buttons.Length);
            Click(buttons[0]);
            var window = Assert.IsType<GraphWindow>(Assert.Single(sidebar.OwnedWindows.Cast<Window>()));
            Assert.Equal(5, Assert.IsType<GraphModel>(window.DataContext).Data.Minutes);
            window.One.IsChecked = true;
            Click(buttons[1]);
            Assert.Same(window, Assert.Single(sidebar.OwnedWindows.Cast<Window>()));
            var switched = Assert.IsType<GraphModel>(window.DataContext);
            Assert.Equal("ram.physical.used", switched.Metric.Id);
            Assert.Equal(1, switched.Data.Minutes);
            window.Close();
            Assert.Null(buttons[1].Tag);
            Click(buttons[0]);
            var reopened = Assert.Single(sidebar.OwnedWindows.Cast<Window>());
            Assert.Equal(5, Assert.IsType<GraphModel>(reopened.DataContext).Data.Minutes);
            reopened.Close();
            sidebar.Close();

            var missing = new SidebarWindow(Path.Combine(AppContext.BaseDirectory, "absent-session.json"));
            missing.Show();
            Assert.True(missing.Error.IsVisible);
            Assert.False(missing.SessionView.IsVisible);
            missing.Close();
        }
        finally { app.Shutdown(); }
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static IEnumerable<T> Children<T>(DependencyObject node) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            if (child is T match) yield return match;
            foreach (var nested in Children<T>(child)) yield return nested;
        }
    }
}
