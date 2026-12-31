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

            // A picture of the level replaces the text placeholder.
            Transform placeholder = transform.Find("Icon");
            Sprite picture = Resources.Load<Sprite>("LevelPictures/Level" + levelNumber);
            if (placeholder != null && picture != null)
            {
                placeholder.gameObject.SetActive(false);
                Image image = new GameObject("Picture", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(transform, false);
                image.sprite = picture;
                image.raycastTarget = false;
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = new Vector2(0.5f, 1f);
                image.rectTransform.anchoredPosition = new Vector2(0f, -76f);
                image.rectTransform.sizeDelta = new Vector2(440f, 176f);
            }
        }

        private void OnDestroy()
        {
            if (actionButton != null)
            {
                actionButton.onClick.RemoveListener(HandlePlayPressed);
            }
        }

        public void SetState(bool playable, bool completed)
        {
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
                statusText.text = completed ? "Completed!" : playable ? "Ready to play" : $"Finish Level {levelNumber - 1} first";
            }

            if (buttonLabelText != null)
            {
                buttonLabelText.text = playable ? "PLAY" : "LOCKED";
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
