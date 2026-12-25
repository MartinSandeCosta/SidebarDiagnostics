using System.Xml.Linq;

namespace Sidebar.Core.Tests;

public sealed class LegacyResourcesTests
{
    private static readonly string[] Cultures = ["ar", "da", "de-CH", "de", "es", "fi", "fr", "it", "ja", "nl", "ru", "tr", "zh"];

    [Fact]
    public void Legacy_resources_cover_base_keys_and_preserve_composite_placeholders()
    {
        var resources = LoadResources();
        var baseValues = resources["Resources"];
        Assert.Equal(231, baseValues.Count);
        foreach (var culture in Cultures)
        {
            Assert.Contains("Resources." + culture, resources.Keys);
            foreach (var (key, source) in baseValues)
            {
                string translated = Resolve(resources, culture, key);
                Assert.True(Placeholders(source) == Placeholders(translated),
                    $"Format arguments differ for {culture} resource {key}.");
            }
        }
    }

    [Fact]
    public void Missing_keys_fall_back_through_parent_culture_then_base()
    {
        var values = new Dictionary<string, Dictionary<string, string>>
        {
            ["Resources"] = new() { ["baseOnly"] = "{0}" },
            ["Resources.de"] = new() { ["parentOnly"] = "{1}" },
            ["Resources.de-CH"] = new() { ["child"] = "{2}" }
        };
        Assert.Equal("{1}", Resolve(values, "de-CH", "parentOnly"));
        Assert.Equal("{0}", Resolve(values, "de-CH", "baseOnly"));
    }

    [Theory]
    [InlineData("{0} {1}", "{1}")]
    [InlineData("{{0}} {2}", "{{0}} {1}")]
    [InlineData("{1}", "{1} {1}")]
    public void Placeholder_check_detects_missing_or_duplicated_arguments(string expected, string actual)
    {
        Assert.NotEqual(Placeholders(expected), Placeholders(actual));
    }

    private static Dictionary<string, Dictionary<string, string>> LoadResources()
    {
        var result = new Dictionary<string, Dictionary<string, string>>();
        foreach (var path in Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "LegacyResources"), "*.resx"))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            result[name] = XDocument.Load(path).Descendants("data")
                .Where(e => e.Element("value") is not null)
                .ToDictionary(e => (string)e.Attribute("name")!, e => (string)e.Element("value")!);
        }
        return result;
    }

    private static string Resolve(Dictionary<string, Dictionary<string, string>> resources, string culture, string key)
    {
        for (var current = culture; ;)
        {
            if (resources.TryGetValue("Resources." + current, out var values) && values.TryGetValue(key, out var value)) return value;
            var separator = current.LastIndexOf('-');
            if (separator < 0) break;
            current = current[..separator];
        }
        return resources["Resources"][key];
    }

    [Fact]
    public void Format_arguments_can_move_and_escaped_braces_are_literal()
    {
        Assert.Equal(Placeholders("{0} {1}"), Placeholders("{{0}} {1,4:N2} {0}"));
        Assert.Throws<FormatException>(() => Placeholders("missing {0"));
    }

    private static string Placeholders(string value)
    {
        System.Text.CompositeFormat.Parse(value);
        var indexes = new List<int>();
        for (var i = 0; i < value.Length - 1; i++)
        {
            if (value[i] == '{' && value[i + 1] == '{') { i++; continue; }
            if (value[i] != '{') continue;
            var start = ++i;
            while (i < value.Length && char.IsDigit(value[i])) i++;
            indexes.Add(int.Parse(value[start..i], System.Globalization.CultureInfo.InvariantCulture));
        }
        return string.Join(",", indexes.Order());
    }
}
