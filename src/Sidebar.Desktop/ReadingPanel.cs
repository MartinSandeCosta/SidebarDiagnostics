using System.Windows;
using System.Windows.Controls;

namespace Sidebar.Desktop;

// Measure the actual typeface and unit together. Width changes and large text can
// move a value onto a second line without widening the sidebar.
public sealed class ReadingPanel : Panel
{
    private bool _stack;
    protected override Size MeasureOverride(Size availableSize)
    {
        var label = InternalChildren[0];
        var value = InternalChildren[1];
        var limit = new Size(availableSize.Width, double.PositiveInfinity);
        label.Measure(limit);
        value.Measure(limit);
        var width = label.DesiredSize.Width + 6 + value.DesiredSize.Width;
        _stack = width > availableSize.Width;
        var height = _stack ? label.DesiredSize.Height + value.DesiredSize.Height
            : Math.Max(label.DesiredSize.Height, value.DesiredSize.Height);
        return new Size(Math.Min(width, availableSize.Width), height);
    }

    protected override Size ArrangeOverride(Size size)
    {
        var label = InternalChildren[0];
        var value = InternalChildren[1];
        if (_stack)
        {
            label.Arrange(new Rect(0, 0, size.Width, label.DesiredSize.Height));
            value.Arrange(new Rect(0, label.DesiredSize.Height, size.Width, value.DesiredSize.Height));
        }
        else
        {
            label.Arrange(new Rect(0, 0, label.DesiredSize.Width, size.Height));
            value.Arrange(new Rect(size.Width - value.DesiredSize.Width, 0, value.DesiredSize.Width, size.Height));
        }
        return size;
    }
}
