// Handles the describe keys and tracks the thing last moved to.
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using SayTheSpire2.Buffers;
using SayTheSpire2.Localization;
using SayTheSpire2.Speech;
using SayTheSpire2.UI;

namespace SayTheSpire2.Descriptions;

/// <summary>Speaks descriptions of the focused thing and of the surroundings.</summary>
public static class DescriptionController
{
    private static MapPoint? _browsed;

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
    public static void SetBrowsed(MapPoint? point) => _browsed = point;

    /// <summary>The thing last moved to: a browsed map node, else the focused element.</summary>
    public static DescriptionTarget? Focused()
    {
        if (_browsed != null && NMapScreen.Instance?.IsOpen == true)
            return DescriptionTargets.MapPointKind(_browsed);

        if (AncientInFront() is { } ancient) return ancient;

        var element = UIManager.CurrentElement;
        if (element == null) return null;
        // Element reads on a freed control throw.
        if (element is UI.Elements.ProxyElement { Control: { } control } && !GodotObject.IsInstanceValid(control))
            return null;
        return element.GetDescriptionTarget();
    }

    /// <summary>
    /// Called after a focus change has set up the buffers. A focus change also
    /// takes over from any node reached by map browsing.
    /// </summary>
    public static void OnFocusChanged(BufferManager buffers)
    {
        _browsed = null;

        if (buffers.GetBuffer("description") is not DescriptionBuffer buffer) return;
        var focused = Focused();
        var surroundings = Surroundings.Current();
        buffer.Bind(focused, surroundings);
        if (!buffer.IsEmpty)
            buffers.EnableBuffer("description", true);
        ReadNew(focused, surroundings);
    }

    /// <summary>
    /// The ancient being visited, when focus is on its dialogue, its choices or
    /// nothing at all. The ancient itself can never take focus, and its screen
    /// is all about it. Focus elsewhere (relics, potions) is left alone.
    /// </summary>
    private static DescriptionTarget? AncientInFront()
    {
        if (NMapScreen.Instance?.IsOpen == true) return null;
        var owner = NRun.Instance?.GetViewport()?.GuiGetFocusOwner();
        var inLayout = owner == null;
        for (Node? node = owner; node != null && !inLayout; node = node.GetParent())
            inLayout = node is NAncientEventLayout;
        return inLayout ? Surroundings.CurrentAncient() : null;
    }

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
