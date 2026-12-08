// Turns a description target into speakable text.
using SayTheSpire2.Localization;

namespace SayTheSpire2.Descriptions;

/// <summary>Reads the descriptions localization table.</summary>
public static class DescriptionLookup
{
    private const string Table = "descriptions";

    /// <summary>The name followed by the description, or null when none is written.</summary>
    public static Message? Describe(DescriptionTarget? target)
    {
        if (target == null) return null;
        var key = ResolveKey(target);
        return key == null ? null : Message.Join(". ", target.Name, Message.Localized(Table, key));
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
