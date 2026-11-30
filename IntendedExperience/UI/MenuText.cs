using IntendedExperience.Core;
using UnityEngine;

namespace IntendedExperience.UI;

/// <summary>Colors and wording shared by IE's menu texts, not hover hints (white background).</summary>
internal static class MenuText
{
    // ---- Colors ----
    /// <summary>Same orange as the tinted Play button.</summary>
    public const string HighlightColor = "#FF9933";
    public const string RankedColor = "#FFD54F";
    public const string DimColor = "#808080";

    // ---- The word "ranked" ----
    public const string Ranked = "<color=" + RankedColor + ">ranked</color>";
    public const string RankedTitle = "<color=" + RankedColor + ">Ranked</color>";

    // How far the map type colors move toward white in text, for contrast on the dark menu.
    private const float TextWhiteness = 0.25f;

    // Map type colors in MapCategory order: purple, green, orange.
    private static readonly Color[] CategoryColors =
    {
        new(0.62f, 0.32f, 1f), new(0.2f, 0.7f, 0.35f), new(1f, 0.55f, 0.15f)
    };

    public static Color CategoryColor(MapCategory category) => CategoryColors[(int)category];

    /// <summary>The map type in the tab's header in its color, e.g. "GLS (v3/v4)"; legacy maps stay white.</summary>
    public static string TypeName(MapCategory? category) => category switch
    {
        MapCategory.Gls => Colored("GLS (v3/v4)", MapCategory.Gls),
        MapCategory.Modcharts => Colored("Modchart", MapCategory.Modcharts),
        MapCategory.Chroma => Colored("Chroma", MapCategory.Chroma),
        _ => "Legacy"
    };

    /// <summary>Maps of a type in a sentence, e.g. "GLS (v3/v4) maps".</summary>
    public static string MapsName(MapCategory category) => category switch
    {
        MapCategory.Modcharts => "modcharts",
        MapCategory.Chroma => "Chroma maps",
        _ => "GLS (v3/v4) maps"
    };

    private static string Colored(string text, MapCategory category) =>
        $"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(CategoryColor(category), Color.white, TextWhiteness))}>{text}</color>";
}
