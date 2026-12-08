// A thing that may have a visual description.
using SayTheSpire2.Localization;

namespace SayTheSpire2.Descriptions;

/// <summary>
/// Identifies one describable thing: its key in the descriptions table, the
/// name spoken before the description, and an optional look variant (such as
/// the game's phobia mode art) tried before the base key.
/// </summary>
public sealed record DescriptionTarget(string Key, Message Name, string? Variant = null);
