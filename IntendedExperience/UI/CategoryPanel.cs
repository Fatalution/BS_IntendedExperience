using System;
using System.Linq;
using System.Reflection;
using BeatSaberMarkupLanguage;
using HMUI;
using IntendedExperience.Core;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IntendedExperience.UI;

/// <summary>
/// The map type tabs and the rules panel below them, drawn as one shape in the Play button's style
/// (gradient fill, border, outline) in the selected type's color.
/// </summary>
internal class CategoryPanel
{
    // ---- Layout (SettingsMenu.bsml) ----
    private const float TabHeight = 8f;
    // How far the tabs reach under the panel.
    private const float TabOverlap = 3f;
    private const float TabSpacing = 1f;
    // Tab labels' font size against the game's.
    private const float LabelScale = 1.3f;

    // ---- Play button style ----
    private const string BorderName = "Border";
    private const string OutlineName = "Outline";
    // The outline ring sits this far outside the border.
    private const float OutlineOutset = 0.5f;
    private const float BorderAlpha = 0.643f;
    private const float OutlineAlpha = 0.25f;

    // ---- Windows: the selected tab redrawn over the panel's top edge, joining the two shapes ----
    // Covers the panel's top border and outline.
    private const float WindowTop = 0.6f;
    // Fill window: below the panel's rounded corners, above the tab's bottom edge.
    private const float FillWindowDepth = 2f;
    // Keeps the tab's side borders out of the fill window between two tabs.
    private const float InnerSideInset = 0.6f;
    // Edge window: the tab's side borders down to the bottom of the panel's top border, drawn over its outline.
    private const float EdgeWindowDepth = 0.5f;

    // From one type's color to the next.
    private const float FadeSeconds = 0.1f;

    // ---- Fill brightness at the tab's top and the panel's bottom: one gradient over both ----
    private const float TopBrightness = 0.7f;
    private const float BottomBrightness = 0.3f;

    // Purple, green, orange in MapCategory order.
    private static readonly Color[] CategoryColors =
    {
        new(0.62f, 0.32f, 1f), new(0.2f, 0.7f, 0.35f), new(1f, 0.55f, 0.15f)
    };
    // Tabs not selected: a faint button behind the cell.
    private static readonly Color IdleTabColor = new(1f, 1f, 1f, 0.08f);
    private static readonly FieldInfo? GradientDirectionField =
        typeof(ImageView).GetField("_gradientDirection", BindingFlags.NonPublic | BindingFlags.Instance);

    private readonly Shape[] tabs;
    private readonly Shape panel;
    private readonly RectTransform panelRect;
    private readonly TabWindow fillWindow;
    private readonly TabWindow edgeWindow;
    private readonly ColorFade fade;

    private MapCategory selected;
    // The color on screen, mid-fade too; null before the first selection.
    private Color? shownColor;

    /// <param name="tabRow">Holds one background per tab, in MapCategory order.</param>
    /// <param name="tabSwitch">The segmented control over the tabs, whose labels get a larger, upright font.</param>
    /// <param name="panelObject">The rules panel, with its own background.</param>
    /// <param name="playButton">Source of the border and outline sprites.</param>
    public CategoryPanel(GameObject tabRow, GameObject tabSwitch, GameObject panelObject, Button playButton)
    {
        foreach (var label in tabSwitch.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            label.fontStyle &= ~(FontStyles.UpperCase | FontStyles.Italic);
            label.fontSize *= LabelScale;
            label.fontSizeMax *= LabelScale;
        }

        var playImages = playButton.GetComponentsInChildren<ImageView>(true);
        var border = playImages.FirstOrDefault(image => image.name == BorderName);
        var outline = playImages.FirstOrDefault(image => image.name == OutlineName);

        var tabFills = tabRow.GetComponentsInChildren<ImageView>(true)
            .Where(image => image.transform.parent == tabRow.transform)
            .ToArray();
        tabs = tabFills.Select(fill => new Shape(fill, border, outline)).ToArray();
        panel = new Shape(panelObject.GetComponent<ImageView>(), border, outline);
        panelRect = (RectTransform)panelObject.transform;
        // The gradient spans the panel's height, known only once it's laid out.
        panelObject.AddComponent<SizeListener>().Changed += () => ShowColor(shownColor ?? CategoryColors[(int)selected]);
        fade = panelObject.AddComponent<ColorFade>();
        fade.Step += ShowColor;

        // Over the panel's border layers, under its content.
        fillWindow = new TabWindow(panelObject.transform, nameof(fillWindow), tabFills[0], border, outline);
        fillWindow.SetSiblingIndex(panel.LayerCount);
        edgeWindow = new TabWindow(panelObject.transform, nameof(edgeWindow), tabFills[0], border, outline);
        edgeWindow.SetSiblingIndex(panel.LayerCount + 1);
    }

