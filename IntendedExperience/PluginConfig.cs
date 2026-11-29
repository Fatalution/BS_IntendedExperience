using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using IPA.Config.Stores;
using IPA.Config.Stores.Attributes;
using IPA.Config.Stores.Converters;
using IPA.Utilities;
using IntendedExperience.Core;
using JetBrains.Annotations;
using Newtonsoft.Json.Linq;

[assembly: InternalsVisibleTo(GeneratedStore.AssemblyVisibilityTarget)]

namespace IntendedExperience;

[UsedImplicitly]
internal class PluginConfig
{
    // ---- Master switch ----
    public virtual bool Enabled { get; set; } = true;

    // ---- Rules, per map type ----
    [NonNullable]
    public virtual RuleSet Gls { get; set; } = new();
    [NonNullable]
    public virtual RuleSet Chroma { get; set; } = new() { ForceFullBrightness = false };
    [NonNullable]
    public virtual RuleSet Modcharts { get; set; } = new();

    // ---- Other launchers: replays (BeatLeader, ScoreSaber), BeatSaberPlus Multiplayer+ ----
    public virtual bool ApplyToReplays { get; set; } = true;
    public virtual bool ApplyInMultiplayerPlus { get; set; } = true;

    // ---- Menu ----
    public virtual bool TintPlayButton { get; set; } = true;
    public virtual bool ShowTooltips { get; set; } = true;
    public virtual bool ShowInSettingsSetter { get; set; } = false;

    // ---- Per map, set with the IE button ----
    [NonNullable, UseConverter(typeof(ListConverter<string>))]
    public virtual List<string> ExcludedLevelIds { get; set; } = new();
    // Ranked maps IE still applies to while their type is turned off for ranked maps.
    [NonNullable, UseConverter(typeof(ListConverter<string>))]
    public virtual List<string> IncludedLevelIds { get; set; } = new();

    /// <summary>Saves the config; called after in-place changes BSIPA can't detect (list edits).</summary>
    public virtual void Changed() { }

    public RuleSet RulesFor(MapCategory category) => category switch
    {
        MapCategory.Chroma => Chroma,
        MapCategory.Modcharts => Modcharts,
        _ => Gls
    };
}

/// <summary>The rules applied to one type of map.</summary>
internal class RuleSet
{
    /// <summary>IE sets all effects, the map's environment and the intended colors for this type.</summary>
    public virtual bool Enabled { get; set; } = true;
    public virtual bool ApplyToRanked { get; set; } = true;
    public virtual bool ForceFullBrightness { get; set; } = true;
}

/// <summary>
/// Carries over rule sets saved with separate effects, environment and colors toggles: a map type stays enabled if
/// any of them was on.
/// </summary>
internal static class PluginConfigMigration
{
    // ---- Old rule set keys ----
    private const string EffectsKey = "ForceAllEffects";
    private const string EnvironmentKey = "ForceMapEnvironment";
    private const string ColorsKey = "ForceIntendedColors";

    private static readonly string[] LegacyKeys = { EffectsKey, EnvironmentKey, ColorsKey };
    // Chroma maps color their own lights, so their colors toggle never changed anything.
    private static readonly string[] ChromaLegacyKeys = { EffectsKey, EnvironmentKey };

    private static readonly Dictionary<string, Func<PluginConfig, RuleSet>> RuleSets = new()
    {
        { nameof(PluginConfig.Gls), config => config.Gls },
        { nameof(PluginConfig.Chroma), config => config.Chroma },
        { nameof(PluginConfig.Modcharts), config => config.Modcharts }
    };

    /// <summary>
    /// Reads the saved file before BSIPA loads it (and drops the old keys), returning each old rule set's
    /// <see cref="RuleSet.Enabled"/> by property name.
    /// </summary>
    public static Dictionary<string, bool> ReadLegacyRules(string configName)
    {
        var enabledByRuleSet = new Dictionary<string, bool>();
        string path = Path.Combine(UnityGame.UserDataPath, configName + ".json");
        if (!File.Exists(path))
            return enabledByRuleSet;

        try
        {
            var root = JObject.Parse(File.ReadAllText(path));
            foreach (string name in RuleSets.Keys)
            {
                if (root[name] is not JObject rules || rules.ContainsKey(nameof(RuleSet.Enabled))
                    || !LegacyKeys.Any(rules.ContainsKey))
                    continue;

                var keys = name == nameof(PluginConfig.Chroma) ? ChromaLegacyKeys : LegacyKeys;
                enabledByRuleSet[name] = keys.Any(key => rules.Value<bool?>(key) ?? true);
            }
        }
        catch (Exception e)
        {
            Plugin.Log.Warn($"Couldn't read old settings: {e.Message}");
        }
        return enabledByRuleSet;
    }

    public static void Apply(PluginConfig config, Dictionary<string, bool> enabledByRuleSet)
    {
        foreach (var pair in enabledByRuleSet.Where(pair => !pair.Value))
        {
            RuleSets[pair.Key](config).Enabled = false;
            Plugin.Log.Info($"Old settings had every rule off for {pair.Key}, so it's now disabled.");
        }
    }
}
