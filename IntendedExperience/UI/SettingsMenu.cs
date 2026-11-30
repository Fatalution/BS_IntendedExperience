using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components.Settings;
using BeatSaberMarkupLanguage.Parser;
using BeatSaberMarkupLanguage.Settings;
using HMUI;
using IntendedExperience.Compat;
using IntendedExperience.Core;
using JetBrains.Annotations;
using SongCore;
using TMPro;
using UnityEngine;
using Zenject;

namespace IntendedExperience.UI;

/// <summary>Settings -> Mod Settings page.</summary>
[UsedImplicitly]
internal class SettingsMenu : IInitializable, IDisposable, INotifyPropertyChanged
{
#if GAME_1_29
    // BSML 1.6's mod list is too narrow for the name with a space.
    private const string MenuName = "IntendedExperience";
#else
    private const string MenuName = "Intended Experience";
#endif
    private const string ResourcePath = "IntendedExperience.UI.SettingsMenu.bsml";
    private const string RowResourcePath = "IntendedExperience.UI.MapRow.bsml";
    // Opacity of the type's other toggle labels while it's turned off.
    private const float TurnedOffLabelAlpha = 0.5f;
    // The brightness in the brightness toggle's label, which opens its slider popup when held.
    private const string BrightnessLinkId = "brightness";
    private const string ShowBrightnessEvent = "show-brightness";
    private const string HideBrightnessEvent = "hide-brightness";

    // ---- Map type switch: cells in MapCategory order ----
    // In caps by hand: CategoryPanel turns the labels' forced uppercase off to keep "v3/v4" lowercase.
    private static readonly List<object> CategoryNames = new() { "GLS (v3/v4)", "MODCHARTS", "CHROMA" };
    // Bound values that follow the picked type's Apply toggle: shown off and greyed out while it's off.
    private static readonly string[] TypeRuleProperties =
    {
        nameof(ApplyToRanked), nameof(ForceFullBrightness), nameof(RankedInteractable), nameof(BrightnessInteractable)
    };
    // Bound values that follow the picked map type.
    private static readonly string[] RuleProperties = TypeRuleProperties
        .Prepend(nameof(TypeEnabled))
        .Concat(new[] { nameof(BrightnessText), nameof(EffectsBrightness) })
        .ToArray();

    // ---- Services ----
    private readonly BSMLSettings bsmlSettings;
    private readonly BSMLParser bsmlParser;
    private readonly BeatmapLevelsModel beatmapLevelsModel;
    private readonly PluginConfig config;
    private readonly MasterSwitch masterSwitch;
    private readonly MapExclusions mapExclusions;
    private readonly BeatSaberPlusLights beatSaberPlusLights;
    private readonly SettingsSetterPrompt settingsSetterPrompt;
    private readonly StandardLevelDetailViewController levelDetailViewController;
    private readonly string rowTemplate;

    // ---- Parsed objects ----
    [UIParams]
    private readonly BSMLParserParams parserParams = null!;
    [UIObject("category-switch")]
    private readonly GameObject categorySwitch = null!;
    [UIObject("category-tabs")]
    private readonly GameObject categoryTabs = null!;
    [UIObject("type-panel")]
    private readonly GameObject typePanel = null!;
    [UIObject("type-rules")]
    private readonly GameObject typeRules = null!;
    [UIObject("ranked-toggle")]
    private readonly GameObject rankedToggle = null!;
    [UIObject("brightness-toggle")]
    private readonly GameObject brightnessToggleObject = null!;
    [UIComponent("brightness-toggle")]
    private readonly ToggleSetting brightnessToggle = null!;
    [UIComponent("brightness-popup")]
    private readonly ModalView brightnessPopup = null!;
    [UIObject("excluded-rows")]
    private readonly GameObject excludedRows = null!;
    [UIObject("included-rows")]
    private readonly GameObject includedRows = null!;

    // The type's other toggle labels, dimmed while it's turned off (the toggles grey out themselves).
    private TextMeshProUGUI[] typeRuleLabels = Array.Empty<TextMeshProUGUI>();
    private CategoryPanel? categoryPanel;
    private LinkHotspot? brightnessHotspot;
    private MapCategory selectedCategory = MapCategory.Gls;
    // The brightness picked in the open popup, not saved yet.
    private int? draftBrightness;

    public event PropertyChangedEventHandler? PropertyChanged;

    // ---- Settings ----
    [UIValue("enabled")]
    public bool Enabled
    {
        get => masterSwitch.Enabled;
        set => masterSwitch.Enabled = value;
    }

    // ---- Rules of the map type picked in the switch ----
    [UIValue("categories")]
    public List<object> Categories => CategoryNames;

