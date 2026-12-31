using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.MainMenu
{
    public sealed class AudioToggleController : MonoBehaviour
    {
        private const string SoundEnabledKey = "SoundEnabled";

        [SerializeField] private Button soundButton;
        [SerializeField] private Image icon;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;

        private bool soundEnabled = true;

        private void Awake()
        {
            soundEnabled = PlayerPrefs.GetInt(SoundEnabledKey, 1) == 1;
            ApplyState();

            if (soundButton != null)
            {
                soundButton.onClick.AddListener(ToggleSound);
            }
        }

        private void OnDestroy()
        {
            if (soundButton != null)
            {
                soundButton.onClick.RemoveListener(ToggleSound);
            }
        }

        public void ToggleSound()
        {
            soundEnabled = !soundEnabled;
            PlayerPrefs.SetInt(SoundEnabledKey, soundEnabled ? 1 : 0);
            PlayerPrefs.Save();
            ApplyState();
        }

        private void ApplyState()
        {
            AudioListener.volume = soundEnabled ? 1f : 0f;

            if (icon != null)
            {
                icon.sprite = soundEnabled ? soundOnSprite : soundOffSprite;
            }
        }
    }
}
