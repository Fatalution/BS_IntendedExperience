using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using IPA.Config.Stores;
using IPA.Config.Stores.Attributes;
using IPA.Config.Stores.Converters;
using IntendedExperience.Core;
using JetBrains.Annotations;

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
    public virtual RuleSet Chroma { get; set; } = new();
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

    /// <summary>
    /// IE is on for a map type while any of its effects, environment or colors rules is. Chroma maps color their own
    /// lights, so their colors rule doesn't count.
    /// </summary>
    public bool IsEnabled(MapCategory category)
    {
        var rules = RulesFor(category);
        return rules.ForceAllEffects || rules.ForceMapEnvironment
                                     || (category != MapCategory.Chroma && rules.ForceIntendedColors);
    }

    public void SetEnabled(MapCategory category, bool enabled)
    {
        var rules = RulesFor(category);
        rules.ForceAllEffects = enabled;
        rules.ForceMapEnvironment = enabled;
        rules.ForceIntendedColors = enabled;
    }

    /// <summary>Sets each type's effects, environment and colors rules to its combined value.</summary>
    public void UnifyRules()
    {
        foreach (MapCategory category in Enum.GetValues(typeof(MapCategory)))
            SetEnabled(category, IsEnabled(category));
    }
}

/// <summary>The rules applied to one type of map; effects, environment and colors are set together.</summary>
internal class RuleSet
{
    // Range of EffectsBrightness, in percent.
    public const int MinEffectsBrightness = 50;
    public const int MaxEffectsBrightness = 100;

    public virtual bool ApplyToRanked { get; set; } = true;
    public virtual bool ForceAllEffects { get; set; } = true;
    public virtual bool ForceIntendedColors { get; set; } = true;
    public virtual bool ForceMapEnvironment { get; set; } = true;
    public virtual bool ForceFullBrightness { get; set; } = true;
    // The brightness ForceFullBrightness raises a lower GameTweaker override to, in percent.
    public virtual int EffectsBrightness { get; set; } = MaxEffectsBrightness;

    /// <summary>EffectsBrightness within its range, whatever the config file holds.</summary>
    public int ClampedEffectsBrightness() =>
        Math.Min(Math.Max(EffectsBrightness, MinEffectsBrightness), MaxEffectsBrightness);
}
