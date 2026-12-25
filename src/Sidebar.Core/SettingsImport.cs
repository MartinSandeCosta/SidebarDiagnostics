using System.Text.Json;

namespace Sidebar.Core;

public enum ImportStatus { Ready, Absent, Corrupt, UnsupportedVersion, TooLarge }

public sealed record ImportLayout(int Width, string Edge, double Opacity, int ScreenIndex,
    double Scale, int XOffset, int YOffset, string Background, string Foreground,
    string AlertColor, bool AutoBackground, string Alignment, int FontSize,
    string Culture, string DateFormat, bool ShowClock, bool Clock24Hour)
{
    public int PollingIntervalMs { get; init; } = 1000;
    public bool UseAppBar { get; init; } = true;
    public bool AlwaysTop { get; init; } = true;
    public bool ToolbarMode { get; init; } = true;
    public bool ShowTrayIcon { get; init; } = true;
    public bool CollapseMenuBar { get; init; }
    public bool ShowMachineName { get; init; }
    public bool AlertBlink { get; init; } = true;
}

public sealed record ImportMetric(string Key, bool Enabled);
public sealed record ImportHardware(string Id, string Name, string ActualName, bool Enabled, int Order);
public sealed record ImportParameter(string Key, JsonElement Value);
public sealed record ImportGroup(string Type, bool Enabled, int Order,
    IReadOnlyList<ImportHardware> Hardware, IReadOnlyList<ImportMetric> Metrics,
    IReadOnlyList<ImportParameter> Parameters);

public sealed record SettingsPreview(ImportStatus Status, ImportLayout Layout,
    IReadOnlyList<ImportGroup> Groups, IReadOnlyList<JsonElement> Hotkeys, IReadOnlyList<string> Warnings)
{
    public bool AutoUpdateEnabled => false;
    public bool StartupEnabled => false;
    public bool NetworkLookupsEnabled => false;
    public bool DesktopNotificationsEnabled => false;
    public bool InitiallyHidden => false;
    public bool ClickThrough => false;
}

public static class SettingsImport
{
    public const int MaxBytes = 1_048_576;
    private static readonly string[] Edges = ["Left", "Top", "Right", "Bottom", "None"];
    private static readonly string[] Types = ["CPU", "RAM", "GPU", "HD", "Network"];
    private static readonly string[] Metrics = ["CPUClock", "CPUTemp", "CPUVoltage", "CPUFan", "CPULoad",
        "CPUCoreLoad", "RAMClock", "RAMVoltage", "RAMLoad", "RAMUsed", "RAMFree", "GPUCoreClock",
        "GPUVRAMClock", "GPUCoreLoad", "GPUVRAMLoad", "GPUVoltage", "GPUTemp", "GPUFan", "NetworkIn",
        "NetworkOut", "DriveLoadBar", "DriveLoad", "DriveUsed", "DriveFree", "DriveRead", "DriveWrite",
        "NetworkIP", "NetworkExtIP"];
    private static readonly string[] Parameters = ["HardwareNames", "UseFahrenheit", "AllCoreClocks", "CoreLoads",
        "TempAlert", "DriveDetails", "UsedSpaceAlert", "BandwidthInAlert", "BandwidthOutAlert", "UseBytes",
        "RoundAll", "DriveSpace", "DriveIO", "UseGHz"];
    private static readonly ImportLayout Defaults = new(180, "Right", 0.85, 0, 1, 0, 0,
        "#000000", "#FFFFFF", "#FF4136", false, "Left", 14, "Default", "M", true, false);

    // The caller owns the stream. Reading stops after the limit plus one byte.
    public static SettingsPreview Read(Stream? source)
    {
        if (source is null) return Empty(ImportStatus.Absent);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        while (buffer.Length <= MaxBytes)
        {
            int count = source.Read(chunk, 0, (int)Math.Min(chunk.Length, MaxBytes + 1L - buffer.Length));
            if (count == 0) break;
            buffer.Write(chunk, 0, count);
        }
        return Parse(buffer.GetBuffer().AsMemory(0, (int)buffer.Length));
    }

