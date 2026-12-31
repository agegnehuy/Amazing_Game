using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.MainMenu
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string ChildNameKey = "ChildName";
        private const string LanguageKey = "Language";

        [FormerlySerializedAs("storySceneName")]
        [SerializeField] private string levelSelectSceneName = "LevelSelect";
        [SerializeField] private TMP_Text welcomeText;
        [SerializeField] private TMP_Text footerText;

        private void Start()
        {
            RefreshLabels();
            if (welcomeText == null)
            {
                return;
            }

            // The welcome line is also the way to change the name, with room around it for a finger.
            welcomeText.raycastTarget = true;
            welcomeText.raycastPadding = new Vector4(0f, -20f, 0f, -20f);
            Button changeName = welcomeText.gameObject.AddComponent<Button>();
            changeName.onClick.AddListener(() => SceneManager.LoadScene("LoginScene"));

            Transform menuPanel = transform.Find("MenuPanel");
            if (menuPanel != null)
            {
                var kit = new Stages.StageKit(welcomeText.font, menuPanel.Find("Card").GetComponent<Image>().sprite, menuPanel.Find("PlayButton").GetComponent<Image>().sprite);
                Stages.ScoreBadge.Create(transform, kit, Stages.StageList.TotalPoints).transform.SetSiblingIndex(1);
                if (Stages.Certificate.Earned)
                {
                    RectTransform certificate = (RectTransform)kit.NewButton(transform, "CertificateButton", "MY CERTIFICATE", Stages.StageKit.Green, Vector2.zero, new Vector2(310f, 84f), () => Stages.Certificate.Show(this, transform, kit)).transform;
                    certificate.anchorMin = certificate.anchorMax = certificate.pivot = Vector2.one;
                    certificate.anchoredPosition = new Vector2(-28f, -128f);
                    certificate.gameObject.AddComponent<UI.SafeAreaOffset>();
                    certificate.SetSiblingIndex(1);
                    certificate.GetComponentInChildren<TMP_Text>().fontSize = 28f;
                }
            }
        }

        public void Play()
        {
            if (!Application.CanStreamedLevelBeLoaded(levelSelectSceneName))
            {
                if (footerText != null)
                {
                    footerText.text = "The stage map could not be opened.";
                }

                return;
            }

            SceneManager.LoadScene(levelSelectSceneName);
        }

        public void Exit()
        {
#if UNITY_EDITOR
            Debug.Log("Exit requested.");
#else
            Application.Quit();
#endif
        }

        public void RefreshLabels()
        {
            string childName = PlayerPrefs.GetString(ChildNameKey, string.Empty).Trim();
            string language = PlayerPrefs.GetString(LanguageKey, "English");

            if (welcomeText != null)
            {
                welcomeText.text = string.IsNullOrEmpty(childName) ? "Welcome!" : $"Welcome, <noparse>{childName}</noparse>!  <size=80%><color=#0B4FB3><u>Change name</u></color></size>";
            }

            if (footerText != null)
            {
                footerText.text = language == "Amharic"
                    ? "Learn the rules. Play the game. <color=#FFD51E>Be smart.</color> <color=#33E65C>Stay safe!</color>"
                    : "Learn the rules. Play the game. <color=#FFD51E>Be smart.</color> <color=#33E65C>Stay safe!</color>";
            }
        }
    }
}
