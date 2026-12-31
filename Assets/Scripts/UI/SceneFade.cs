using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.UI
{
    /// <summary>Every screen appears softly out of dark blue instead of popping in.</summary>
    public sealed class SceneFade : MonoBehaviour
    {
        private const float Duration = 0.35f;
        private Image cover;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            GameObject host = new GameObject(nameof(SceneFade), typeof(Canvas), typeof(SceneFade));
            DontDestroyOnLoad(host);
        }

        private void Awake()
        {
            Canvas canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            cover = Stages.StageKit.NewImage(transform, "Cover", null, new Color(0.035f, 0.14f, 0.32f), Vector2.zero, Vector2.zero);
            cover.rectTransform.anchorMin = Vector2.zero;
            cover.rectTransform.anchorMax = Vector2.one;
            SceneManager.sceneLoaded += Cover;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= Cover;
        }

        private void Cover(Scene scene, LoadSceneMode mode)
        {
            cover.enabled = true;
            SetAlpha(1f);
        }

        private void Update()
        {
            if (cover.enabled)
            {
                // A long loading frame must not skip the fade.
                SetAlpha(cover.color.a - Mathf.Min(Time.unscaledDeltaTime, 0.05f) / Duration);
                cover.enabled = cover.color.a > 0f;
            }
        }

        private void SetAlpha(float alpha)
        {
            Color color = cover.color;
            color.a = alpha;
            cover.color = color;
        }
    }
}