    public static SettingsPreview Parse(ReadOnlyMemory<byte> bytes)
    {
        if (bytes.Length > MaxBytes) return Empty(ImportStatus.TooLarge);
        try
        {
            // StreamReader in the legacy app accepts a UTF-8 BOM.
            if (bytes.Span.StartsWith(new byte[] { 0xef, 0xbb, 0xbf })) bytes = bytes[3..];
            using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions
            {
                MaxDepth = 32, AllowDuplicateProperties = false
            });
            var root = document.RootElement;
            ValidateText(root);
            if (root.ValueKind != JsonValueKind.Object) return Empty(ImportStatus.Corrupt);
            var version = Property(root, "Version");
            if (version.ValueKind != JsonValueKind.Undefined &&
                (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int v) || v != 1))
                return Empty(ImportStatus.UnsupportedVersion);

            var warnings = new List<string>();
            int Int(JsonElement obj, string name, int fallback, int min, int max)
            {
                var value = Property(obj, name);
                if (value.ValueKind == JsonValueKind.Undefined) return fallback;
                if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int n) && n >= min && n <= max) return n;
                warnings.Add($"Invalid {name}. Using the default.");
                return fallback;
            }
            double Number(string name, double fallback, double min, double max)
            {
                var value = Property(root, name);
                if (value.ValueKind == JsonValueKind.Undefined) return fallback;
                if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double n) && n >= min && n <= max) return n;
                warnings.Add($"Invalid {name}. Using the default.");
                return fallback;
            }
            string Color(string name, string fallback)
            {
                var value = String(root, name, fallback);
                if (value.Length == 7 && value[0] == '#' && value.Skip(1).All(Uri.IsHexDigit)) return value;
                warnings.Add($"Invalid {name}. Using the default.");
                return fallback;
            }
            string edge = Key(Property(root, "DockEdge"), Edges);
            if (edge is not ("Left" or "Right"))
            {
                if (edge.Length != 0) warnings.Add($"Unsupported dock edge {edge}. Using Right.");
                edge = "Right";
            }
            string align = Key(Property(root, "TextAlign"), ["Left", "Right"]);
            if (align is not ("Left" or "Right")) align = "Left";
            var layout = new ImportLayout(Int(root, "SidebarWidth", 180, 80, 1200), edge,
                Number("BGOpacity", 0.85, 0, 1), Int(root, "ScreenIndex", 0, 0, 255),
                Number("UIScale", 1, 0.5, 3), Int(root, "XOffset", 0, -10000, 10000),
                Int(root, "YOffset", 0, -10000, 10000), Color("BGColor", Defaults.Background),
                Color("FontColor", Defaults.Foreground), Color("AlertFontColor", Defaults.AlertColor),
                Bool(root, "AutoBGColor", false), align, Int(Property(root, "FontSetting"), "FontSize", 14, 8, 48),
                String(root, "Culture", Defaults.Culture), String(Property(root, "DateSetting"), "Format", "M"),
                Bool(root, "ShowClock", true), Bool(root, "Clock24HR", false))
            {
                PollingIntervalMs = Int(root, "PollingInterval", 1000, 100, 5000),
                UseAppBar = Bool(root, "UseAppBar", true),
                AlwaysTop = Bool(root, "AlwaysTop", true),
                ToolbarMode = Bool(root, "ToolbarMode", true),
                ShowTrayIcon = Bool(root, "ShowTrayIcon", true),
                CollapseMenuBar = Bool(root, "CollapseMenuBar", false),
                ShowMachineName = Bool(root, "ShowMachineName", false),
                AlertBlink = Bool(root, "AlertBlink", true)
            };
            var groups = new List<ImportGroup>();
            foreach (var group in Items(root, "MonitorConfig"))
            {
                if (group.ValueKind != JsonValueKind.Object) { warnings.Add("Invalid monitor group."); continue; }
                string type = Key(Property(group, "Type"), Types);
                if (!Types.Contains(type)) warnings.Add($"Unknown monitor group {type}.");
                var hardware = new List<ImportHardware>();
                foreach (var item in Items(group, "Hardware"))
                {
                    if (item.ValueKind != JsonValueKind.Object) continue;
                    string id = String(item, "ID", "");
                    warnings.Add($"Hardware ID {id} needs matching.");
                    hardware.Add(new(id, String(item, "Name", ""), String(item, "ActualName", ""),
                        Bool(item, "Enabled", true), Int(item, "Order", 0, 0, 255)));
                }
                var metrics = new List<ImportMetric>();
                foreach (var item in Items(group, "Metrics"))
                {
                    if (item.ValueKind != JsonValueKind.Object) continue;
                    string key = Key(Property(item, "Key"), Metrics);
                    if (!Metrics.Contains(key)) warnings.Add($"Unknown metric key {key}.");
                    metrics.Add(new(key, Bool(item, "Enabled", false)));
                }
                var parameters = new List<ImportParameter>();
                foreach (var item in Items(group, "Params"))
                {
                    if (item.ValueKind != JsonValueKind.Object) continue;
                    string key = Key(Property(item, "Key"), Parameters);
                    if (!Parameters.Contains(key)) warnings.Add($"Unknown parameter key {key}.");
                    var value = Property(item, "Value");
                    if (value.ValueKind != JsonValueKind.Undefined) parameters.Add(new(key, value.Clone()));
                }
                groups.Add(new(type, Bool(group, "Enabled", false), Int(group, "Order", 0, 0, 255),
                    hardware, metrics, parameters));
            }
            var hotkeys = Items(root, "Hotkeys").Select(x => x.Clone()).ToArray();
            if (hotkeys.Length > 0) warnings.Add("Hotkeys require conflict review before activation.");
            return new(ImportStatus.Ready, layout, groups, hotkeys, warnings);
        }
        catch (JsonException) { return Empty(ImportStatus.Corrupt); }
        // System.Text.Json can reject invalid UTF-8 or unpaired surrogates during decoding.
        catch (InvalidOperationException) { return Empty(ImportStatus.Corrupt); }
    }

    // JsonDocument defers string decoding. Check even the keys and values retained as raw
    // JSON so reading a hotkey or parameter in a later preview cannot throw.
    private static void ValidateText(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in value.EnumerateObject())
                {
                    _ = property.Name;
                    ValidateText(property.Value);
                }
                break;
            case JsonValueKind.Array:
                foreach (var item in value.EnumerateArray()) ValidateText(item);
                break;
            case JsonValueKind.String:
                _ = value.GetString();
                break;
        }
    }

    private static SettingsPreview Empty(ImportStatus status) => new(status, Defaults, [], [], []);
    private static JsonElement Property(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value) ? value : default;
    private static IEnumerable<JsonElement> Items(JsonElement obj, string name)
    {
        var value = Property(obj, name);
        return value.ValueKind switch
        {
            JsonValueKind.Undefined or JsonValueKind.Null => [],
            JsonValueKind.Array => value.EnumerateArray(),
            _ => throw new JsonException($"Expected an array for {name}.")
        };
    }
    private static string String(JsonElement obj, string name, string fallback)
    {
        var value = Property(obj, name);
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? fallback : fallback;
    }
    private static bool Bool(JsonElement obj, string name, bool fallback) => Property(obj, name).ValueKind switch
    {
        JsonValueKind.True => true, JsonValueKind.False => false, _ => fallback
    };
    private static string Key(JsonElement value, string[] names)
    {
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int n))
            return n >= 0 && n < names.Length ? names[n] : n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (value.ValueKind == JsonValueKind.String)
        {
            string key = value.GetString() ?? "";
            return names.FirstOrDefault(x => string.Equals(x, key, StringComparison.OrdinalIgnoreCase)) ?? key;
        }
        return "";
    }
}
