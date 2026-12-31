using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.MainMenu
{
    public sealed class AudioToggleController : MonoBehaviour
    {
        [SerializeField] private Button soundButton;
        [SerializeField] private Image icon;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;

        private bool soundEnabled = true;

        private void Awake()
        {
            soundEnabled = PlayerPrefs.GetInt(UI.GameAudio.SoundEnabledKey, 1) == 1;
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
            PlayerPrefs.SetInt(UI.GameAudio.SoundEnabledKey, soundEnabled ? 1 : 0);
            PlayerPrefs.Save();
            ApplyState();
        }

        private void ApplyState()
        {
            UI.GameAudio.ApplySetting();

            if (icon != null)
            {
                icon.sprite = soundEnabled ? soundOnSprite : soundOffSprite;
            }
        }
    }
}
