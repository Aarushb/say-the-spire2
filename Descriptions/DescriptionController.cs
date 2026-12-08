// Handles the describe keys and tracks the thing last moved to.
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Bestiary;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using SayTheSpire2.Buffers;
using SayTheSpire2.Localization;
using SayTheSpire2.Speech;
using SayTheSpire2.UI;
using SayTheSpire2.Views;

namespace SayTheSpire2.Descriptions;

/// <summary>Speaks descriptions of the focused thing and of the surroundings.</summary>
public static class DescriptionController
{
    private static MapPoint? _browsed;

    private static readonly System.Reflection.FieldInfo SelectedEntryField =
        AccessTools.Field(typeof(NBestiary), "_selectedEntry")!;

    // Keys already read automatically. Lasts until the game closes.
    private static readonly HashSet<string> _autoRead = new();
    private static Settings.BoolSetting? _autoReadSetting;

    /// <summary>Adds the descriptions settings category.</summary>
    public static void RegisterSettings(Settings.CategorySetting root)
    {
        var category = new Settings.CategorySetting("descriptions",
            LocalizationManager.GetOrDefault("ui", "DESCRIPTION.SETTINGS.CATEGORY", "Descriptions"));
        root.Add(category);
        _autoReadSetting = new Settings.BoolSetting("auto_read",
            LocalizationManager.GetOrDefault("ui", "DESCRIPTION.SETTINGS.AUTO_READ", "Read New Descriptions Automatically"),
            false, localizationKey: "DESCRIPTION.SETTINGS.AUTO_READ");
        category.Add(_autoReadSetting);
    }

    /// <summary>Queues the descriptions not yet heard, when the setting is on.</summary>
    private static void ReadNew(DescriptionTarget? focused, IReadOnlyList<DescriptionTarget> surroundings)
    {
        if (_autoReadSetting?.Value != true) return;
        ReadOnce(focused, includeName: false);
        foreach (var target in surroundings)
            ReadOnce(target, includeName: true);
    }

    /// <summary>Queues one description unless it has been read before.</summary>
    private static void ReadOnce(DescriptionTarget? target, bool includeName)
    {
        if (target != null && DescriptionLookup.Describe(target, includeName) is { } message
            && _autoRead.Add($"{target.Key}.{target.Variant}"))
            SpeechManager.Output(message);
    }

    /// <summary>Records the node reached by browsing the map, which focus does not follow.</summary>
    public static void SetBrowsed(MapPoint? point)
    {
        _browsed = point;
        Refill(BufferManager.Instance);
    }

    /// <summary>The thing last moved to: a browsed map node, else the focused element.</summary>
    public static DescriptionTarget? Focused()
    {
        if (_browsed != null && NMapScreen.Instance?.IsOpen == true)
            return DescriptionTargets.MapPointKind(_browsed);

        var element = UIManager.CurrentElement;
        // Element reads on a freed control throw.
        if (element is UI.Elements.ProxyElement { Control: { } control } && !GodotObject.IsInstanceValid(control))
            element = null;
        return element?.GetDescriptionTarget() ?? SubjectOfScreen();
    }

    /// <summary>
    /// Called after a focus change has set up the buffers. A focus change also
    /// takes over from any node reached by map browsing.
    /// </summary>
    public static void OnFocusChanged(BufferManager buffers)
    {
        _browsed = null;
        var (focused, surroundings) = Refill(buffers);
        ReadNew(focused, surroundings);
    }

    /// <summary>Puts the current descriptions in the buffer and returns what they were.</summary>
    private static (DescriptionTarget?, IReadOnlyList<DescriptionTarget>) Refill(BufferManager buffers)
    {
        var focused = Focused();
        var surroundings = Surroundings.Current();
        if (buffers.GetBuffer("description") is DescriptionBuffer buffer)
        {
            buffer.Bind(focused, surroundings);
            buffers.EnableBuffer("description", !buffer.IsEmpty);
        }
        return (focused, surroundings);
    }

    /// <summary>
    /// What the current screen is about, for focus that has no description of
    /// its own. An ancient cannot take focus at all, and the merchant is hard
    /// to reach, so their screens stand for them. Focus outside those screens
    /// (relics, potions) is left alone.
    /// </summary>
    private static DescriptionTarget? SubjectOfScreen()
    {
        if (NMapScreen.Instance?.IsOpen == true) return null;
        var owner = NGame.Instance?.GetViewport()?.GuiGetFocusOwner();
        if (owner == null)
            return Surroundings.CurrentAncient() ?? (NMerchantRoom.Instance != null ? Merchant() : null);

        for (Node? node = owner; node != null; node = node.GetParent())
        {
            if (node is NAncientEventLayout) return Surroundings.CurrentAncient();
            if (node is NMerchantRoom) return Merchant();
            // The bestiary's move buttons and statistics are about the entry
            // selected in its list. The list entries speak for themselves.
            if (node is NBestiaryEntry) return null;
            if (node is NBestiary) return SelectedBestiaryEntry();
        }
        return null;
    }

    /// <summary>The entry selected in the open bestiary.</summary>
    private static DescriptionTarget? SelectedBestiaryEntry()
    {
        var selected = SelectedEntryField.GetValue(NBestiary.Instance) as Godot.Control;
        return BestiaryEntryView.FromControl(selected) is { } view ? DescriptionTargets.Bestiary(view) : null;
    }

    /// <summary>The merchant as a describable thing.</summary>
    private static DescriptionTarget Merchant() => DescriptionTargets.Named("npc.merchant", "MERCHANT");

    /// <summary>Speaks the description of the thing last moved to.</summary>
    public static void DescribeFocused() => Speak(new[] { Focused() }, includeName: false);

    /// <summary>Speaks the descriptions of the current place.</summary>
    public static void DescribeSurroundings() => Speak(Surroundings.Current(), includeName: true);

    /// <summary>Queues each available description, or says there is none.</summary>
    private static void Speak(IReadOnlyList<DescriptionTarget?> targets, bool includeName)
    {
        var spoke = false;
        foreach (var target in targets)
        {
            if (DescriptionLookup.Describe(target, includeName) is not { } message) continue;
            SpeechManager.Output(message);
            spoke = true;
        }
        if (!spoke)
            SpeechManager.Output(Message.Localized("ui", "DESCRIPTION.NONE"));
    }
}
