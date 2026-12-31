using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace RoadSafetyLearningGame.Login
{
    public sealed class LoginController : MonoBehaviour
    {
        private const string ChildNameKey = "ChildName";
        private const string LanguageKey = "Language";

        [Header("Scene Flow")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("Inputs")]
        [SerializeField] private TMP_InputField childNameInput;
        [SerializeField] private TMP_InputField ageInput;
        [SerializeField] private TMP_Text validationMessageText;

        [Header("Language")]
        [SerializeField] private Button englishButton;
        [SerializeField] private Button amharicButton;
        [SerializeField] private Image englishSelectedIndicator;
        [SerializeField] private Image amharicSelectedIndicator;

        [Header("Actions")]
        [SerializeField] private Button startGameButton;

        private string selectedLanguage = "English";

        private void Awake()
        {
            EnsureStandaloneInputModule();
            RepairInputField(childNameInput, TMP_InputField.ContentType.Standard);
            EnsureEthiopicFallbacks();

            if (childNameInput != null)
            {
                childNameInput.text = PlayerPrefs.GetString(ChildNameKey, string.Empty);
            }
            SetLanguage(PlayerPrefs.GetString(LanguageKey, "English"));
            SetValidationMessage("Enter your name to start.", false);
        }

        private static void EnsureStandaloneInputModule()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            }

            StandaloneInputModule oldInputModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (oldInputModule == null)
            {
                oldInputModule = eventSystem.gameObject.AddComponent<StandaloneInputModule>();
            }
            oldInputModule.enabled = true;
        }

        private static void RepairInputField(TMP_InputField inputField, TMP_InputField.ContentType contentType)
        {
            if (inputField == null)
            {
                return;
            }

            inputField.interactable = true;
            inputField.readOnly = false;
            inputField.contentType = contentType;
            inputField.shouldActivateOnSelect = true;
            inputField.selectionColor = new Color32(23, 116, 217, 90);
            if (inputField.GetComponent<TmpInputTypingBridge>() == null)
            {
                inputField.gameObject.AddComponent<TmpInputTypingBridge>();
            }

            Graphic targetGraphic = inputField.targetGraphic;
            if (targetGraphic != null)
            {
                targetGraphic.raycastTarget = true;
            }

            Image clickArea = inputField.GetComponent<Image>();
            if (clickArea == null)
            {
                clickArea = inputField.gameObject.AddComponent<Image>();
                clickArea.color = new Color(1f, 1f, 1f, 0.001f);
            }

            clickArea.raycastTarget = true;

            if (inputField.textComponent != null)
            {
                inputField.textComponent.raycastTarget = false;
                inputField.textComponent.color = new Color32(8, 30, 70, 255);
            }

            if (inputField.placeholder is Graphic placeholderGraphic)
            {
                placeholderGraphic.raycastTarget = false;
            }
        }

        private static void EnsureEthiopicFallbacks()
        {
            TMP_FontAsset ethiopicFont = Resources.Load<TMP_FontAsset>("NotoSansEthiopic-Regular SDF");
            if (ethiopicFont == null)
            {
                Font sourceFont = Resources.Load<Font>("NotoSansEthiopic-Regular");
                if (sourceFont != null)
                {
                    ethiopicFont = TMP_FontAsset.CreateFontAsset(sourceFont);
                    ethiopicFont.name = "NotoSansEthiopic-Regular Runtime SDF";
                }
            }

            if (ethiopicFont == null)
            {
                return;
            }

            foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                TMP_FontAsset font = text.font;
                if (font != null && !font.fallbackFontAssetTable.Contains(ethiopicFont))
                {
                    font.fallbackFontAssetTable.Add(ethiopicFont);
                }

                if (text.text.Contains("አ"))
                {
                    text.font = ethiopicFont;
                }
            }
        }

        private void OnEnable()
        {
            if (childNameInput != null)
            {
                childNameInput.onValueChanged.AddListener(_ => RefreshFormState());
            }

            if (ageInput != null)
            {
                ageInput.onValueChanged.AddListener(_ => RefreshFormState());
            }

            if (englishButton != null)
            {
                englishButton.onClick.AddListener(() => SetLanguage("English"));
            }

            if (amharicButton != null)
            {
                amharicButton.onClick.AddListener(() => SetLanguage("Amharic"));
            }

            if (startGameButton != null)
            {
                startGameButton.onClick.AddListener(StartGame);
            }

            RefreshFormState();
        }

        private void OnDisable()
        {
            if (childNameInput != null)
            {
                childNameInput.onValueChanged.RemoveAllListeners();
            }

            if (ageInput != null)
            {
                ageInput.onValueChanged.RemoveAllListeners();
            }

            if (englishButton != null)
            {
                englishButton.onClick.RemoveAllListeners();
            }

            if (amharicButton != null)
            {
                amharicButton.onClick.RemoveAllListeners();
            }

            if (startGameButton != null)
            {
                startGameButton.onClick.RemoveAllListeners();
            }
        }

        private void StartGame()
        {
            if (!TryValidate(out string childName, out string message))
            {
                SetValidationMessage(message, true);
                return;
            }

            PlayerPrefs.SetString(ChildNameKey, childName);
            PlayerPrefs.SetString(LanguageKey, selectedLanguage);
            PlayerPrefs.Save();

            if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
#if UNITY_EDITOR
                EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
                SetValidationMessage("Profile saved. Main Menu is coming next.", false);
#endif
                return;
            }

            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void ValidateSilently()
        {
            if (TryValidate(out _, out _))
            {
                SetValidationMessage("Looks good. Ready to start!", false);
            }
        }

        private void RefreshFormState()
        {
            bool isValid = TryValidate(out _, out _);
            if (startGameButton != null)
            {
                startGameButton.interactable = isValid;
                if (startGameButton.targetGraphic != null)
                {
                    startGameButton.targetGraphic.color = isValid ? new Color32(46, 160, 40, 255) : new Color32(150, 160, 172, 255);
                }
            }

            if (isValid)
            {
                SetValidationMessage("Looks good. Ready to start!", false);
            }
            else
            {
                SetValidationMessage("Please enter your name first.", false);
            }
        }

        private bool TryValidate(out string childName, out string message)
        {
            childName = childNameInput != null ? childNameInput.text.Trim() : string.Empty;

            if (string.IsNullOrWhiteSpace(childName))
            {
                message = "Please enter your name first.";
                return false;
            }

            message = string.Empty;
            return true;
        }

        private void SetLanguage(string language)
        {
            selectedLanguage = language;

            bool englishSelected = selectedLanguage == "English";
            if (englishSelectedIndicator != null)
            {
                englishSelectedIndicator.enabled = englishSelected;
            }

            if (amharicSelectedIndicator != null)
            {
                amharicSelectedIndicator.enabled = !englishSelected;
            }

            Color selectedColor = new Color32(23, 116, 217, 255);
            Color idleColor = new Color32(222, 233, 246, 255);
            Color idleText = new Color32(9, 45, 94, 255);
            SetButtonVisual(englishButton, englishSelected ? selectedColor : idleColor, englishSelected ? Color.white : idleText);
            SetButtonVisual(amharicButton, englishSelected ? idleColor : selectedColor, englishSelected ? idleText : Color.white);
            SetValidationMessage(englishSelected ? "English selected." : "አማርኛ selected.", false);
            RefreshFormState();
        }

        private static void SetButtonVisual(Button button, Color backgroundColor, Color textColor)
        {
            if (button != null && button.targetGraphic != null)
            {
                button.targetGraphic.color = backgroundColor;
            }

            if (button != null)
            {
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.color = textColor;
                }
            }
        }

        private void SetValidationMessage(string message, bool isError)
        {
            if (validationMessageText == null)
            {
                return;
            }

            validationMessageText.text = message;
            validationMessageText.color = isError
                ? new Color32(218, 35, 35, 255)
                : new Color32(9, 45, 94, 255);
        }
    }
}
