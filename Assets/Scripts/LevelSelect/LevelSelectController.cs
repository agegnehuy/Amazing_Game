using System.Collections.Generic;
using RoadSafetyLearningGame.Stages;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.LevelSelect
{
    public sealed class LevelSelectController : MonoBehaviour
    {
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private Button backButton;
        [Tooltip("The first stage on the map. The other stages are copies of it.")]
        [SerializeField] private LevelCardUI firstCard;
        [SerializeField] private StageMap map;
        [SerializeField] private Sprite panelSprite;

        private readonly List<LevelCardUI> cards = new List<LevelCardUI>();
        private GameObject lastFocus;

        private void Awake()
        {
            backButton.onClick.AddListener(BackToMainMenu);
        }

        private void Start()
        {
            int current = CurrentStage();
            cards.Add(firstCard);
            for (int stage = 2; stage <= StageList.Count; stage++)
            {
                LevelCardUI card = Instantiate(firstCard, firstCard.transform.parent);
                UI.GameAudio.AddTap(card.ActionButton);
                cards.Add(card);
            }
            for (int stage = 1; stage <= StageList.Count; stage++)
            {
                LevelCardUI card = cards[stage - 1];
                card.Setup(stage, stage == current);
                ((RectTransform)card.transform).anchoredPosition = StageMap.StagePoint(stage);
            }

            map.Open(current);
            EventSystem.current.firstSelectedGameObject = cards[current - 1].ActionButton.gameObject;
            var font = backButton.GetComponentInChildren<TMPro.TMP_Text>().font;
            ScoreBadge.Create(backButton.transform.parent, new StageKit(font, panelSprite, panelSprite), StageList.TotalPoints);
        }

        private void Update()
        {
            // Bring the stage chosen with a controller or the keyboard to the middle.
            GameObject focus = EventSystem.current.currentSelectedGameObject;
            if (focus == lastFocus)
            {
                return;
            }

            lastFocus = focus;
            int index = cards.FindIndex(card => card.ActionButton.gameObject == focus);
            if (index >= 0)
            {
                map.ScrollTo(index + 1);
            }
        }

        // The first open stage that is not finished, or the last one when all are done.
        private static int CurrentStage()
        {
            int stage = 1;
            while (stage < StageList.Count && StageList.IsUnlocked(stage + 1))
            {
                stage++;
            }
            return stage;
        }

        public void PlayLevel(int stage)
        {
            if (StageList.IsUnlocked(stage))
            {
                map.WalkTo(stage, () => StageList.Open(stage));
            }
        }

        public void BackToMainMenu()
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
