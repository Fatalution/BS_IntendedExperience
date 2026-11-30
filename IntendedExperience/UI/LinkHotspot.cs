using System;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IntendedExperience.UI;

/// <summary>
/// An invisible target exactly over one &lt;link&gt; of a text, following it as the text changes,
/// that reports a press held on it.
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
internal class LinkHotspot : MonoBehaviour
{
    // How long a press has to stay on the target.
    private const float HoldSeconds = 0.75f;

    private TextMeshProUGUI? text;
    private RectTransform? target;

    public string LinkId { get; set; } = string.Empty;

    public event Action? Held;

    /// <summary>Moves the target over the link; call after the text changes.</summary>
    public void Refresh()
    {
        if (text == null || target == null)
            return;

        text.ForceMeshUpdate();
        var textInfo = text.textInfo;
        for (int i = 0; i < textInfo.linkCount; i++)
        {
            var link = textInfo.linkInfo[i];
            if (link.GetLinkID() != LinkId)
                continue;

            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (int c = link.linkTextfirstCharacterIndex; c < link.linkTextfirstCharacterIndex + link.linkTextLength; c++)
            {
                var character = textInfo.characterInfo[c];
                if (!character.isVisible)
                    continue;

                min = Vector2.Min(min, character.bottomLeft);
                max = Vector2.Max(max, character.topRight);
            }
            if (min.x > max.x)
                break;

            target.anchoredPosition = (min + max) / 2f;
            target.sizeDelta = max - min;
            target.gameObject.SetActive(true);
            return;
        }
        target.gameObject.SetActive(false);
    }

    [UsedImplicitly]
    private void Awake()
    {
        text = GetComponent<TextMeshProUGUI>();

        // Text coordinates are relative to the text's pivot, so the target is anchored there.
        var targetObject = new GameObject("LinkHotspotTarget", typeof(RectTransform));
        target = (RectTransform)targetObject.transform;
        target.SetParent(transform, false);
        target.anchorMin = text.rectTransform.pivot;
        target.anchorMax = text.rectTransform.pivot;

        // Invisible, but still hit by the pointer.
        targetObject.AddComponent<Image>().color = Color.clear;
        targetObject.AddComponent<HoldDetector>().Held += () => Held?.Invoke();
    }

    [UsedImplicitly]
    private void OnEnable() => Refresh();

    [UsedImplicitly]
    private void OnRectTransformDimensionsChange() => Refresh();

    /// <summary>Reports a press held on the target for HoldSeconds; leaving it or letting go cancels.</summary>
    private class HoldDetector : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private float? heldSince;

        public event Action? Held;

        public void OnPointerDown(PointerEventData eventData) => heldSince = Time.unscaledTime;

        public void OnPointerUp(PointerEventData eventData) => heldSince = null;

        public void OnPointerExit(PointerEventData eventData) => heldSince = null;

        [UsedImplicitly]
        private void OnDisable() => heldSince = null;

        [UsedImplicitly]
        private void Update()
        {
            if (heldSince is not { } since || Time.unscaledTime - since < HoldSeconds)
                return;

            heldSince = null;
            Held?.Invoke();
        }
    }
}
