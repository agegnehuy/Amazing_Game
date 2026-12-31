using UnityEngine;

namespace RoadSafetyLearningGame.UI
{
    /// <summary>Moves a corner-anchored element inward so a notch or rounded corner cannot cover it.</summary>
    public sealed class SafeAreaOffset : MonoBehaviour
    {
        private RectTransform rect;
        private Canvas canvas;
        private Vector2 basePosition;
        private Rect appliedArea;

        private void Awake()
        {
            rect = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
            basePosition = rect.anchoredPosition;
        }

        private void Update()
        {
            Rect area = Screen.safeArea;
            if (area == appliedArea)
            {
                return;
            }

            appliedArea = area;
            float x = rect.anchorMin.x < 0.5f ? area.xMin : area.xMax - Screen.width;
            float y = rect.anchorMin.y < 0.5f ? area.yMin : area.yMax - Screen.height;
            rect.anchoredPosition = basePosition + new Vector2(x, y) / canvas.scaleFactor;
        }
    }
}
