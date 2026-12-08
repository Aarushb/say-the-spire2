// Description lookup rules and checks on the shipped description text.
using System.Text.Json;
using SayTheSpire2.Descriptions;
using SayTheSpire2.Localization;

namespace SayTheSpire2.Tests;

[Collection("Message")]
public class DescriptionTests : IDisposable
{
    private readonly Func<string, string, string?>? _previousResolver = Message.LocalizationResolver;

    public DescriptionTests()
    {
        // Resolve a key to itself so a test can see which key was chosen.
        Message.LocalizationResolver = (table, key) => $"text of {key}";
        LocalizationManager.Keys.Clear();
    }

    public void Dispose() => Message.LocalizationResolver = _previousResolver;

    /// <summary>Marks a description as written.</summary>
    private static void Write(string key) => LocalizationManager.Keys.Add($"descriptions.{key}");

    private static string? Describe(string key, string? variant = null) =>
        DescriptionLookup.Describe(new DescriptionTarget(key, Message.Raw("Name"), variant))?.Resolve();

    [Fact]
    public void Describe_PutsTheNameFirst()
    {
        Write("monster.A");
        Assert.Equal("Name. text of monster.A", Describe("monster.A"));
    }

    [Fact]
    public void Describe_CanLeaveTheNameOut()
    {
        Write("monster.A");
        var target = new DescriptionTarget("monster.A", Message.Raw("Name"));
        Assert.Equal("text of monster.A", DescriptionLookup.Describe(target, includeName: false)?.Resolve());
    }

    [Fact]
    public void Describe_ReturnsNullWhenNothingIsWritten()
    {
        Assert.Null(Describe("monster.A"));
        Assert.Null(DescriptionLookup.Describe(null));
    }

    [Fact]
    public void Describe_PrefersTheVariant()
    {
        Write("monster.A");
        Write("monster.A.phobia");
        Assert.Equal("Name. text of monster.A.phobia", Describe("monster.A", "phobia"));
    }

    [Fact]
    public void Describe_FallsBackWhenTheVariantIsNotWritten()
    {
        Write("monster.A");
        Assert.Equal("Name. text of monster.A", Describe("monster.A", "phobia"));
    }

    /// <summary>Reads one of the repository's localization tables.</summary>
    private static Dictionary<string, string> Table(string language, string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Localization")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        var json = File.ReadAllText(Path.Combine(dir.FullName, "Localization", language, file));
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json)!;
    }

    [Fact]
    public void DescriptionText_HasValidKeysAndSpeakableValues()
    {
        var entries = Table("eng", "descriptions.json");
        Assert.NotEmpty(entries);
        foreach (var (key, text) in entries)
        {
            Assert.Matches(@"^(character|monster|ancient|event|act|arena|encounter|npc|room|node|world)\.[A-Za-z0-9_]+(\.[a-z0-9_]+)?$", key);
            Assert.False(string.IsNullOrWhiteSpace(text), key);
            // Braces would be read as variables, brackets stripped as BBCode,
            // and dashes are against the writing style.
            Assert.DoesNotContain(text, c => "{}[]–—".Contains(c));
            Assert.EndsWith(".", text);
        }
    }

    [Fact]
    public void EveryLanguage_HasTheDescriptionInterfaceStrings()
    {
        var wanted = Table("eng", "ui.json").Keys
            .Where(k => k.Contains("DESCRIBE") || k.StartsWith("DESCRIPTION.") || k == "BUFFERS.DESCRIPTION")
            .ToList();
        Assert.NotEmpty(wanted);
        foreach (var language in new[] { "deu", "esp", "fra", "ita", "jpn", "kor", "pol", "ptb", "rus", "spa", "tha", "tur", "zhs" })
        {
            var table = Table(language, "ui.json");
            Assert.All(wanted, key => Assert.True(table.ContainsKey(key), $"{language} is missing {key}"));
        }
    }
}
