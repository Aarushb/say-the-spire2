// Minimal stand ins for the game and Godot dependent types that the linked
// source files touch, so the tests build without the game installed.
using System.Collections.Generic;

namespace MegaCrit.Sts2.Core.Entities.Creatures
{
    /// <summary>Only the member the source filter reads.</summary>
    public class Creature
    {
        public bool IsPlayer { get; set; }
    }
}

namespace MegaCrit.Sts2.Core.Context
{
    /// <summary>No creature is the local player in tests.</summary>
    public static class LocalContext
    {
        public static bool IsMe(MegaCrit.Sts2.Core.Entities.Creatures.Creature creature) => false;
    }
}

namespace MegaCrit.Sts2.Core.Logging
{
    /// <summary>Discards log lines.</summary>
    public static class Log
    {
        public static void Info(string message) { }
        public static void Error(string message) { }
    }
}

namespace SayTheSpire2.Localization
{
    /// <summary>A table of keys that tests fill in directly.</summary>
    public static class LocalizationManager
    {
        public static HashSet<string> Keys { get; } = new();

        public static bool Has(string table, string key) => Keys.Contains($"{table}.{key}");

        // The English icon names Message looks up while stripping BBCode.
        private static readonly Dictionary<string, string> Icons = new()
        {
            ["ICONS.ENERGY"] = "Energy",
            ["ICONS.STAR"] = "Star",
            ["ICONS.GOLD"] = "Gold",
            ["ICONS.CARD"] = "Card",
            ["ICONS.CHEST"] = "Chest",
        };

        public static string GetOrDefault(string table, string key, string defaultValue = "") =>
            Icons.TryGetValue(key, out var text) ? text : defaultValue;
    }
}
