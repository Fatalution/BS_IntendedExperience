using System;
using System.ComponentModel;
using System.Linq;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.GameplaySetup;
using IntendedExperience.Core;
using JetBrains.Annotations;
using TMPro;
using Zenject;

namespace IntendedExperience.UI;

/// <summary>Gameplay setup tab: the mod's on/off switch and what launching the selected map changes.</summary>
[UsedImplicitly]
internal class MapTab : IInitializable, IDisposable, INotifyPropertyChanged
{
    private const string TabName = "Intended Experience";
    private const string ResourcePath = "IntendedExperience.UI.MapTab.bsml";

    // IE only applies to solo-style launches (Solo, Party, and mod flows like Multiplayer+), not Online or Campaign.
    private const MenuType TabMenus = MenuType.Solo | MenuType.Custom;

    private const string NothingToChangeText = "<color=" + MenuText.HighlightColor + ">Nothing to change.</color>";
    private const string WillApplyText = "<color=" + MenuText.HighlightColor + ">This launch will apply:</color>";

    private readonly GameplaySetup gameplaySetup;
    private readonly LaunchPreview launchPreview;
    private readonly MasterSwitch masterSwitch;

    // Set by BSML when the tab is first shown.
    [UIComponent("changes-text")]
    private readonly TextMeshProUGUI changesText = null!;
    private ChangesTable? changesTable;

    public event PropertyChangedEventHandler? PropertyChanged;

    [UIValue("enabled")]
    public bool Enabled
    {
        get => masterSwitch.Enabled;
        set => masterSwitch.Enabled = value;
    }

    // E.g. "GLS (v3/v4) · Ranked".
    [UIValue("map-type-text")]
    public string MapTypeText
    {
        get
        {
            if (launchPreview.Map == null)
                return "No map selected.";

            string type = $"<b>{MenuText.TypeName(launchPreview.Category)}</b>";
            return launchPreview.Ranked ? $"{type} · {MenuText.RankedTitle}" : type;
        }
    }

    // One centred line: what IE will do with this map.
    [UIValue("status-text")]
    public string StatusText
    {
        get
        {
            if (launchPreview.Map == null)
                return "";
            if (!masterSwitch.Enabled)
                return "Intended Experience is turned off.";
            if (launchPreview is { TypeTurnedOff: true, Category: { } turnedOffCategory })
                return $"Turned off for {MenuText.MapsName(turnedOffCategory)} in settings.";
            if (launchPreview is { SkippedRanked: true, Category: { } category })
                return $"Turned off for {MenuText.Ranked} {MenuText.MapsName(category)} in settings.";
            if (!launchPreview.Qualifies)
                return NothingToChangeText;
            if (launchPreview.Excluded)
                return "Excluded with the IE button.";
            if (launchPreview.Plan.IsEmpty)
                return NothingToChangeText;

            return WillApplyText;
        }
    }

    // One row per change: the setting, then the change.
    private (string Left, string Right)[] ChangeRows => AppliesChanges
        ? launchPreview.Plan.Changes().Select(change => (change.Setting, $"{change.From} -> {change.To}")).ToArray()
        : Array.Empty<(string, string)>();

    private bool AppliesChanges => launchPreview.Map != null && masterSwitch.Enabled && launchPreview.Qualifies
                                   && !launchPreview.Excluded && !launchPreview.Plan.IsEmpty;

    public MapTab(GameplaySetup gameplaySetup, LaunchPreview launchPreview, MasterSwitch masterSwitch)
    {
        this.gameplaySetup = gameplaySetup;
        this.launchPreview = launchPreview;
        this.masterSwitch = masterSwitch;
    }

    public void Initialize()
    {
        gameplaySetup.AddTab(TabName, ResourcePath, this, TabMenus);
        launchPreview.Changed += NotifyAllChanged;
        masterSwitch.Changed += NotifyAllChanged;
    }

    public void Dispose()
    {
        masterSwitch.Changed -= NotifyAllChanged;
        launchPreview.Changed -= NotifyAllChanged;
        gameplaySetup.RemoveTab(TabName);
    }

    [UIAction("#post-parse")]
    [UsedImplicitly]
    private void PostParse()
    {
        changesTable = changesText.gameObject.AddComponent<ChangesTable>();
        changesTable.SetRows(ChangeRows);
    }

    private void NotifyAllChanged()
    {
        NotifyChanged(nameof(Enabled));
        NotifyChanged(nameof(MapTypeText));
        NotifyChanged(nameof(StatusText));
        changesTable?.SetRows(ChangeRows);
    }

    private void NotifyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
