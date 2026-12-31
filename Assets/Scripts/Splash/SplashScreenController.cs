using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoadSafetyLearningGame.Splash
{
    public sealed class SplashScreenController : MonoBehaviour
    {
        [Header("Scene Flow")]
        [SerializeField] private string nextSceneName = "LoginScene";
        [Tooltip("Opened instead when the child already gave a name.")]
        [SerializeField] private string knownChildSceneName = "MainMenu";
        [SerializeField, Min(0.1f)] private float loadingDuration = 3f;

        [Header("Animated Elements")]
        [SerializeField] private CanvasGroup logoGroup;
        [SerializeField] private CanvasGroup titleGroup;
        [SerializeField] private LoadingBarController loadingBar;
        [SerializeField] private TMP_Text loadingText;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float logoFadeDuration = 0.65f;
        [SerializeField, Min(0f)] private float titleFadeDuration = 0.65f;
        [SerializeField, Min(0.05f)] private float loadingTextStepDuration = 0.35f;

        private Coroutine loadingTextRoutine;

        private void Awake()
        {
            // Phones default to 30 frames per second, which makes the traffic look jerky.
            Application.targetFrameRate = 60;
            SetCanvasGroupAlpha(logoGroup, 0f);
            SetCanvasGroupAlpha(titleGroup, 0f);
            loadingBar?.SetProgress(0f);

            if (loadingText != null)
            {
                loadingText.text = "LOADING.";
            }
        }

        private void Start()
        {
            StartCoroutine(PlaySplashSequence());
        }

        private IEnumerator PlaySplashSequence()
        {
            loadingTextRoutine = StartCoroutine(AnimateLoadingText());

            yield return FadeCanvasGroup(logoGroup, 0f, 1f, logoFadeDuration);
            yield return FadeCanvasGroup(titleGroup, 0f, 1f, titleFadeDuration);
            yield return FillLoadingBar();

            if (loadingTextRoutine != null)
            {
                StopCoroutine(loadingTextRoutine);
            }

            if (loadingText != null)
            {
                loadingText.text = "LOADING...";
            }

            bool knownChild = PlayerPrefs.GetString("ChildName", string.Empty).Trim().Length > 0;
            SceneManager.LoadScene(knownChild ? knownChildSceneName : nextSceneName);
        }

        private IEnumerator FillLoadingBar()
        {
            var elapsed = 0f;

            while (elapsed < loadingDuration)
            {
                elapsed += Time.deltaTime;
                loadingBar?.SetProgress(elapsed / loadingDuration);
                yield return null;
            }

            loadingBar?.SetProgress(1f);
        }

        private IEnumerator AnimateLoadingText()
        {
            var dotCount = 1;

            while (true)
            {
                if (loadingText != null)
                {
                    loadingText.text = $"LOADING{new string('.', dotCount)}";
                }

                dotCount = dotCount % 3 + 1;
                yield return new WaitForSeconds(loadingTextStepDuration);
            }
        }

        private static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null)
            {
                yield break;
            }

            if (duration <= 0f)
            {
                group.alpha = to;
                yield break;
            }

            var elapsed = 0f;
            group.alpha = from;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }

            group.alpha = to;
        }

        private static void SetCanvasGroupAlpha(CanvasGroup group, float alpha)
        {
            if (group != null)
            {
                group.alpha = alpha;
            }
        }
    }
}
