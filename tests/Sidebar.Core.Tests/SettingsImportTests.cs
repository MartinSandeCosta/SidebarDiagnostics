using System.Text;
using Sidebar.Core;

namespace Sidebar.Core.Tests;

public class SettingsImportTests
{
    [Fact]
    public void ReadsLegacyNumericEnumsAndPreservesSourceAndOrder()
    {
        byte[] source = Encoding.UTF8.GetBytes("""
        {
          "DockEdge": 0, "SidebarWidth": 240, "BGOpacity": 0.6, "ScreenIndex": 2,
          "UIScale": 1.25, "FontSetting": {"FontSize": 16}, "DateSetting": {"Format":"d"},
          "RunAtStartup": true, "AutoUpdate": true, "InitiallyHidden": true, "ClickThrough": true,
          "MonitorConfig": [
            {"Type":2,"Enabled":true,"Order":1,
             "Hardware":[{"ID":"/gpu/0","Name":"Gaming","ActualName":"GPU","Enabled":true,"Order":0}],
             "Metrics":[{"Key":13,"Enabled":true},{"Key":16,"Enabled":false}],
             "Params":[{"Key":1,"Value":true},{"Key":4,"Value":85}]},
            {"Type":0,"Enabled":true,"Order":0,"Metrics":[{"Key":4,"Enabled":true}]}
          ],
          "Hotkeys":[{"Action":0,"VirtualKey":65,"CtrlMod":true}]
        }
        """);
        var original = source.ToArray();
        using var stream = new MemoryStream(source);
        var preview = SettingsImport.Read(stream);
        Assert.Equal(ImportStatus.Ready, preview.Status);
        Assert.Equal("Left", preview.Layout.Edge);
        Assert.Equal(240, preview.Layout.Width);
        Assert.Equal(0.6, preview.Layout.Opacity);
        Assert.Equal(16, preview.Layout.FontSize);
        Assert.Equal(new[] { "GPU", "CPU" }, preview.Groups.Select(g => g.Type));
        Assert.Equal(new[] { "GPUCoreLoad", "GPUTemp" }, preview.Groups[0].Metrics.Select(m => m.Key));
        Assert.Equal("Gaming", preview.Groups[0].Hardware[0].Name);
        Assert.Equal("TempAlert", preview.Groups[0].Parameters[1].Key);
        Assert.Equal(85, preview.Groups[0].Parameters[1].Value.GetInt32());
        Assert.Contains(preview.Warnings, w => w.Contains("/gpu/0"));
        Assert.False(preview.AutoUpdateEnabled);
        Assert.False(preview.StartupEnabled);
        Assert.False(preview.NetworkLookupsEnabled);
        Assert.False(preview.DesktopNotificationsEnabled);
        Assert.False(preview.InitiallyHidden);
        Assert.False(preview.ClickThrough);
        Assert.True(stream.CanRead);
        Assert.Equal(original, source);
    }

    [Fact]
    public void UnknownKeysAndInvalidRangesAreVisible()
    {
        var preview = SettingsImport.Parse(Encoding.UTF8.GetBytes("""
        {"SidebarWidth":-5,"BGOpacity":3,"DockEdge":1,"BGColor":"bad",
         "MonitorConfig":[{"Type":99,"Metrics":[{"Key":250,"Enabled":true}],
           "Hardware":[{"ID":"missing","Name":"Alias"}],"Params":[{"Key":"Future","Value":4}]}]}
        """));
        Assert.Equal(ImportStatus.Ready, preview.Status);
        Assert.Equal(180, preview.Layout.Width);
        Assert.Equal(0.85, preview.Layout.Opacity);
        Assert.Equal("Right", preview.Layout.Edge);
        Assert.Equal("99", preview.Groups[0].Type);
        Assert.Equal("250", preview.Groups[0].Metrics[0].Key);
        Assert.Equal("Alias", preview.Groups[0].Hardware[0].Name);
        Assert.Contains(preview.Warnings, w => w.Contains("Unknown monitor"));
        Assert.Contains(preview.Warnings, w => w.Contains("Unknown metric"));
        Assert.Contains(preview.Warnings, w => w.Contains("Invalid SidebarWidth"));
    }

