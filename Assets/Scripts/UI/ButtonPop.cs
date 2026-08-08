using UnityEngine;
using UnityEngine.EventSystems;

namespace RoadSafetyLearningGame.UI
{
    public sealed class ButtonPop : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField, Min(1f)] private float hoverScale = 1.06f;
        [SerializeField, Min(1f)] private float pressScale = 1.12f;

        private RectTransform target;
        private Vector3 baseScale;
        private bool hovering;
        private bool pressed;
        private bool initialized;

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (initialized)
            {
                return;
            }

            target = (RectTransform)transform;
            baseScale = target.localScale;
            initialized = true;
        }

        private void Update()
        {
            Initialize();
            float desired = (pressed || hovering) ? (pressed ? pressScale : hoverScale) : 1f;
            float t = Time.deltaTime * 12f;
            target.localScale = Vector3.Lerp(target.localScale, baseScale * desired, t);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovering = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovering = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
        }
    }
}
