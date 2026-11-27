// SPDX-License-Identifier: GPL-3.0-only
using BepInEx.Configuration;

using T7UI.Core.Health;
using T7UI.Core.Settings;

namespace T7UI.Settings;

/// <summary>
/// The General, Features, Colours and Badge sections of t7sen.fm27.ui.cfg (REQ-SET-01,
/// REQ-SET-03, REQ-SET-05, REQ-SET-07). The Dev section stays in
/// DevSettings. Screens and General.DebugLog arrive in P6. Every key is bound in P2, including
/// the switches and colours of features built later (decision D-020).
/// </summary>
internal static class T7UISettings
{
    private const string General = "General";
    private const string Features = "Features";
    private const string Colours = "Colours";
    private const string Badge = "Badge";

    private static readonly Dictionary<string, ConfigEntry<bool>> Switches = new(StringComparer.Ordinal);
    private static readonly List<ColourPair> Pairs = new();

    private static Preset s_preset = Preset.Game;
    private static Preset? s_rejectedPreset;

    /// <summary>General.Enabled: the master switch. False removes every change live.</summary>
    internal static ConfigEntry<bool> Enabled { get; private set; } = null!;

    /// <summary>General.Preset as written in the file; read <see cref="ActivePreset"/> for the checked value.</summary>
    internal static ConfigEntry<Preset> PresetEntry { get; private set; } = null!;

    /// <summary>Badge.ShowOnMainMenu.</summary>
    internal static ConfigEntry<bool> BadgeOnMainMenu { get; private set; } = null!;

    /// <summary>Badge.ShowInGame: the badge in the game's top bar.</summary>
    internal static ConfigEntry<bool> BadgeInGame { get; private set; } = null!;

    /// <summary>The last preset that passed the check.</summary>
    internal static Preset ActivePreset => s_preset;

    /// <summary>Goes up by one after every check of the settings (first bind and every reload), so a feature that caches colours knows to work them out again.</summary>
    internal static int Version { get; private set; }

    /// <summary>
    /// Binds every key. The file gets each missing key with its comment, because the config
    /// still saves on set while this runs; the caller turns that off afterwards.
    /// </summary>
    internal static void Bind(ConfigFile config)
    {
        Enabled = config.Bind(General, "Enabled", true,
            "Master switch. false removes every T7UI change at once, without a restart.");
        PresetEntry = config.Bind(General, "Preset", Preset.Game,
            "Colours for T7UI's numbers: Game (the game's own attribute colours), KRoll93Style (16+ orange, 11+ green, 6+ white, below 6 grey) or ColourBlindSafe.");

        foreach (CatalogueEntry entry in FeatureCatalogue.Switchable)
        {
            Switches[entry.SwitchKey] = config.Bind(Features, entry.SwitchKey, true, entry.Description);
        }

        foreach (ValueScale scale in ValueScale.All)
        {
            string what = Describe(scale);
            ConfigEntry<string> thresholds = config.Bind(Colours, scale.Name + "Thresholds", string.Empty,
                $"Optional override for {what}: whole numbers going up, comma separated, for example 6, 11, 16. Leave empty to use the preset. Set together with {scale.Name}Colours.");
            ConfigEntry<string> colours = config.Bind(Colours, scale.Name + "Colours", string.Empty,
                $"Optional override for {what}: one #RRGGBBAA colour per band, one more than the thresholds, for example #9E9E9EFF, #FFFFFFFF, #4CAF50FF, #FF9800FF. Leave empty to use the preset.");
            Pairs.Add(new ColourPair(scale, thresholds, colours));
        }

        BadgeOnMainMenu = config.Bind(Badge, "ShowOnMainMenu", true, "Show the T7UI badge on the main menu.");
        BadgeInGame = config.Bind(Badge, "ShowInGame", true, "Show the T7UI badge in the game's top bar.");
    }

    /// <summary>The value of a Features switch by its key (for example "HealthBadge"); false for an unknown key.</summary>
    internal static bool IsSwitchOn(string switchKey)
    {
        return Switches.TryGetValue(switchKey, out ConfigEntry<bool>? entry) && entry.Value;
    }

    /// <summary>The checked colour override for a value kind; null means "use the preset".</summary>
    internal static ColourBands? ColourOverride(ValueScale scale)
    {
        foreach (ColourPair pair in Pairs)
        {
            if (ReferenceEquals(pair.Scale, scale))
            {
                return pair.LastGood;
            }
        }

        return null;
    }

    /// <summary>
    /// Checks the values BepInEx cannot check itself, after the first bind and after every
    /// reload. A rejected value keeps the last good one and logs one line naming the key, once
    /// per new bad value.
    /// </summary>
    internal static void Validate()
    {
        // BepInEx also accepts a number such as 7 for an enum, so the value is checked here.
        Preset preset = PresetEntry.Value;
        if (Enum.IsDefined(preset))
        {
            s_preset = preset;
            s_rejectedPreset = null;
        }
        else if (s_rejectedPreset != preset)
        {
            s_rejectedPreset = preset;
            Plugin.L.LogWarning(SettingsText.Ignored(General, "Preset", "not one of Game, KRoll93Style, ColourBlindSafe"));
        }

        foreach (ColourPair pair in Pairs)
        {
            pair.Check();
        }

        Version++;
    }

    private static string Describe(ValueScale scale)
    {
        return scale.Name switch
        {
            "Attribute" => "staff and player attributes (1 to 20)",
            "Condition" => "Condition % (0 to 100)",
            "Sharpness" => "Match Sharpness % (0 to 100)",
            "Jadedness" => "jadedness (about -500 fully rested to 1000 exhausted)",
            _ => scale.Name,
        };
    }

    private sealed class ColourPair
    {
        private string? _rejectedThresholds;
        private string? _rejectedColours;

        internal ColourPair(ValueScale scale, ConfigEntry<string> thresholds, ConfigEntry<string> colours)
        {
            Scale = scale;
            Thresholds = thresholds;
            Colours = colours;
        }

        internal ValueScale Scale { get; }

        internal ConfigEntry<string> Thresholds { get; }

        internal ConfigEntry<string> Colours { get; }

        internal ColourBands? LastGood { get; private set; }

        internal void Check()
        {
            string thresholds = Thresholds.Value ?? string.Empty;
            string colours = Colours.Value ?? string.Empty;
            ColourParse parse = ColourSettings.Parse(Scale, thresholds, colours);
            if (parse.IsValid)
            {
                LastGood = parse.Bands;
                _rejectedThresholds = null;
                _rejectedColours = null;
                return;
            }

            // The same bad pair is reported once, not again on every save of another key.
            if (string.Equals(thresholds, _rejectedThresholds, StringComparison.Ordinal)
                && string.Equals(colours, _rejectedColours, StringComparison.Ordinal))
            {
                return;
            }

            _rejectedThresholds = thresholds;
            _rejectedColours = colours;
            Plugin.L.LogWarning(SettingsText.Ignored(T7UISettings.Colours, parse.BadKey ?? Scale.Name, parse.Problem ?? "not valid"));
        }
    }
}