    // The shape moves to the tab at once; its color fades in unless nothing was shown yet.
    public void Select(MapCategory category)
    {
        selected = category;
        int index = (int)category;
        for (int i = 0; i < tabs.Length; i++)
        {
            if (i != index)
                tabs[i].SetIdle();
        }
        PlaceWindows(index);

        var color = CategoryColors[index];
        if (shownColor is { } from && panelRect.gameObject.activeInHierarchy)
        {
            // The new tab takes the current color until the fade's first step.
            ShowColor(from);
            fade.Run(from, color);
        }
        else
            ShowColor(color);
    }

    // Colors the selected tab and the panel.
    private void ShowColor(Color color)
    {
        shownColor = color;
        var tabTop = FillAt(color, TabHeight);
        var tabBottom = FillAt(color, -TabOverlap);
        tabs[(int)selected].SetColors(tabTop, tabBottom, color);
        panel.SetColors(FillAt(color, 0f), FillAt(color, -panelRect.rect.height), color);
        fillWindow.SetColors(tabTop, tabBottom, color);
        edgeWindow.SetColors(tabTop, tabBottom, color);
    }

    // The fill at a height above the panel's top, on one gradient from the tab's top to the panel's bottom.
    private Color FillAt(Color color, float height)
    {
        float span = TabHeight + Mathf.Max(panelRect.rect.height, 1f);
        float brightness = Mathf.Lerp(TopBrightness, BottomBrightness, (TabHeight - height) / span);
        return color * brightness;
    }

    // On the panel's sides the fill window takes in the tab's border and outline, covering the panel's rounded corner;
    // between tabs it leaves them out, and the edge window ends them at the panel's top border.
    private void PlaceWindows(int index)
    {
        int count = tabs.Length;
        float leftGrowth = index == 0 ? OutlineOutset : -InnerSideInset;
        float rightGrowth = index == count - 1 ? OutlineOutset : -InnerSideInset;
        fillWindow.Place(index, count, leftGrowth, rightGrowth, FillWindowDepth);
        edgeWindow.Place(index, count, 0f, 0f, EdgeWindowDepth);
    }

    private static Color Opaque(Color color) => new(color.r, color.g, color.b, 1f);

    private static Color WithAlpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

    private static void SetSolid(ImageView image, Color color)
    {
        image.gradient = false;
        image.color = color;
    }

    // color0 is the top of a vertical gradient.
    private static void SetVerticalGradient(ImageView image, Color top, Color bottom)
    {
        GradientDirectionField?.SetValue(image, Enum.ToObject(GradientDirectionField.FieldType, 1));
        image.gradient = true;
        image.color = Color.white;
        image.color0 = Opaque(top);
        image.color1 = Opaque(bottom);
    }

