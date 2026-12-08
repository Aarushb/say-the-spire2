// Works out what "where you are" means at the moment of asking.
using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using SayTheSpire2.Localization;

namespace SayTheSpire2.Descriptions;

/// <summary>Resolves the targets describing the current place.</summary>
public static class Surroundings
{
    /// <summary>
    /// The open map and its act, else the main menu, else the current room.
    /// Empty when none of those apply.
    /// </summary>
    public static IReadOnlyList<DescriptionTarget> Current()
    {
        try
        {
            if (NGame.Instance?.MainMenu != null)
                return new[] { DescriptionTargets.Named("world.main_menu", "MAIN_MENU") };

            if (RunManager.Instance?.IsInProgress != true) return Array.Empty<DescriptionTarget>();
            var state = RunManager.Instance.DebugOnlyGetState();
            if (state == null) return Array.Empty<DescriptionTarget>();

            if (NMapScreen.Instance?.IsOpen == true)
                return new[] { DescriptionTargets.Named("world.map", "MAP", ActVariant(state.Act)), Act(state.Act) };

            var target = state.CurrentRoom switch
            {
                EventRoom room => Event(room.CanonicalEvent),
                MerchantRoom => DescriptionTargets.Named("room.merchant", "MERCHANT_ROOM"),
                TreasureRoom => DescriptionTargets.Named("room.treasure", "TREASURE_ROOM", ActVariant(state.Act)),
                RestSiteRoom => DescriptionTargets.Named("room.rest_site", "REST_SITE", ActVariant(state.Act)),
                CombatRoom room => Arena(room.Encounter) ?? Act(state.Act),
                _ => null,
            };
            return target == null ? Array.Empty<DescriptionTarget>() : new[] { target };
        }
        catch (Exception e)
        {
            Log.Error($"[AccessibilityMod] Surroundings lookup failed: {e}");
            return Array.Empty<DescriptionTarget>();
        }
    }

    /// <summary>The ancient whose event is the current room, or null.</summary>
    public static DescriptionTarget? CurrentAncient()
    {
        if (RunManager.Instance?.IsInProgress != true) return null;
        return RunManager.Instance.DebugOnlyGetState()?.CurrentRoom
            is EventRoom { CanonicalEvent: AncientEventModel model }
            ? Event(model)
            : null;
    }

    /// <summary>The map, rest sites and chests are drawn differently in each act.</summary>
    private static string ActVariant(ActModel act) => act.Id.Entry.ToLowerInvariant();

    /// <summary>The background of an act.</summary>
    private static DescriptionTarget Act(ActModel act) =>
        new($"act.{act.Id.Entry}", Message.Raw(act.Title.GetFormattedText()));

    /// <summary>An event's illustration. Ancients have their own key prefix.</summary>
    private static DescriptionTarget Event(EventModel model)
    {
        var prefix = model is AncientEventModel ? "ancient" : "event";
        return new DescriptionTarget($"{prefix}.{model.Id.Entry}",
            Message.Raw(model.Title.GetFormattedText()), DescriptionTargets.PhobiaVariant());
    }

    /// <summary>An encounter's own arena, or null when it uses the act background.</summary>
    private static DescriptionTarget? Arena(EncounterModel encounter)
    {
        var key = $"arena.{encounter.Id.Entry}";
        return LocalizationManager.Has("descriptions", key)
            ? new DescriptionTarget(key, Message.Raw(encounter.Title.GetFormattedText()))
            : null;
    }
}
