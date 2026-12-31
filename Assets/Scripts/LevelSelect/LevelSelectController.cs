using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.LevelSelect
{
    public sealed class LevelSelectController : MonoBehaviour
    {
        private const string Level1CompleteKey = "RoadSafety_Level1Complete";
        private const string Level2CompleteKey = "RoadSafety_Level2Complete";

        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private Button backButton;
        [SerializeField] private LevelCardUI[] levelCards;
        [SerializeField] private StageMap map;

        private readonly string[] levelSceneNames =
        {
            "Level1_TrafficLight",
            "Level2_TrafficSigns",
            "Level3_SafeRoadChallenge"
        };

        private void Awake()
        {
            if (backButton == null)
            {
                GameObject backButtonObject = GameObject.Find("BackButton");
                if (backButtonObject != null)
                {
                    backButton = backButtonObject.GetComponent<Button>();
                }
            }

            if (backButton != null)
            {
                backButton.onClick.RemoveListener(BackToMainMenu);
                backButton.onClick.AddListener(BackToMainMenu);
            }
        }

        private void OnDestroy()
        {
            if (backButton != null)
            {
                backButton.onClick.RemoveListener(BackToMainMenu);
            }
        }

        private void Start()
        {
            RefreshCards();
            int current = CurrentStage();
            map.Open(current);
            EventSystem.current.firstSelectedGameObject = levelCards[current - 1].FocusTarget;
        }

        // The first open stage that is not finished, or the last one when all are done.
        private int CurrentStage()
        {
            int stage = 1;
            while (stage < levelCards.Length && IsLevelUnlocked(stage + 1))
            {
                stage++;
            }
            return stage;
        }

        public void RefreshCards()
        {
            if (levelCards == null)
            {
                return;
            }

            bool level1Complete = PlayerPrefs.GetInt(Level1CompleteKey, 0) == 1;
            bool level2Complete = PlayerPrefs.GetInt(Level2CompleteKey, 0) == 1;

            ConfigureCard(0, true);
            ConfigureCard(1, level1Complete);
            ConfigureCard(2, level2Complete);
        }

        public void PlayLevel(int levelNumber)
        {
            int index = levelNumber - 1;
            if (index < 0 || index >= levelSceneNames.Length || !IsLevelUnlocked(levelNumber))
            {
                return;
            }

            string sceneName = levelSceneNames[index];
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.Log($"{sceneName} is not created yet.");
                return;
            }

            map.WalkTo(levelNumber, () => SceneManager.LoadScene(sceneName));
        }

        public void BackToMainMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                Debug.LogWarning($"{mainMenuSceneName} is not in build settings.");
                return;
            }

            SceneManager.LoadScene(mainMenuSceneName);
        }

        private bool IsLevelUnlocked(int levelNumber)
        {
            return levelNumber switch
            {
                1 => true,
                2 => PlayerPrefs.GetInt(Level1CompleteKey, 0) == 1,
                3 => PlayerPrefs.GetInt(Level2CompleteKey, 0) == 1,
                _ => false
            };
        }

        private void ConfigureCard(int index, bool unlocked)
        {
            if (index >= levelCards.Length || levelCards[index] == null)
            {
                return;
            }

            levelCards[index].SetState(unlocked, PlayerPrefs.GetInt($"RoadSafety_Level{index + 1}Complete", 0) == 1, index + 1 == CurrentStage());
        }
    }
}
