using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Level1
{
    /// <summary>Identifies a pooled Level 1 car, and animates its wheels, body, shadow and brake lights from how it moves.</summary>
    public sealed class Level1TrafficVehicle : MonoBehaviour
    {
        // Both wheel centers and the wheel radius, in pixels of each car sprite.
        private static readonly (string sprite, float left, float right, float radius)[] WheelLayouts =
        {
            ("CarBlue", 282f, 1134f, 115f),
            ("CarGreen", 247f, 1143f, 128f),
            ("CarRed", 260f, 1105f, 140f),
            ("CarWhiteVan", 273f, 987f, 108f),
            ("CarYellow", 226f, 1034f, 121f)
        };

        /// <summary>Set by the level before any car appears.</summary>
        public static bool HeadlightsOn;

        private readonly RectTransform[] wheels = new RectTransform[2];
        private RectTransform rect;
        private RectTransform artwork;
        private Image brakeGlow;
        private RectTransform headlight;
        private float wheelRadius;
        private float lastX;
        private float lastSpeed;
        private float pitch;
        private float brake;

        private void Awake()
        {
            rect = (RectTransform)transform;
            artwork = (RectTransform)rect.Find("Artwork");
            Image image = artwork.GetComponent<Image>();
            Vector2 pixels = image.sprite.rect.size;
            Vector2 size = rect.rect.size;
            float scale = Mathf.Min(size.x / pixels.x, size.y / pixels.y);
            float bottom = -pixels.y * scale * 0.5f;

            Image shadow = CharacterRig.AddImage(rect, "Shadow", "SoftShadow", new Color(0f, 0f, 0f, 0.55f));
            shadow.transform.SetAsFirstSibling();
            shadow.rectTransform.sizeDelta = new Vector2(pixels.x * scale * 1.06f, 22f);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, bottom + 3f);

            foreach ((string sprite, float left, float right, float radius) in WheelLayouts)
            {
                if (image.sprite.name != sprite)
                {
                    continue;
                }

                wheelRadius = radius * scale;
                for (int i = 0; i < 2; i++)
                {
                    wheels[i] = CharacterRig.AddImage(artwork, "Wheel", sprite + "_Wheel", image.color).rectTransform;
                    wheels[i].sizeDelta = Vector2.one * (wheelRadius * 2f);
                    wheels[i].anchoredPosition = new Vector2(((i == 0 ? left : right) - pixels.x * 0.5f) * scale, bottom + wheelRadius);
                }
            }

            brakeGlow = CharacterRig.AddImage(rect, "BrakeLight", "SoftGlow", Color.clear);
            brakeGlow.rectTransform.sizeDelta = new Vector2(46f, 46f);
            if (HeadlightsOn)
            {
                headlight = CharacterRig.AddImage(rect, "Headlight", "HeadlightBeam", new Color(1f, 0.93f, 0.66f, 0.6f)).rectTransform;
                headlight.pivot = new Vector2(0f, 0.5f);
                headlight.sizeDelta = new Vector2(190f, 64f);
            }
        }

        private void OnEnable()
        {
            lastX = rect.anchoredPosition.x;
            lastSpeed = 0f;
            // Cars enter from the left driving right, and from the right driving left.
            brakeGlow.rectTransform.anchoredPosition = new Vector2(Mathf.Sign(lastX) * rect.rect.width * 0.47f, 4f);
            if (headlight != null)
            {
                headlight.anchoredPosition = new Vector2(-Mathf.Sign(lastX) * rect.rect.width * 0.45f, -8f);
                headlight.localScale = new Vector3(-Mathf.Sign(lastX), 1f, 1f);
            }
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f)
            {
                return;
            }

            float x = rect.anchoredPosition.x;
            float moved = x - lastX;
            lastX = x;
            float speed = moved / Time.deltaTime;
            float acceleration = (speed - lastSpeed) / Time.deltaTime;
            lastSpeed = speed;

            // Artwork may be mirrored, which also mirrors the wheel's turning direction.
            float turn = -moved / Mathf.Max(1f, wheelRadius) * Mathf.Rad2Deg * Mathf.Sign(artwork.localScale.x);
            foreach (RectTransform wheel in wheels)
            {
                if (wheel != null)
                {
                    wheel.Rotate(0f, 0f, turn);
                }
            }

            // The nose dips when braking and lifts when pulling away.
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(acceleration / 360f, -1f, 1f) * 1.1f, 1f - Mathf.Exp(-8f * Time.deltaTime));
            artwork.localRotation = Quaternion.Euler(0f, 0f, pitch);
            artwork.anchoredPosition = new Vector2(0f, Mathf.Sin(x * 0.06f) * 0.7f);

            bool braking = Mathf.Abs(speed) < 5f || acceleration * Mathf.Sign(speed) < -40f;
            brake = Mathf.MoveTowards(brake, braking ? 1f : 0f, Time.deltaTime * 6f);
            brakeGlow.color = new Color(1f, 0.1f, 0.05f, brake * 0.85f);
        }
    }
}
