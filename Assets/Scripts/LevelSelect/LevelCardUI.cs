using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.LevelSelect
{
    /// <summary>One stage on the town map: a round picture button with a name sign below the road.</summary>
    public sealed class LevelCardUI : MonoBehaviour
    {
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private LevelSelectController controller;
        [SerializeField] private Button actionButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text buttonLabelText;
        [SerializeField] private Image picture;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject playTag;
        [SerializeField] private GameObject star;
        [SerializeField] private RectTransform[] clouds;

        private bool isCurrent;

        public GameObject FocusTarget => actionButton.gameObject;

        private void Awake()
        {
            if (actionButton != null)
            {
                actionButton.onClick.AddListener(HandlePlayPressed);
            }
        }

        private void OnDestroy()
        {
            if (actionButton != null)
            {
                actionButton.onClick.RemoveListener(HandlePlayPressed);
            }
        }

        /// <param name="current">The stage the child should play next; it gently grows and shrinks.</param>
        public void SetState(bool playable, bool completed, bool current)
        {
            isCurrent = current;
            picture.color = playable ? Color.white : new Color(0.5f, 0.55f, 0.65f);
            lockIcon.SetActive(!playable);
            playTag.SetActive(playable);
            star.SetActive(completed);
            foreach (RectTransform cloud in clouds)
            {
                cloud.gameObject.SetActive(!playable);
            }

            statusText.text = completed ? "Completed!" : playable ? "Ready to play" : $"Finish Stage {levelNumber - 1} first";
            buttonLabelText.gameObject.SetActive(playable);
            actionButton.interactable = playable;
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

        private void HandlePlayPressed()
        {
            if (controller != null)
            {
                controller.PlayLevel(levelNumber);
            }
        }
    }
}
