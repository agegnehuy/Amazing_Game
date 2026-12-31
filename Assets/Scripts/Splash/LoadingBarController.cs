using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Splash
{
    public sealed class LoadingBarController : MonoBehaviour
    {
        [SerializeField] private Image fillImage;

        public float Progress { get; private set; }

        private void Reset()
        {
            fillImage = transform.Find("Fill")?.GetComponent<Image>();
        }

        private void Awake()
        {
            SetProgress(0f);
        }

        public void SetProgress(float progress)
        {
            if (fillImage == null)
            {
                Debug.LogWarning($"{nameof(LoadingBarController)} on {name} needs a Fill Image reference.", this);
                return;
            }

            Progress = Mathf.Clamp01(progress);
            // Growing the shape keeps its round ends; it never gets shorter than one full circle.
            RectTransform fill = fillImage.rectTransform;
            RectTransform bar = (RectTransform)fill.parent;
            fill.anchorMax = new Vector2(Mathf.Lerp(bar.rect.height / bar.rect.width, 1f, Progress), 1f);
        }
    }
}
