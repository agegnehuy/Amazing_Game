using RoadSafetyLearningGame.Stages;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.LevelSelect
{
    /// <summary>One stage on the town map: a round picture button with a name sign below the road.</summary>
    public sealed class LevelCardUI : MonoBehaviour
    {
        [SerializeField] private LevelSelectController controller;
        [SerializeField] private Button actionButton;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text buttonLabelText;
        [SerializeField] private Image picture;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject playTag;
        [SerializeField] private GameObject star;
        [SerializeField] private RectTransform[] clouds;

        private int stage;
        private bool isCurrent;

        public Button ActionButton => actionButton;

        private void Awake()
        {
            actionButton.onClick.AddListener(() => controller.PlayLevel(stage));
        }

        /// <param name="current">The stage the child should play next; it gently grows and shrinks.</param>
        public void Setup(int stageNumber, bool current)
        {
            stage = stageNumber;
            isCurrent = current;
            bool playable = StageList.IsUnlocked(stage);
            bool completed = StageList.IsComplete(stage);
            int points = StageList.BestPoints(stage);

            name = $"Level{stage}Card";
            numberText.text = $"STAGE {stage}";
            titleText.text = StageList.All[stage - 1].title;
            picture.sprite = Resources.Load<Sprite>($"LevelPictures/Stage{stage}");
            picture.color = playable ? Color.white : new Color(0.5f, 0.55f, 0.65f);
            lockIcon.SetActive(!playable);
            playTag.SetActive(playable);
            foreach (RectTransform cloud in clouds)
            {
                cloud.gameObject.SetActive(!playable);
            }

            // Stages finished before there were points say so and invite another try.
            statusText.text = !playable ? $"Finish Stage {stage - 1} first" : !completed ? "Ready to play" : points == 0 ? "Play again for points!" : $"{points} points";
            buttonLabelText.gameObject.SetActive(playable);
            actionButton.interactable = playable;

            star.SetActive(false);
            for (int i = 0; completed && i < 3; i++)
            {
                GameObject shown = Instantiate(star, star.transform.parent);
                RectTransform rect = (RectTransform)shown.transform;
                rect.anchoredPosition = new Vector2((i - 1) * 78f, i == 1 ? 332f : 306f);
                rect.localScale = Vector3.one * 0.85f;
                shown.GetComponent<Image>().color = i < StageList.StarsFor(points) ? StageKit.Gold : new Color(1f, 1f, 1f, 0.55f);
                shown.SetActive(true);
            }
        }

        private void Update()
        {
            if (isCurrent)
            {
                actionButton.transform.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(Time.time * 3f));
            }

            for (int i = 0; i < clouds.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                clouds[i].anchoredPosition = new Vector2(side * 88f + 14f * Mathf.Sin(Time.time * 0.7f + i * 2f), 150f + i * 70f);
            }
        }
    }
}
