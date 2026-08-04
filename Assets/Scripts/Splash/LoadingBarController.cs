using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Splash
{
    public sealed class LoadingBarController : MonoBehaviour
    {
        [SerializeField] private Image fillImage;

        public float Progress => fillImage != null ? fillImage.fillAmount : 0f;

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

            fillImage.fillAmount = Mathf.Clamp01(progress);
        }
    }
}
