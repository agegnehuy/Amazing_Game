using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace RoadSafetyLearningGame.Login
{
    [RequireComponent(typeof(TMP_InputField))]
    public sealed class TmpInputTypingBridge : MonoBehaviour, IPointerClickHandler, ISelectHandler, IDeselectHandler
    {
        private TMP_InputField inputField;
        private bool isSelected;
        private string lastSeenText = string.Empty;
        private Event cachedGuiEvent;

        private void Awake()
        {
            inputField = GetComponent<TMP_InputField>();
            inputField.interactable = true;
            inputField.readOnly = false;
            lastSeenText = inputField.text;
        }

        private void OnGUI()
        {
            if (!isSelected || Event.current == null || Event.current.type != EventType.KeyDown)
            {
                return;
            }

            cachedGuiEvent = new Event(Event.current);
        }

        private void Update()
        {
            if (!isSelected || inputField == null || !inputField.interactable || inputField.readOnly)
            {
                return;
            }

            string typed = Input.inputString;
            if (string.IsNullOrEmpty(typed))
            {
                typed = ReadInputSystemKeyboard();
            }

            if (string.IsNullOrEmpty(typed) && cachedGuiEvent != null)
            {
                typed = ReadGuiEvent(cachedGuiEvent);
                cachedGuiEvent = null;
            }

            if (string.IsNullOrEmpty(typed))
            {
                lastSeenText = inputField.text;
                return;
            }

            // If TMP already handled the keyboard input this frame, do nothing.
            if (inputField.text != lastSeenText)
            {
                lastSeenText = inputField.text;
                return;
            }

            foreach (char character in typed)
            {
                if (character == '\b')
                {
                    if (inputField.text.Length > 0)
                    {
                        inputField.text = inputField.text[..^1];
                    }
                }
                else if (character == '\n' || character == '\r')
                {
                    inputField.DeactivateInputField();
                    isSelected = false;
                }
                else if (!char.IsControl(character))
                {
                    inputField.text += character;
                }
            }

            inputField.caretPosition = inputField.text.Length;
            inputField.stringPosition = inputField.text.Length;
            lastSeenText = inputField.text;
        }

        private static string ReadGuiEvent(Event keyEvent)
        {
            if (keyEvent.keyCode == KeyCode.Backspace)
            {
                return "\b";
            }

            if (keyEvent.keyCode == KeyCode.Return || keyEvent.keyCode == KeyCode.KeypadEnter)
            {
                return "\n";
            }

            return keyEvent.character == '\0' ? string.Empty : keyEvent.character.ToString();
        }

        private static string ReadInputSystemKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return string.Empty;
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                return "\b";
            }

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                return "\n";
            }

            bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;

            for (int index = 0; index <= 9; index++)
            {
                KeyControl key = keyboard[(Key)((int)Key.Digit0 + index)];
                if (key != null && key.wasPressedThisFrame)
                {
                    return GetDigitCharacter(index, shift).ToString();
                }
            }

            for (int index = 0; index <= 9; index++)
            {
                KeyControl key = keyboard[(Key)((int)Key.Numpad0 + index)];
                if (key != null && key.wasPressedThisFrame)
                {
                    return index.ToString();
                }
            }

            for (Key keyCode = Key.A; keyCode <= Key.Z; keyCode++)
            {
                KeyControl key = keyboard[keyCode];
                if (key == null || !key.wasPressedThisFrame)
                {
                    continue;
                }

                char letter = (char)('a' + (keyCode - Key.A));
                return shift ? char.ToUpperInvariant(letter).ToString() : letter.ToString();
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                return " ";
            }

            return string.Empty;
        }

        private static char GetDigitCharacter(int digit, bool shift)
        {
            if (!shift)
            {
                return (char)('0' + digit);
            }

            return digit switch
            {
                0 => ')',
                1 => '!',
                2 => '@',
                3 => '#',
                4 => '$',
                5 => '%',
                6 => '^',
                7 => '&',
                8 => '*',
                9 => '(',
                _ => ' '
            };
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
            isSelected = false;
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

            isSelected = true;
            EventSystem.current?.SetSelectedGameObject(gameObject);
            inputField.ActivateInputField();
            inputField.caretPosition = inputField.text.Length;
            inputField.stringPosition = inputField.text.Length;
            lastSeenText = inputField.text;
        }
    }
}