    [UIValue("type-enabled")]
    public bool TypeEnabled
    {
        get => config.IsEnabled(selectedCategory);
        set
        {
            config.SetEnabled(selectedCategory, value);
            foreach (string property in TypeRuleProperties)
                NotifyChanged(property);
            UpdateTypeRulesState();
        }
    }

    [UIValue("apply-to-ranked-text")]
    public string ApplyToRankedText => $"Apply to {MenuText.Ranked} maps";

    // Shown off while the type is turned off; the saved value is kept for when it's back on.
    [UIValue("apply-to-ranked")]
    public bool ApplyToRanked
    {
        get => TypeEnabled && SelectedRules.ApplyToRanked;
        set
        {
            if (TypeEnabled)
                SelectedRules.ApplyToRanked = value;
        }
    }

    [UIValue("ranked-hint")]
    public string RankedHint => $"Applies IE to ranked {MenuText.MapsName(selectedCategory)}. Requires SongDetailsCache.";

    [UIValue("force-full-brightness")]
    public bool ForceFullBrightness
    {
        get => TypeEnabled && SelectedRules.ForceFullBrightness;
        set
        {
            if (TypeEnabled)
                SelectedRules.ForceFullBrightness = value;
        }
    }

    // The brightness is a hidden link: holding it opens a slider for it.
    [UIValue("brightness-text")]
    public string BrightnessText =>
        $"Set Effects Brightness to <link=\"{BrightnessLinkId}\">{EffectsBrightness}%</link>";

    [UIValue("brightness-hint")]
    public string BrightnessHint =>
        $"Raises a lower BeatSaberPlus effects brightness override to {EffectsBrightness}%. Requires BeatSaberPlus GameTweaker.";

    [UIValue("min-brightness")]
    public int MinBrightness => RuleSet.MinEffectsBrightness;

    [UIValue("max-brightness")]
    public int MaxBrightness => RuleSet.MaxEffectsBrightness;

    // The slider's value: a draft while the popup is open, saved only with its Save button. Writes while it's
    // closed (the slider echoing a value it was given) are ignored.
    [UIValue("effects-brightness")]
    public int EffectsBrightness
    {
        get => draftBrightness ?? SelectedRules.ClampedEffectsBrightness();
        set
        {
            if (draftBrightness == null || value < RuleSet.MinEffectsBrightness || value > RuleSet.MaxEffectsBrightness)
                return;

            draftBrightness = value;
            OnBrightnessChanged();
        }
    }

    // ---- Other launchers ----
    [UIValue("apply-to-replays")]
    public bool ApplyToReplays { get => config.ApplyToReplays; set => config.ApplyToReplays = value; }

    [UIValue("apply-in-multiplayer-plus")]
    public bool ApplyInMultiplayerPlus { get => config.ApplyInMultiplayerPlus; set => config.ApplyInMultiplayerPlus = value; }

    // ---- Menu ----
    [UIValue("tint-play-button")]
    public bool TintPlayButton { get => config.TintPlayButton; set => config.TintPlayButton = value; }

    [UIValue("show-tooltips")]
    public bool ShowTooltips { get => config.ShowTooltips; set => config.ShowTooltips = value; }

    [UIValue("show-in-settings-setter")]
    public bool ShowInSettingsSetter { get => config.ShowInSettingsSetter; set => config.ShowInSettingsSetter = value; }

    // ---- Optional mods (grey out their toggles when missing) ----
    [UIValue("settings-setter-available")]
    public bool SettingsSetterAvailable => settingsSetterPrompt.IsAvailable;

    [UIValue("multiplayer-plus-available")]
    public bool MultiplayerPlusAvailable => InstalledMods.MultiplayerPlus;

    // Also greyed out while the picked map type is turned off.
    [UIValue("ranked-interactable")]
    public bool RankedInteractable => TypeEnabled && InstalledMods.SongDetailsCache;

    [UIValue("brightness-interactable")]
    public bool BrightnessInteractable => TypeEnabled && beatSaberPlusLights.IsAvailable;

    // ---- Map lists set with the IE button ----
    [UIValue("exclusions-text")]
    public string ExclusionsText => ListTitle("Excluded maps", mapExclusions.ExcludedLevelIds);

    [UIValue("inclusions-text")]
    public string InclusionsText => ListTitle($"Included {MenuText.Ranked} maps", mapExclusions.IncludedLevelIds);

    // ---- Footer ----
    [UIValue("version-text")]
    public string VersionText => $"v{Plugin.Version}";

    private RuleSet SelectedRules => config.RulesFor(selectedCategory);