    [Fact]
    public void HandlesMissingCorruptOldAndOversizedInputs()
    {
        Assert.Equal(ImportStatus.Absent, SettingsImport.Read(null).Status);
        Assert.Equal(ImportStatus.Corrupt, SettingsImport.Parse("{"u8.ToArray()).Status);
        Assert.Equal(ImportStatus.Corrupt, SettingsImport.Parse("[]"u8.ToArray()).Status);
        Assert.Equal(ImportStatus.Ready, SettingsImport.Parse("{}"u8.ToArray()).Status);
        Assert.Equal(ImportStatus.UnsupportedVersion, SettingsImport.Parse("{\"Version\":2}"u8.ToArray()).Status);
        Assert.Equal(ImportStatus.Corrupt, SettingsImport.Parse(Encoding.UTF8.GetBytes(
            new string('[', 40) + new string(']', 40))).Status);
        using var large = new MemoryStream(new byte[SettingsImport.MaxBytes + 100]);
        Assert.Equal(ImportStatus.TooLarge, SettingsImport.Read(large).Status);
        Assert.Equal(SettingsImport.MaxBytes + 1, large.Position);
    }

    [Fact]
    public void BomAndNonSequentialNetworkKeysPreservePreferencesWithoutEnablingLookups()
    {
        var preview = SettingsImport.Parse(Encoding.UTF8.GetBytes("\uFEFF" + """
        {"Version":1,"PollingInterval":750,"MonitorConfig":[{"Type":4,"Order":3,
         "Metrics":[{"Key":26},{"Key":27,"Enabled":true},{"Key":18},{"Key":19}]}]}
        """));
        Assert.Equal(ImportStatus.Ready, preview.Status);
        Assert.Equal(750, preview.Layout.PollingIntervalMs);
        var group = Assert.Single(preview.Groups);
        Assert.Equal(3, group.Order);
        Assert.Equal("Network", group.Type);
        Assert.Equal(new[] { "NetworkIP", "NetworkExtIP", "NetworkIn", "NetworkOut" },
            group.Metrics.Select(metric => metric.Key));
        Assert.True(group.Metrics[1].Enabled);
        Assert.False(preview.NetworkLookupsEnabled);
    }

    [Fact]
    public void MalformedCollectionsCannotBecomeAnEmptySuccessfulPreview()
    {
        Assert.Equal(ImportStatus.Corrupt, SettingsImport.Parse("""{"MonitorConfig":{}}"""u8.ToArray()).Status);
        Assert.Equal(ImportStatus.Corrupt, SettingsImport.Parse("""{"Hotkeys":4}"""u8.ToArray()).Status);
        Assert.Empty(SettingsImport.Parse("""{"MonitorConfig":null}"""u8.ToArray()).Groups);
    }

    [Fact]
    public void Invalid_text_in_keys_values_or_deferred_json_returns_a_safe_corrupt_preview()
    {
        byte[][] inputs =
        [
            """{"Culture":"\uDEAD"}"""u8.ToArray(),
            """{"Hotkeys":[{"Name":"\uD800"}]}"""u8.ToArray(),
            """{"MonitorConfig":[{"Params":[{"Key":4,"Value":{"\uDC00":1}}]}]}"""u8.ToArray(),
            [.. "{\"Culture\":\""u8, 0xff, .. "\"}"u8],
            """{"SidebarWidth":180,"SidebarWidth":400}"""u8.ToArray()
        ];
        foreach (var input in inputs)
        {
            var preview = SettingsImport.Parse(input);
            Assert.Equal(ImportStatus.Corrupt, preview.Status);
            Assert.Empty(preview.Hotkeys);
            Assert.Empty(preview.Groups);
        }
        var valid = SettingsImport.Parse("""{"Hotkeys":[{"Name":"\uD83C\uDF10"}]}"""u8.ToArray());
        Assert.Equal(ImportStatus.Ready, valid.Status);
        Assert.Equal("\U0001F310", Assert.Single(valid.Hotkeys).GetProperty("Name").GetString());
    }
}
