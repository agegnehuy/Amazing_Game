using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RoadSafetyLearningGame.Login
{
    [RequireComponent(typeof(TMP_InputField))]
    public sealed class TmpInputTypingBridge : MonoBehaviour, IPointerClickHandler, ISelectHandler, IDeselectHandler
    {
        private static readonly Color32 VisibleTextColor = new Color32(16, 20, 31, 255);

        private TMP_InputField inputField;
        private string lastSeenText = string.Empty;

        private void Awake()
        {
            inputField = GetComponent<TMP_InputField>();
            inputField.interactable = true;
            inputField.readOnly = false;
            ApplyVisibleTextColor();
            lastSeenText = inputField.text;
        }

        private void Update()
        {
            if (inputField == null || !inputField.interactable || inputField.readOnly)
            {
                return;
            }

            ApplyVisibleTextColor();
            lastSeenText = inputField.text;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Activate();
        }

        public void OnSelect(BaseEventData eventData)
        {
            Activate();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            if (inputField != null)
            {
                inputField.DeactivateInputField();
                lastSeenText = inputField.text;
            }
        }

        private void Activate()
        {
            if (inputField == null)
            {
                return;
            }

            EventSystem.current?.SetSelectedGameObject(gameObject);
            inputField.ActivateInputField();
            inputField.caretPosition = inputField.text.Length;
            inputField.stringPosition = inputField.text.Length;
            ApplyVisibleTextColor();
            lastSeenText = inputField.text;
        }

        private void ApplyVisibleTextColor()
        {
            if (inputField?.textComponent != null)
            {
                inputField.textComponent.color = VisibleTextColor;
                inputField.textComponent.alpha = 1f;
            }
        }
    }
}