    public SettingsMenu(BSMLSettings bsmlSettings, BSMLParser bsmlParser, BeatmapLevelsModel beatmapLevelsModel,
        PluginConfig config, MasterSwitch masterSwitch, MapExclusions mapExclusions,
        BeatSaberPlusLights beatSaberPlusLights, SettingsSetterPrompt settingsSetterPrompt,
        StandardLevelDetailViewController levelDetailViewController)
    {
        this.bsmlSettings = bsmlSettings;
        this.bsmlParser = bsmlParser;
        this.beatmapLevelsModel = beatmapLevelsModel;
        this.config = config;
        this.masterSwitch = masterSwitch;
        this.mapExclusions = mapExclusions;
        this.beatSaberPlusLights = beatSaberPlusLights;
        this.settingsSetterPrompt = settingsSetterPrompt;
        this.levelDetailViewController = levelDetailViewController;
        rowTemplate = Utilities.GetResourceContent(typeof(SettingsMenu).Assembly, RowResourcePath);
    }

    public void Initialize()
    {
        bsmlSettings.AddSettingsMenu(MenuName, ResourcePath, this);
        masterSwitch.Changed += OnMasterSwitchChanged;
        mapExclusions.Changed += OnExclusionsChanged;
        Loader.SongsLoadedEvent += OnSongsLoaded;
    }

    public void Dispose()
    {
        Loader.SongsLoadedEvent -= OnSongsLoaded;
        mapExclusions.Changed -= OnExclusionsChanged;
        masterSwitch.Changed -= OnMasterSwitchChanged;
        bsmlSettings.RemoveSettingsMenu(this);
    }

    [UsedImplicitly]
    [UIAction("#post-parse")]
    private void PostParse()
    {
        typeRuleLabels = typeRules.GetComponentsInChildren<ToggleSetting>(true).Select(LabelOf).ToArray();
        var playButton = levelDetailViewController.GetComponentInChildren<StandardLevelDetailView>(true).actionButton;
        categoryPanel = new CategoryPanel(categoryTabs, categorySwitch, typePanel, playButton);
        categoryPanel.Select(selectedCategory);
        brightnessHotspot = LabelOf(brightnessToggle).gameObject.AddComponent<LinkHotspot>();
        brightnessHotspot.LinkId = BrightnessLinkId;
        brightnessHotspot.Held += OpenBrightnessSlider;
        brightnessPopup.blockerClickedEvent += CloseBrightnessSlider;
        brightnessPopup.gameObject.AddComponent<DisableListener>().Disabled += DropBrightnessDraft;
        UpdateTypeRulesState();
        UpdateHints();
        OnExclusionsChanged();
    }

    // Also switched from the song browser tab.
    private void OnMasterSwitchChanged() => NotifyChanged(nameof(Enabled));

    // The picked type's other toggles stay in place, greyed out while it's turned off.
    private void UpdateTypeRulesState()
    {
        foreach (var label in typeRuleLabels)
            label.alpha = TypeEnabled ? 1f : TurnedOffLabelAlpha;
    }

#if GAME_1_29
    private static TextMeshProUGUI LabelOf(ToggleSetting setting) => setting.text;
#else
    private static TextMeshProUGUI LabelOf(ToggleSetting setting) => setting.TextMesh;
#endif

    // The toggles re-read the picked type's rules.
    [UsedImplicitly]
    [UIAction("select-category")]
    private void SelectCategory(SegmentedControl segmentedControl, int index)
    {
        selectedCategory = (MapCategory)index;
        foreach (string property in RuleProperties)
            NotifyChanged(property);
        UpdateTypeRulesState();
        categoryPanel?.Select(selectedCategory);
        brightnessHotspot?.Refresh();
        UpdateHints();
    }

    // Only while the brightness toggle can be used; the slider starts at the saved value.
    private void OpenBrightnessSlider()
    {
        if (!BrightnessInteractable)
            return;

        draftBrightness = SelectedRules.ClampedEffectsBrightness();
        NotifyChanged(nameof(EffectsBrightness));
        parserParams.EmitEvent(ShowBrightnessEvent);
    }

    // However the popup goes away (Save, clicking off, leaving the page), an unsaved draft is dropped.
    private void DropBrightnessDraft()
    {
        if (draftBrightness == null)
            return;

        draftBrightness = null;
        OnBrightnessChanged();
    }

    [UsedImplicitly]
    [UIAction("brightness-save")]
    private void SaveBrightness()
    {
        if (draftBrightness is { } brightness)
            SelectedRules.EffectsBrightness = brightness;
        CloseBrightnessSlider();
    }

