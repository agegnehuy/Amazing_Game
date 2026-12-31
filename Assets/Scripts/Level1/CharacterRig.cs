using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Level1
{
    /// <summary>
    /// Animates a character built from sprite layers. It walks whenever its root moves, and the length of
    /// each step comes from the distance moved, so planted feet stay in place on the ground.
    /// </summary>
    public sealed class CharacterRig : MonoBehaviour
    {
        public enum View
        {
            Front,
            Back,
            Side
        }

        // The artwork is 1536 pixels high, with its feet this far above the bottom edge.
        private const float ArtHeight = 1536f;
        private const float SideStep = 45f;
        private const float SideSwing = 22f;
        private const float BackStep = 42f;

        private readonly GameObject[] views = new GameObject[3];
        private RectTransform frontBody;
        private RectTransform[] frontLegs;
        private RectTransform backBody;
        private RectTransform backHead;
        private RectTransform[] backLegs;
        private RectTransform[] backArms;
        private RectTransform sideBody;
        private RectTransform[] thighs;
        private RectTransform[] shins;
        private float unitsPerPixel;
        private float hipHeight;
        private View view;
        private Transform canvas;
        private Vector3 lastPosition;
        private float stride;
        private float walkWeight;
        private float idleTime;
        private float hopTime = -1f;
        private float shakeTime = -1f;

        /// <param name="art">Prefix of the sprites in Resources/Level1, such as "Boy".</param>
        public static CharacterRig Create(RectTransform root, string art, params View[] usedViews)
        {
            CharacterRig rig = root.gameObject.AddComponent<CharacterRig>();
            Transform stillArtwork = root.Find("Artwork");
            if (stillArtwork != null)
            {
                stillArtwork.gameObject.SetActive(false);
            }

            rig.unitsPerPixel = root.rect.height / ArtHeight;
            float feetY = (art.EndsWith("Girl") ? 329f : 291f) * rig.unitsPerPixel - root.rect.height * 0.5f;
            Image shadow = AddImage(root, "Shadow", "SoftShadow", new Color(0f, 0f, 0f, 0.35f));
            shadow.rectTransform.sizeDelta = new Vector2(110f, 24f);
            shadow.rectTransform.anchoredPosition = new Vector2(-3f, feetY + 3f);

            foreach (View used in usedViews)
            {
                RectTransform parent = Stretch(new GameObject(used.ToString(), typeof(RectTransform)), root);
                rig.views[(int)used] = parent.gameObject;
                switch (used)
                {
                    case View.Front:
                        rig.frontLegs = new[] { AddLayer(parent, art + "_LegL"), AddLayer(parent, art + "_LegR") };
                        rig.frontBody = AddLayer(parent, art + "_Body");
                        break;
                    case View.Back:
                        rig.backArms = new[] { AddLayer(parent, art + "Back_ArmL"), AddLayer(parent, art + "Back_ArmR") };
                        rig.backLegs = new[] { AddLayer(parent, art + "Back_LegL"), AddLayer(parent, art + "Back_LegR") };
                        rig.backBody = AddLayer(parent, art + "Back_Body");
                        rig.backHead = AddLayer(parent, art + "Back_Head");
                        break;
                    case View.Side:
                        rig.thighs = new RectTransform[2];
                        rig.shins = new RectTransform[2];
                        rig.hipHeight = feetY + (ThighLength + ShinLength) * rig.unitsPerPixel;
                        for (int i = 0; i < 2; i++)
                        {
                            // The far leg is a little darker.
                            Color tint = i == 0 ? new Color(0.78f, 0.78f, 0.82f, 1f) : Color.white;
                            rig.thighs[i] = AddLimb(parent, art + "_Thigh", tint, rig.unitsPerPixel);
                            rig.shins[i] = AddLimb(rig.thighs[i], art + "_Shin", tint, rig.unitsPerPixel);
                            // The knee is drawn over the shin's rounded top.
                            rig.shins[i].anchorMin = rig.shins[i].anchorMax = rig.thighs[i].pivot;
                            rig.shins[i].anchoredPosition = new Vector2(0f, -ThighLength * rig.unitsPerPixel);
                        }
                        rig.sideBody = AddLayer(parent, art + "_Body");
                        break;
                }
            }

            rig.canvas = root.GetComponentInParent<Canvas>().rootCanvas.transform;
            rig.lastPosition = rig.canvas.InverseTransformPoint(root.position);
            rig.idleTime = Random.value * 5f;
            rig.Show(usedViews[0]);
            return rig;
        }

        /// <summary>Only the child being played is heard walking.</summary>
        public bool FootstepSounds { get; set; }

        /// <summary>For a child who rides instead of walks.</summary>
        public bool StandStill { get; set; }

        private const float ThighLength = 146f;
        private const float ShinLength = 182f;

        public void Show(View value)
        {
            view = value;
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] != null)
                {
                    views[i].SetActive(i == (int)value);
                }
            }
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
            Show(View.Front);
            hopTime = 0f;
        }

        /// <summary>A short, gentle shake after an accident.</summary>
        public void Startle()
        {
            Show(View.Front);
            shakeTime = 0f;
        }

        private static RectTransform Stretch(GameObject child, Transform parent)
        {
            RectTransform rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        private static RectTransform AddLayer(Transform parent, string sprite)
        {
            Image image = AddImage(parent, sprite, sprite, Color.white);
            image.preserveAspect = true;
            return Stretch(image.gameObject, parent);
        }

        private static RectTransform AddLimb(Transform parent, string sprite, Color tint, float unitsPerPixel)
        {
            RectTransform rect = AddImage(parent, sprite, sprite, tint).rectTransform;
            // Turns around the joint, 28 pixels below the top of the 240-pixel sprite.
            rect.pivot = new Vector2(0.5f, 1f - 28f / 240f);
            rect.sizeDelta = Vector2.one * (240f * unitsPerPixel);
            return rect;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 position = canvas.InverseTransformPoint(transform.position);
            float moved = Mathf.Min(Vector2.Distance(position, lastPosition), 40f);
            lastPosition = position;

            float step = view == View.Side ? SideStep : BackStep;
            int lastFoot = Mathf.FloorToInt(stride / Mathf.PI);
            stride += moved / (step * transform.localScale.y) * Mathf.PI;
            if (FootstepSounds && Mathf.FloorToInt(stride / Mathf.PI) != lastFoot)
            {
                UI.GameAudio.Step();
            }
            walkWeight = Mathf.MoveTowards(walkWeight, moved > 0.05f && !StandStill ? 1f : 0f, dt * 5f);
            idleTime += dt;

            Vector2 offset = new Vector2(Shake(dt), Hop(dt) + Mathf.Sin(idleTime * 2.4f) * (1f - walkWeight) * 1.1f);
            switch (view)
            {
                case View.Front:
                    PoseFront(offset);
                    break;
                case View.Back:
                    PoseBack(offset);
                    break;
                default:
                    PoseSide(offset);
                    break;
            }
        }

        private void PoseFront(Vector2 offset)
        {
            float swing = Mathf.Sin(stride) * walkWeight;
            for (int i = 0; i < 2; i++)
            {
                frontLegs[i].anchoredPosition = offset + new Vector2(0f, Mathf.Max(0f, i == 0 ? swing : -swing) * 15f);
            }
            frontBody.anchoredPosition = offset + new Vector2(0f, Mathf.Abs(swing) * 3f);
            frontBody.localRotation = Quaternion.Euler(0f, 0f, swing * 1.5f + Mathf.Sin(idleTime * 1.3f) * (1f - walkWeight) * 0.7f);
        }

        private void PoseBack(Vector2 offset)
        {
            for (int i = 0; i < 2; i++)
            {
                float phase = stride + i * Mathf.PI;
                // While planted, a foot slides back under the body; then it lifts and swings ahead.
                float reach = Mathf.Sin(phase) * 9f * walkWeight;
                float lift = Mathf.Max(0f, Mathf.Cos(phase)) * 11f * walkWeight;
                backLegs[i].anchoredPosition = offset + new Vector2(0f, reach + lift);
                // Each arm swings against the leg on its own side.
                backArms[i].anchoredPosition = offset + new Vector2(0f, -reach * 0.7f);
                backArms[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? -1f : 1f) * Mathf.Abs(reach) * 0.25f);
            }

            float sway = Mathf.Sin(stride) * walkWeight;
            float rise = Mathf.Abs(Mathf.Cos(stride)) * 3.5f * walkWeight;
            backBody.anchoredPosition = offset + new Vector2(sway * 2f, rise);
            backBody.localRotation = Quaternion.Euler(0f, 0f, -sway * 1.6f);
            // The head stays steadier than the shoulders.
            backHead.anchoredPosition = offset + new Vector2(sway * 1.2f, rise * 0.7f);
            backHead.localRotation = Quaternion.Euler(0f, 0f, sway * 0.8f);
        }

        private void PoseSide(Vector2 offset)
        {
            float thigh = ThighLength * unitsPerPixel;
            float shin = ShinLength * unitsPerPixel;
            float longest = 0f;
            for (int i = 0; i < 2; i++)
            {
                float phase = stride + i * Mathf.PI;
                float hip = Mathf.Sin(phase) * SideSwing * walkWeight;
                float knee = (4f + Mathf.Max(0f, Mathf.Cos(phase)) * 48f) * walkWeight;
                // The art walks toward the left, so forward is a negative turn and the knee folds the other way.
                thighs[i].localRotation = Quaternion.Euler(0f, 0f, -hip);
                shins[i].localRotation = Quaternion.Euler(0f, 0f, knee);
                longest = Mathf.Max(longest, thigh * Mathf.Cos(hip * Mathf.Deg2Rad) + shin * Mathf.Cos((knee - hip) * Mathf.Deg2Rad));
            }

            // Lower the hips until the lowest foot touches the ground.
            Vector2 drop = new Vector2(0f, longest - thigh - shin);
            for (int i = 0; i < 2; i++)
            {
                thighs[i].anchoredPosition = offset + drop + new Vector2(i == 0 ? 3f : -1f, hipHeight);
            }
            sideBody.anchoredPosition = offset + drop;
            sideBody.localRotation = Quaternion.Euler(0f, 0f, (1.5f + Mathf.Sin(stride * 2f)) * walkWeight);
        }

        private float Hop(float dt)
        {
            if (hopTime < 0f)
            {
                return 0f;
            }

            hopTime += dt;
            if (hopTime >= 1.5f)
            {
                hopTime = -1f;
                return 0f;
            }
            return Mathf.Abs(Mathf.Sin(hopTime * Mathf.PI * 2f)) * 34f;
        }

        private float Shake(float dt)
        {
            if (shakeTime < 0f)
            {
                return 0f;
            }

            shakeTime += dt;
            if (shakeTime >= 0.5f)
            {
                shakeTime = -1f;
                return 0f;
            }
            return Mathf.Sin(shakeTime * 45f) * 9f * (1f - shakeTime / 0.5f);
        }
    }
}
