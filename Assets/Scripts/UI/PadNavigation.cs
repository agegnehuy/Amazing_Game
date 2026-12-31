using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.UI
{
    /// <summary>
    /// Game controller and keyboard control for every screen. Arrows, D-pad or stick move a yellow frame between
    /// buttons, A or Enter presses, and B or Escape goes back. Buttons hidden behind a popup are never chosen.
    /// </summary>
    public sealed class PadNavigation : MonoBehaviour
    {
        /// <summary>True while a child is crossing the road: A, Space and Enter then mean "cross".</summary>
        public static bool GameplayActive;

        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        private Selectable selected;
        private Image frame;
        private bool stickCentered = true;

        /// <summary>The "cross the road" button on a controller or keyboard.</summary>
        public static bool CrossPressed => ConfirmPressed || (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame);

        /// <summary>The direction held on the arrows, D-pad or stick right now, for stages where the child walks.</summary>
        public static Vector2 HeldDirection
        {
            get
            {
                Vector2 held = Vector2.zero;
                if (Gamepad.current != null)
                {
                    held = Gamepad.current.leftStick.ReadValue() + Gamepad.current.dpad.ReadValue();
                }
                Keyboard keys = Keyboard.current;
                if (keys != null)
                {
                    held += new Vector2(keys.rightArrowKey.ReadValue() - keys.leftArrowKey.ReadValue(), keys.upArrowKey.ReadValue() - keys.downArrowKey.ReadValue());
                }
                return held.magnitude < 0.5f ? Vector2.zero : held;
            }
        }

        private static bool ConfirmPressed
        {
            get
            {
                Keyboard keys = Keyboard.current;
                return (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame) ||
                       (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame));
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            DontDestroyOnLoad(new GameObject(nameof(PadNavigation), typeof(PadNavigation)));
        }

        private void Update()
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return;
            }

            // This component replaces Unity's own navigation, which can select buttons behind a popup.
            events.sendNavigationEvents = false;

            Gamepad pad = Gamepad.current;
            Keyboard keys = Keyboard.current;
            if ((pad != null && pad.buttonEast.wasPressedThisFrame) || (keys != null && keys.escapeKey.wasPressedThisFrame))
            {
                GoBack(events);
                return;
            }

            if (GameplayActive || Input.GetMouseButtonDown(0) || Input.touchCount > 0)
            {
                Select(events, null);
                return;
            }

            if (selected != null && !IsReachable(events, selected))
            {
                Select(events, null);
            }

            bool typing = events.currentSelectedGameObject != null &&
                          events.currentSelectedGameObject.TryGetComponent(out TMP_InputField field) && field.isFocused;
            Vector2 direction = ReadDirection(pad, typing ? null : keys);
            if (typing && keys != null && (keys.tabKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame))
            {
                direction = Vector2.down;
            }
            else if (ConfirmPressed)
            {
                if (selected == null)
                {
                    Select(events, FirstChoice(events));
                }
                else
                {
                    ExecuteEvents.Execute(selected.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
                }
                return;
            }

            if (direction != Vector2.zero)
            {
                Select(events, selected == null ? FirstChoice(events) : Next(events, direction));
            }
        }

        private Vector2 ReadDirection(Gamepad pad, Keyboard keys)
        {
            if (keys != null)
            {
                if (keys.upArrowKey.wasPressedThisFrame) return Vector2.up;
                if (keys.downArrowKey.wasPressedThisFrame) return Vector2.down;
                if (keys.leftArrowKey.wasPressedThisFrame) return Vector2.left;
                if (keys.rightArrowKey.wasPressedThisFrame) return Vector2.right;
            }

            if (pad == null)
            {
                return Vector2.zero;
            }

            Vector2 stick = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
            // One move per push: the stick must come back before it counts again.
            if (stick.magnitude < 0.35f)
            {
                stickCentered = true;
            }
            if (!stickCentered || stick.magnitude < 0.6f)
            {
                return Vector2.zero;
            }

            stickCentered = false;
            return Mathf.Abs(stick.x) > Mathf.Abs(stick.y) ? new Vector2(Mathf.Sign(stick.x), 0f) : new Vector2(0f, Mathf.Sign(stick.y));
        }

        private static void GoBack(EventSystem events)
        {
            foreach (Selectable candidate in Selectable.allSelectablesArray)
            {
                if (candidate is Button button && (button.name == "BackButton" || button.name == "CloseButton") && IsReachable(events, button))
                {
                    button.onClick.Invoke();
                    return;
                }
            }
        }

        private static Selectable FirstChoice(EventSystem events)
        {
            if (events.firstSelectedGameObject != null && events.firstSelectedGameObject.TryGetComponent(out Selectable preferred) && IsReachable(events, preferred))
            {
                return preferred;
            }

            Selectable best = null;
            float bestScore = float.MaxValue;
            foreach (Selectable candidate in Selectable.allSelectablesArray)
            {
                if (!IsReachable(events, candidate))
                {
                    continue;
                }

                // Top first, then left; corner buttons only when there is nothing else.
                Vector2 point = ScreenPoint(candidate);
                float score = -point.y * 4f + point.x + (candidate.name is "BackButton" or "SoundButton" ? 100000f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            return best;
        }

        private Selectable Next(EventSystem events, Vector2 direction)
        {
            Selectable best = selected;
            float bestScore = float.MaxValue;
            Vector2 from = ScreenPoint(selected);
            foreach (Selectable candidate in Selectable.allSelectablesArray)
            {
                Vector2 offset = ScreenPoint(candidate) - from;
                float ahead = Vector2.Dot(offset, direction);
                if (candidate == selected || ahead < 5f || !IsReachable(events, candidate))
                {
                    continue;
                }

                float aside = Mathf.Abs(Vector2.Dot(offset, new Vector2(direction.y, direction.x)));
                float score = ahead + aside * 2f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            return best;
        }

        private void Select(EventSystem events, Selectable target)
        {
            if (target == selected)
            {
                return;
            }

            selected = target;
            if (frame != null)
            {
                Destroy(frame.gameObject);
            }
            if (target == null)
            {
                return;
            }

            events.SetSelectedGameObject(target.gameObject);
            frame = new GameObject("FocusFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            frame.transform.SetParent(target.transform, false);
            frame.sprite = Resources.Load<Sprite>("UI/FocusFrame");
            // Stretched whole, the frame is a circle: right for round buttons.
            frame.type = target.image != null && target.image.type == Image.Type.Simple ? Image.Type.Simple : Image.Type.Sliced;
            frame.raycastTarget = false;
            frame.rectTransform.anchorMin = Vector2.zero;
            frame.rectTransform.anchorMax = Vector2.one;
            frame.rectTransform.sizeDelta = new Vector2(22f, 22f);
        }

        private static bool IsReachable(EventSystem events, Selectable candidate)
        {
            if (!candidate.IsActive() || !candidate.IsInteractable())
            {
                return false;
            }

            Hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = ScreenPoint(candidate) }, Hits);
            return Hits.Count > 0 && Hits[0].gameObject.transform.IsChildOf(candidate.transform);
        }

        private static Vector2 ScreenPoint(Selectable target)
        {
            RectTransform rect = (RectTransform)target.transform;
            Canvas canvas = target.GetComponentInParent<Canvas>().rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        }
    }
}
