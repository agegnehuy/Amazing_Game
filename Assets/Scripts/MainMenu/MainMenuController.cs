using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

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
        }

        public void Play()
        {
            if (!Application.CanStreamedLevelBeLoaded(levelSelectSceneName))
            {
                if (footerText != null)
                {
                    footerText.text = "Level select is coming soon. <color=#FFD51E>Practice safety now.</color>";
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
                welcomeText.text = string.IsNullOrEmpty(childName) ? "Welcome!" : $"Welcome, {childName}!";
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
