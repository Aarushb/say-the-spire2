// Builds description targets, keeping the key scheme in one place.
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using SayTheSpire2.Localization;
using SayTheSpire2.Map;
using SayTheSpire2.Views;

namespace SayTheSpire2.Descriptions;

/// <summary>Factories for every kind of describable thing.</summary>
public static class DescriptionTargets
{
    /// <summary>A creature in combat: a monster, a pet or a player's character.</summary>
    public static DescriptionTarget? Creature(CreatureView view)
    {
        if (view.CharacterId is { } characterId)
            return new DescriptionTarget($"character.{characterId}", Message.Raw(view.Name));
        if (view.MonsterId is { } monsterId)
            return new DescriptionTarget($"monster.{monsterId}", Message.Raw(view.Name), PhobiaVariant());
        return null;
    }

    /// <summary>
    /// A bestiary entry. Entries the player has not discovered are hidden on
    /// screen, so they have nothing to describe.
    /// </summary>
    public static DescriptionTarget? Bestiary(BestiaryEntryView view)
    {
        if (view.IsUnknown || view.IsUnderConstruction) return null;
        var name = Message.Raw(view.EntryTitle);
        if (view.MonsterId is { } monsterId)
            return new DescriptionTarget($"monster.{monsterId}", name, PhobiaVariant());
        return view.EncounterId is { } encounterId
            ? new DescriptionTarget($"encounter.{encounterId}", name, PhobiaVariant())
            : null;
    }

    /// <summary>A playable character outside combat.</summary>
    public static DescriptionTarget Character(CharacterModel character) =>
        new($"character.{character.Id.Entry}", Message.Raw(character.Title.GetFormattedText()));

    /// <summary>A kind of map node. Says nothing the node's icon does not show.</summary>
    public static DescriptionTarget? MapPointKind(MapPoint point)
    {
        var id = point.PointType switch
        {
            MapPointType.Unknown => "unknown",
            MapPointType.Shop => "shop",
            MapPointType.Treasure => "treasure",
            MapPointType.RestSite => "rest_site",
            MapPointType.Monster => "monster",
            MapPointType.Elite => "elite",
            MapPointType.Boss => "boss",
            MapPointType.Ancient => "ancient",
            _ => null,
        };
        return id == null
            ? null
            : new DescriptionTarget($"node.{id}", Message.Raw(MapNode.GetPointDisplayName(point)), PictureOf(point));
    }

    /// <summary>
    /// Boss and ancient nodes are drawn with their own picture, so their text
    /// is picked by who waits there. Other nodes share one icon per type.
    /// </summary>
    private static string? PictureOf(MapPoint point)
    {
        if (point.PointType is not (MapPointType.Boss or MapPointType.Ancient)) return null;
        var state = RunManager.Instance?.DebugOnlyGetState();
        if (state == null) return null;
        if (point.PointType == MapPointType.Ancient)
            return state.Act.Ancient.Id.Entry.ToLowerInvariant();
        var boss = point == state.Map.SecondBossMapPoint ? state.Act.SecondBossEncounter : state.Act.BossEncounter;
        return boss?.Id.Entry.ToLowerInvariant();
    }

    /// <summary>A target whose name is one of the mod's own strings.</summary>
    public static DescriptionTarget Named(string key, string nameKey, string? variant = null) =>
        new(key, Message.Localized("ui", $"DESCRIPTION.NAMES.{nameKey}"), variant);

    /// <summary>The variant to try while the game shows its phobia mode art.</summary>
    public static string? PhobiaVariant() =>
        SaveManager.Instance?.PrefsSave?.PhobiaMode == true ? "phobia" : null;
}
