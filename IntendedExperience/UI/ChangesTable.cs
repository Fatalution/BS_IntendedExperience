using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;

namespace IntendedExperience.UI;

/// <summary>Rows of two left-aligned columns in one text, centred as a block and shrunk to fit if too wide.</summary>
[RequireComponent(typeof(TextMeshProUGUI))]
internal class ChangesTable : MonoBehaviour
{
    // Space between the longest left cell and the right column.
    private const float ColumnGap = 6f;

    private TextMeshProUGUI? text;
    // The text's own font size, before shrinking.
    private float fontSize;
    private IReadOnlyList<(string Left, string Right)> rows = Array.Empty<(string, string)>();

    public void SetRows(IReadOnlyList<(string Left, string Right)> newRows)
    {
        rows = newRows;
        Refresh();
    }

    private void Refresh()
    {
        if (text == null)
            return;

        // Measured without padding or shrinking: the preferred width includes the current margin.
        text.margin = Vector4.zero;
        text.fontSize = fontSize;
        if (rows.Count == 0)
        {
            text.text = string.Empty;
            return;
        }

        float rightColumn = rows.Max(row => text.GetPreferredValues(row.Left).x) + ColumnGap;
        float blockWidth = rightColumn + rows.Max(row => text.GetPreferredValues(row.Right).x);

        // Widths scale with the font size.
        float width = text.rectTransform.rect.width;
        if (width > 0f && blockWidth > width)
        {
            float scale = width / blockWidth;
            text.fontSize = fontSize * scale;
            rightColumn *= scale;
            blockWidth = width;
        }

        float leftPadding = Mathf.Max(0f, (width - blockWidth) / 2f);
        text.margin = new Vector4(leftPadding, 0f, 0f, 0f);

        string position = rightColumn.ToString(CultureInfo.InvariantCulture);
        text.text = string.Join("\n", rows.Select(row => $"{row.Left}<pos={position}>{row.Right}"));
    }

    [UsedImplicitly]
    private void Awake()
    {
        text = GetComponent<TextMeshProUGUI>();
        fontSize = text.fontSize;
    }

    [UsedImplicitly]
    private void OnEnable() => Refresh();

    [UsedImplicitly]
    private void OnRectTransformDimensionsChange() => Refresh();
}