    // A child over the whole parent, ignored by the parent's layout.
    private static GameObject AddObject(Transform parent, string name)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        var rect = (RectTransform)gameObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return gameObject;
    }

    // A child image with template's sprite over the whole parent, grown by outset on every side.
    private static ImageView AddImage(Transform parent, string name, ImageView template, float outset)
    {
        var gameObject = AddObject(parent, name);
        var rect = (RectTransform)gameObject.transform;
        rect.offsetMin = -Vector2.one * outset;
        rect.offsetMax = Vector2.one * outset;

        var image = gameObject.AddComponent<ImageView>();
        image.raycastTarget = false;
        image.sprite = template.sprite;
        image.type = template.type;
        image.pixelsPerUnitMultiplier = template.pixelsPerUnitMultiplier;
        // Plain material: the Play button's own ones tint toward blue.
        image.material = Utilities.ImageResources.NoGlowMat;
        return image;
    }

    /// <summary>A copy of the selected tab inside the panel, clipped to a band at the panel's top edge.</summary>
    private class TabWindow
    {
        private readonly RectTransform mask;
        private readonly ImageView fill;
        private readonly Shape tab;

        public TabWindow(Transform panel, string name, ImageView tabTemplate, ImageView? border, ImageView? outline)
        {
            mask = (RectTransform)AddObject(panel, name).transform;
            mask.gameObject.AddComponent<RectMask2D>();
            fill = AddImage(mask, nameof(tab), tabTemplate, 0f);
            tab = new Shape(fill, border, outline);
        }

        public void SetSiblingIndex(int index) => mask.SetSiblingIndex(index);

        public void SetColors(Color top, Color bottom, Color edge) => tab.SetColors(top, bottom, edge);

        // Over tab index of count (equal cells, TabSpacing apart), grown sideways by the growths,
        // from depth below the panel's top to WindowTop above it.
        public void Place(int index, int count, float leftGrowth, float rightGrowth, float depth)
        {
            float left = index * TabSpacing / count;
            float right = left - (count - 1) * TabSpacing / count;
            mask.anchorMin = new Vector2((float)index / count, 1f);
            mask.anchorMax = new Vector2((float)(index + 1) / count, 1f);
            mask.offsetMin = new Vector2(left - leftGrowth, -depth);
            mask.offsetMax = new Vector2(right + rightGrowth, WindowTop);

            // Lined up with the tab behind the panel.
            fill.rectTransform.offsetMin = new Vector2(leftGrowth, depth - TabOverlap);
            fill.rectTransform.offsetMax = new Vector2(-rightGrowth, TabHeight - WindowTop);
        }
    }

    /// <summary>Steps a color from one value to another over FadeSeconds, once per frame.</summary>
    private class ColorFade : MonoBehaviour
    {
        private Color from;
        private Color to;
        private float progress;

        public event Action<Color>? Step;

        public void Run(Color fromColor, Color toColor)
        {
            from = fromColor;
            to = toColor;
            progress = 0f;
            enabled = true;
        }

        [UsedImplicitly]
        private void Awake() => enabled = false;

        [UsedImplicitly]
        private void Update()
        {
            progress = Mathf.Min(progress + Time.unscaledDeltaTime / FadeSeconds, 1f);
            Step?.Invoke(Color.Lerp(from, to, progress));
            if (progress >= 1f)
                enabled = false;
        }
    }

    /// <summary>Reports when its object's size changes, e.g. when it's laid out.</summary>
    private class SizeListener : MonoBehaviour
    {
        public event Action? Changed;

        [UsedImplicitly]
        private void OnRectTransformDimensionsChange() => Changed?.Invoke();
    }

    /// <summary>A background with the Play button's border and outline drawn over it, behind its content.</summary>
    private class Shape
    {
        private readonly ImageView fill;
        private readonly ImageView? border;
        private readonly ImageView? outline;

        // Layers placed before the parent's content.
        public int LayerCount => (border != null ? 1 : 0) + (outline != null ? 1 : 0);

        public Shape(ImageView fill, ImageView? borderTemplate, ImageView? outlineTemplate)
        {
            this.fill = fill;
            // The panel's own fog material ignores the color.
            fill.material = Utilities.ImageResources.NoGlowMat;
            var parent = fill.transform;
            if (borderTemplate != null)
            {
                border = AddImage(parent, BorderName, borderTemplate, 0f);
                border.transform.SetAsFirstSibling();
            }
            if (outlineTemplate != null)
            {
                outline = AddImage(parent, OutlineName, outlineTemplate, OutlineOutset);
                outline.transform.SetAsFirstSibling();
            }
        }

        public void SetColors(Color top, Color bottom, Color edge)
        {
            SetVerticalGradient(fill, top, bottom);
            SetEdges(true, edge);
        }

        public void SetIdle()
        {
            SetSolid(fill, IdleTabColor);
            SetEdges(false, IdleTabColor);
        }

        private void SetEdges(bool visible, Color color)
        {
            if (border != null)
            {
                border.gameObject.SetActive(visible);
                SetSolid(border, WithAlpha(color, BorderAlpha));
            }
            if (outline != null)
            {
                outline.gameObject.SetActive(visible);
                SetSolid(outline, WithAlpha(color, OutlineAlpha));
            }
        }
    }
}
