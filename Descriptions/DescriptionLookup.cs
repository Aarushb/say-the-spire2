// Turns a description target into speakable text.
using SayTheSpire2.Localization;

namespace SayTheSpire2.Descriptions;

/// <summary>Reads the descriptions localization table.</summary>
public static class DescriptionLookup
{
    private const string Table = "descriptions";

    /// <summary>
    /// The description, or null when none is written. The name goes first only
    /// when asked: the focused thing has just been announced, so repeating its
    /// name adds nothing, while the surroundings need saying what they are.
    /// </summary>
    public static Message? Describe(DescriptionTarget? target, bool includeName = true)
    {
        if (target == null) return null;
        var key = ResolveKey(target);
        if (key == null) return null;
        var text = Message.Localized(Table, key);
        return includeName ? Message.Join(". ", target.Name, text) : text;
    }

    /// <summary>The table key to use for a target, preferring its variant.</summary>
    private static string? ResolveKey(DescriptionTarget target)
    {
        if (target.Variant != null)
        {
            var variantKey = $"{target.Key}.{target.Variant}";
            if (LocalizationManager.Has(Table, variantKey)) return variantKey;
        }
        return LocalizationManager.Has(Table, target.Key) ? target.Key : null;
    }
}