    // Also run by clicking off the popup.
    private void CloseBrightnessSlider()
    {
        DropBrightnessDraft();
        parserParams.EmitEvent(HideBrightnessEvent);
    }

    [UsedImplicitly]
    [UIAction("format-percent")]
    private string FormatPercent(object value) => $"{value}%";

    // The label's number and its link move; the hint names the new value.
    private void OnBrightnessChanged()
    {
        NotifyChanged(nameof(BrightnessText));
        brightnessHotspot?.Refresh();
        UpdateHints();
    }

    // Hints that depend on the picked map type.
    private void UpdateHints()
    {
        SetHoverHint(rankedToggle, RankedHint);
        SetHoverHint(brightnessToggleObject, BrightnessHint);
    }

    private static void SetHoverHint(GameObject? setting, string text)
    {
        var hoverHint = setting == null ? null : setting.GetComponentInChildren<HoverHint>(true);
        if (hoverHint != null)
            hoverHint.text = text;
    }

    [UsedImplicitly]
    [UIAction("clear-exclusions")]
    private void ClearExclusions() => mapExclusions.ClearExcluded();

    [UsedImplicitly]
    [UIAction("clear-inclusions")]
    private void ClearInclusions() => mapExclusions.ClearIncluded();

    // Custom map names are only known once SongCore has loaded the songs.
#if GAME_1_29
    private void OnSongsLoaded(Loader loader, ConcurrentDictionary<string, CustomPreviewBeatmapLevel> levels) => OnExclusionsChanged();
#else
    private void OnSongsLoaded(Loader loader, ConcurrentDictionary<string, BeatmapLevel> levels) => OnExclusionsChanged();
#endif

    private void OnExclusionsChanged()
    {
        RebuildRows(excludedRows, mapExclusions.ExcludedLevelIds, levelId => mapExclusions.SetExcluded(levelId, false));
        RebuildRows(includedRows, mapExclusions.IncludedLevelIds, levelId => mapExclusions.SetIncluded(levelId, false));
        NotifyChanged(nameof(ExclusionsText));
        NotifyChanged(nameof(InclusionsText));
    }

    private void NotifyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    // E.g. "Excluded maps: 3".
    private static string ListTitle(string name, IReadOnlyCollection<string> levelIds) =>
        $"{name}: {(levelIds.Count == 0 ? "none" : levelIds.Count.ToString())}";

    // One plain row per map inside the page's own scroll view; a nested list view doesn't lay out there.
    private void RebuildRows(GameObject? container, IEnumerable<string> levelIds, Action<string> remove)
    {
        if (container == null)
            return;

        foreach (Transform row in container.transform)
        {
            row.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(row.gameObject);
        }

        var rows = levelIds
            .Select(levelId => new MapRow(DisplayName(levelId), () => remove(levelId)))
            .OrderBy(row => row.MapName, StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
            bsmlParser.Parse(rowTemplate, container, row);
    }

    // Maps that aren't loaded (deleted, or SongCore still loading) fall back to their hash.
    private string DisplayName(string levelId)
    {
#if GAME_1_29
        var level = beatmapLevelsModel.GetLevelPreviewForLevelId(levelId);
        string? mappers = level?.levelAuthorName;
#elif GAME_1_40
        var level = beatmapLevelsModel.GetBeatmapLevel(levelId);
        string? mappers = level == null ? null : string.Join(", ", level.allMappers);
#else
        var level = beatmapLevelsModel.GetBeatmapLevel(levelId, true);
        string? mappers = level == null ? null : string.Join(", ", level.allMappers);
#endif
        if (level == null)
            return $"<color={MenuText.DimColor}>Unknown map ({CustomLevels.HashOf(levelId) ?? levelId})</color>";

        string mapperText = string.IsNullOrEmpty(mappers) ? string.Empty : $" <color={MenuText.DimColor}>[{mappers}]</color>";
        return $"{level.songName} <size=80%>- {level.songAuthorName}</size>{mapperText}";
    }

    /// <summary>Host for one row of an excluded or included map.</summary>
    private class MapRow
    {
        private readonly Action remove;

        [UIValue("map-name")]
        public string MapName { get; }

        public MapRow(string mapName, Action remove)
        {
            this.remove = remove;
            MapName = mapName;
        }

        [UsedImplicitly]
        [UIAction("remove")]
        private void Remove() => remove();
    }

    /// <summary>Reports when its object is disabled, e.g. a popup hidden or its page closed.</summary>
    private class DisableListener : MonoBehaviour
    {
        public event Action? Disabled;

        [UsedImplicitly]
        private void OnDisable() => Disabled?.Invoke();
    }
}
