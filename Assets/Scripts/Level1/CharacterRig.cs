using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Level1
{
    /// <summary>Animates a character from three layers (body, left leg, right leg). It walks whenever its root moves.</summary>
    public sealed class CharacterRig : MonoBehaviour
    {
        private const float StepLength = 46f;
        private const float FootPaddingRatio = 0.195f;

        private RectTransform body;
        private RectTransform leftLeg;
        private RectTransform rightLeg;
        private Transform canvas;
        private Vector3 lastPosition;
        private float stride;
        private float walkWeight;
        private float idleTime;
        private float hopTime = -1f;
        private float shakeTime = -1f;

        /// <param name="art">Prefix of the sprites in Resources/Level1, such as "Boy".</param>
        public static CharacterRig Create(RectTransform root, string art)
        {
            CharacterRig rig = root.gameObject.AddComponent<CharacterRig>();
            Transform stillArtwork = root.Find("Artwork");
            if (stillArtwork != null)
            {
                stillArtwork.gameObject.SetActive(false);
            }

            Image shadow = AddImage(root, "Shadow", "SoftShadow", new Color(0f, 0f, 0f, 0.35f));
            shadow.rectTransform.sizeDelta = new Vector2(110f, 24f);
            shadow.rectTransform.anchoredPosition = new Vector2(-6f, root.rect.height * (FootPaddingRatio - 0.5f) + 5f);
            rig.leftLeg = AddLayer(root, art + "_LegL");
            rig.rightLeg = AddLayer(root, art + "_LegR");
            rig.body = AddLayer(root, art + "_Body");
            rig.canvas = root.GetComponentInParent<Canvas>().rootCanvas.transform;
            rig.lastPosition = rig.canvas.InverseTransformPoint(root.position);
            rig.idleTime = Random.value * 5f;
            return rig;
        }

        public static Image AddImage(Transform parent, string name, string sprite, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            if (sprite != null)
            {
                image.sprite = Resources.Load<Sprite>("Level1/" + sprite);
            }
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Happy jumps after a safe crossing.</summary>
        public void Cheer()
        {
            hopTime = 0f;
        }

        /// <summary>A short, gentle shake after an accident.</summary>
        public void Startle()
        {
            shakeTime = 0f;
        }

        private static RectTransform AddLayer(RectTransform root, string sprite)
        {
            Image image = AddImage(root, sprite, sprite, Color.white);
            image.preserveAspect = true;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 position = canvas.InverseTransformPoint(transform.position);
            float moved = Mathf.Min(Vector2.Distance(position, lastPosition), 40f);
            lastPosition = position;

            // Steps follow the distance walked, so the feet never slide.
            stride += moved / (StepLength * transform.localScale.y) * Mathf.PI;
            walkWeight = Mathf.MoveTowards(walkWeight, moved > 0.05f ? 1f : 0f, dt * 6f);
            idleTime += dt;

            float swing = Mathf.Sin(stride) * walkWeight;
            float breath = Mathf.Sin(idleTime * 2.4f) * (1f - walkWeight);
            float hop = 0f;
            if (hopTime >= 0f)
            {
                hopTime += dt;
                hop = Mathf.Abs(Mathf.Sin(hopTime * Mathf.PI * 2f)) * 34f;
                if (hopTime >= 1.5f)
                {
                    hopTime = -1f;
                    hop = 0f;
                }
            }

            float shake = 0f;
            if (shakeTime >= 0f)
            {
                shakeTime += dt;
                shake = Mathf.Sin(shakeTime * 45f) * 9f * Mathf.Max(0f, 1f - shakeTime / 0.5f);
                if (shakeTime >= 0.5f)
                {
                    shakeTime = -1f;
                }
            }

            leftLeg.anchoredPosition = new Vector2(shake, Mathf.Max(0f, swing) * 15f + hop);
            rightLeg.anchoredPosition = new Vector2(shake, Mathf.Max(0f, -swing) * 15f + hop);
            body.anchoredPosition = new Vector2(shake, Mathf.Abs(swing) * 4f + breath * 1.2f + hop);
            body.localRotation = Quaternion.Euler(0f, 0f, swing * 2f);
        }
    }
}
