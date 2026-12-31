using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.LevelSelect
{
    public sealed class LevelCardUI : MonoBehaviour
    {
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private LevelSelectController controller;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image accentImage;
        [SerializeField] private Button actionButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text buttonLabelText;
        [SerializeField] private Color unlockedAccent = Color.green;
        [SerializeField] private Color lockedAccent = new Color(0.55f, 0.58f, 0.65f);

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

        public void SetState(bool unlocked, bool built)
        {
            bool playable = unlocked && built;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = playable ? 1f : 0.88f;
            }

            if (accentImage != null)
            {
                accentImage.color = playable ? unlockedAccent : lockedAccent;
            }

            if (statusText != null)
            {
                statusText.text = !built ? "Coming soon" : unlocked ? "Ready to play" : $"Finish Level {levelNumber - 1} first";
            }

            if (buttonLabelText != null)
            {
                buttonLabelText.text = !built ? "SOON" : unlocked ? "PLAY" : "LOCKED";
            }

            if (actionButton != null)
            {
                actionButton.interactable = playable;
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
