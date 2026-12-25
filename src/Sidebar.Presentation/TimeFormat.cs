using System.Globalization;

namespace Sidebar.Presentation;

/// Formatting policy for presentation times. Replay uses a fixed culture, while
/// live display may be constructed with the user's selected locale.
public sealed class TimeFormat
{
    public static TimeFormat Replay { get; } = new(CultureInfo.GetCultureInfo("en-US"), true);

    public CultureInfo Culture { get; }
    private bool IsReplay { get; }

    private TimeFormat(CultureInfo culture, bool isReplay = false)
    {
        Culture = culture ?? throw new ArgumentNullException(nameof(culture));
        IsReplay = isReplay;
    }

    public static TimeFormat Live(string cultureName) =>
        new(CultureInfo.GetCultureInfo(cultureName));

    public string Clock(DateTimeOffset value) => value.ToString(IsReplay ? "h:mm:ss tt" : "T", Culture);
    public string Date(DateTimeOffset value) => value.ToString(IsReplay ? "M/d/yyyy" : "d", Culture);
    public string Time(DateTimeOffset value, bool seconds = true) =>
        value.ToString(IsReplay ? (seconds ? "HH:mm:ss" : "HH:mm") : (seconds ? "T" : "t"), Culture);
}
