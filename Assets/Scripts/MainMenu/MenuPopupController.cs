using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.MainMenu
{
    public sealed class MenuPopupController : MonoBehaviour
    {
        private const string LanguageKey = "Language";
        private const float AnimationDuration = 0.2f;
        private static readonly Vector3 HiddenScale = Vector3.one * 0.9f;
        private static readonly Vector3 VisibleScale = Vector3.one;

        [SerializeField] private GameObject popupLayer;
        [SerializeField] private GameObject howToPlayPanel;
        [SerializeField] private GameObject languagePanel;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private MainMenuController mainMenuController;
        [SerializeField] private CanvasGroup howToPlayCanvasGroup;
        [SerializeField] private RectTransform howToPlayContentCard;
        [SerializeField] private Selectable[] mainMenuSelectables;

        private Coroutine animationRoutine;
        private bool howToPlayOpen;

        private void Awake()
        {
            PrepareHowToPlayPanel();
            SetMainMenuInteraction(true);
            CloseAllImmediate();
        }

        public void OpenHowToPlay()
        {
            if (howToPlayPanel == null)
            {
                return;
            }

            if (animationRoutine != null)
            {
                StopCoroutine(animationRoutine);
            }

            howToPlayOpen = true;
            SetMainMenuInteraction(false);
            SetPopupState(howToPlayPanel);
            PrepareHowToPlayPanel();
            howToPlayCanvasGroup.alpha = 0f;
            howToPlayCanvasGroup.blocksRaycasts = true;
            howToPlayCanvasGroup.interactable = true;

            if (howToPlayContentCard != null)
            {
                howToPlayContentCard.localScale = HiddenScale;
            }

            animationRoutine = StartCoroutine(AnimateHowToPlay(0f, 1f, HiddenScale, VisibleScale, false));
        }

        public void OpenLanguage()
        {
            if (animationRoutine != null)
            {
                StopCoroutine(animationRoutine);
                animationRoutine = null;
            }

            howToPlayOpen = false;
            SetMainMenuInteraction(false);
            SetPopupState(languagePanel);
        }

        public void CloseAll()
        {
            if (howToPlayOpen && howToPlayPanel != null && howToPlayPanel.activeSelf)
            {
                if (animationRoutine != null)
                {
                    StopCoroutine(animationRoutine);
                }

                PrepareHowToPlayPanel();
                animationRoutine = StartCoroutine(AnimateHowToPlay(howToPlayCanvasGroup.alpha, 0f, VisibleScale, HiddenScale, true));
                return;
            }

            CloseAllImmediate();
        }

        public void CloseAllImmediate()
        {
            howToPlayOpen = false;
            SetMainMenuInteraction(true);

            if (popupLayer != null)
            {
                popupLayer.SetActive(false);
            }

            if (howToPlayPanel != null)
            {
                howToPlayPanel.SetActive(false);
            }

            if (languagePanel != null)
            {
                languagePanel.SetActive(false);
            }

            if (howToPlayCanvasGroup != null)
            {
                howToPlayCanvasGroup.alpha = 0f;
                howToPlayCanvasGroup.blocksRaycasts = false;
                howToPlayCanvasGroup.interactable = false;
            }

            if (howToPlayContentCard != null)
            {
                howToPlayContentCard.localScale = HiddenScale;
            }
        }

        public void SelectEnglish()
        {
            SaveLanguage("English");
        }

        public void SelectAmharic()
        {
            SaveLanguage("Amharic");
        }

        private void SetPopupState(GameObject activePanel)
        {
            if (popupLayer != null)
            {
                popupLayer.SetActive(true);
            }

            if (howToPlayPanel != null)
            {
                howToPlayPanel.SetActive(activePanel == howToPlayPanel);
            }

            if (languagePanel != null)
            {
                languagePanel.SetActive(activePanel == languagePanel);
            }
        }

        private void PrepareHowToPlayPanel()
        {
            if (howToPlayPanel == null)
            {
                return;
            }

            if (howToPlayCanvasGroup == null)
            {
                howToPlayCanvasGroup = howToPlayPanel.GetComponent<CanvasGroup>();
            }

            if (howToPlayCanvasGroup == null)
            {
                howToPlayCanvasGroup = howToPlayPanel.AddComponent<CanvasGroup>();
            }

            if (howToPlayContentCard == null)
            {
                Transform card = howToPlayPanel.transform.Find("ContentCard");
                if (card != null)
                {
                    howToPlayContentCard = card.GetComponent<RectTransform>();
                }
            }
        }

        private System.Collections.IEnumerator AnimateHowToPlay(float fromAlpha, float toAlpha, Vector3 fromScale, Vector3 toScale, bool hideWhenDone)
        {
            float elapsed = 0f;

            while (elapsed < AnimationDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / AnimationDuration);
                float alphaT = 1f - Mathf.Pow(1f - t, 3f);
                float scaleT = hideWhenDone ? alphaT : EaseOutBack(t);

                if (howToPlayCanvasGroup != null)
                {
                    howToPlayCanvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, alphaT);
                }

                if (howToPlayContentCard != null)
                {
                    howToPlayContentCard.localScale = Vector3.Lerp(fromScale, toScale, scaleT);
                }

                yield return null;
            }

            if (howToPlayCanvasGroup != null)
            {
                howToPlayCanvasGroup.alpha = toAlpha;
                howToPlayCanvasGroup.blocksRaycasts = !hideWhenDone;
                howToPlayCanvasGroup.interactable = !hideWhenDone;
            }

            if (howToPlayContentCard != null)
            {
                howToPlayContentCard.localScale = toScale;
            }

            if (hideWhenDone)
            {
                CloseAllImmediate();
            }

            animationRoutine = null;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        private void SetMainMenuInteraction(bool enabled)
        {
            if (mainMenuSelectables == null)
            {
                return;
            }

            foreach (Selectable selectable in mainMenuSelectables)
            {
                if (selectable != null)
                {
                    selectable.interactable = enabled;
                }
            }
        }

        private void SaveLanguage(string language)
        {
            PlayerPrefs.SetString(LanguageKey, language);
            PlayerPrefs.Save();

            if (statusText != null)
            {
                statusText.text = language == "Amharic" ? "አማርኛ selected" : "English selected";
            }

            if (mainMenuController != null)
            {
                mainMenuController.RefreshLabels();
            }
        }
    }
}
