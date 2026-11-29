using UnityEngine;

namespace IntendedExperience.UI;

/// <summary>Keeps an element beside another's right edge, vertically centred on it.</summary>
internal class PinRightOf : MonoBehaviour
{
    public RectTransform Target = null!;
    public float Spacing;

    private void LateUpdate()
    {
        var self = (RectTransform)transform;
        var targetRect = Target.rect;
        var targetRightCentre = Target.TransformPoint(new Vector3(targetRect.xMax, targetRect.center.y));
        var anchor = self.parent.InverseTransformPoint(targetRightCentre);
        var rect = self.rect;
        self.localPosition = new Vector3(anchor.x + Spacing - rect.xMin, anchor.y - rect.center.y, anchor.z);
    }
}
