using System;
using System.ComponentModel;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using HMUI;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.UI;
using VRUIControls;
using Zenject;

namespace IntendedExperience.UI;

/// <summary>
/// Small button beside Play that turns IE off (excludes) or, on ranked maps whose type is turned off for ranked maps,
/// on (includes) for the selected map.
/// </summary>
[UsedImplicitly]
internal class IeButton : IInitializable, IDisposable, INotifyPropertyChanged
{
    private const string ResourcePath = "IntendedExperience.UI.IeButton.bsml";
    private const string OnText = "<color=" + MenuText.HighlightColor + ">IE</color>";
    private const string OffText = "<color=" + MenuText.DimColor + "><s>IE</s></color>";
    private const string OnHint = "Click to disable IE for this map. This will be saved.";
    private const string OffHint = "Click to enable IE for this map. This will be saved.";
    private const float DefaultSpacing = 1f;

    private readonly BSMLParser bsmlParser;
    private readonly LaunchPreview launchPreview;
    private readonly StandardLevelDetailViewController levelDetailViewController;
    private readonly HoverHintController hoverHintController;
    private readonly DiContainer container;

    [UIObject("ie-button")]
    private readonly GameObject ieButton = null!;

    private HoverHint? hoverHint;
    // Set by a click; the next refresh redraws the hint under the pointer with the new text.
    private bool hintRefreshPending;

    public event PropertyChangedEventHandler? PropertyChanged;

    // Only shown while IE is on, for maps it can affect (GLS maps, Chroma maps and modcharts), including ranked maps
    // whose type is turned off for ranked maps.
    [UIValue("button-visible")]
    public bool ButtonVisible => launchPreview.Enabled && (launchPreview.Qualifies || launchPreview.RankedTurnedOff);

    [UIValue("button-text")]
    public string ButtonText => launchPreview.ButtonOn ? OnText : OffText;

    private string HintText => launchPreview.ButtonOn ? OnHint : OffHint;

    public IeButton(BSMLParser bsmlParser, LaunchPreview launchPreview,
        StandardLevelDetailViewController levelDetailViewController, HoverHintController hoverHintController,
        DiContainer container)
    {
        this.bsmlParser = bsmlParser;
        this.launchPreview = launchPreview;
        this.levelDetailViewController = levelDetailViewController;
        this.hoverHintController = hoverHintController;
        this.container = container;
    }

    public void Initialize()
    {
        var levelDetailView = levelDetailViewController.GetComponentInChildren<StandardLevelDetailView>(true);
        var buttonRow = levelDetailView.actionButton.transform.parent.gameObject;
        bsmlParser.Parse(Utilities.GetResourceContent(typeof(IeButton).Assembly, ResourcePath), buttonRow, this);
        hoverHint = ieButton.GetComponent<HoverHint>();

        // Ignored by the row's layout so the row (and other mods' buttons in it) keeps its width.
        var pin = ieButton.AddComponent<PinRightOf>();
        pin.Target = (RectTransform)levelDetailView.actionButton.transform;
        var rowLayout = buttonRow.GetComponent<HorizontalLayoutGroup>();
        pin.Spacing = rowLayout != null ? rowLayout.spacing : DefaultSpacing;
        AddOwnRaycaster(buttonRow);

        launchPreview.Changed += Refresh;
        Refresh();
    }

    // The game's raycaster ignores points outside its view's canvas, which the button sticks out of beside Play.
    // A nested canvas with its own raycaster takes clicks over the button's whole area and keeps the view's curve.
    private void AddOwnRaycaster(GameObject buttonRow)
    {
        var canvas = ieButton.AddComponent<Canvas>();
        var viewCanvases = buttonRow.GetComponentsInParent<Canvas>(true);
        if (viewCanvases.Length > 0)
            canvas.additionalShaderChannels = viewCanvases[0].additionalShaderChannels;
        container.InstantiateComponent<VRGraphicRaycaster>(ieButton);
    }

    public void Dispose()
    {
        launchPreview.Changed -= Refresh;
    }

    [UsedImplicitly]
    [UIAction("toggle")]
    private void Toggle()
    {
        hintRefreshPending = true;
        launchPreview.ToggleButton();
    }

    // BSML's bound hover-hint would add a new hint on every change, so the existing one is updated here.
    private void Refresh()
    {
        if (hoverHint != null)
        {
            // A disabled hint gets no pointer events.
            hoverHint.enabled = launchPreview.ShowTooltips;
            hoverHint.text = HintText;
            // The game reads a hint's text only when the pointer enters.
            if (hintRefreshPending && hoverHint.enabled)
                hoverHintController.ShowHint(hoverHint);
        }
        hintRefreshPending = false;
        NotifyChanged(nameof(ButtonVisible));
        NotifyChanged(nameof(ButtonText));
    }

    private void NotifyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
