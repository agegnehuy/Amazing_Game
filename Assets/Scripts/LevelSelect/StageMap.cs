using System;
using RoadSafetyLearningGame.Level1;
using RoadSafetyLearningGame.Stages;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.LevelSelect
{
    /// <summary>
    /// The long town map behind the stages. Drag, swipe or use the mouse wheel to scroll it. The chosen child
    /// stands at a stage and walks along the road to the next one, and the map follows.
    /// </summary>
    public sealed class StageMap : MonoBehaviour
    {
        private const float WalkSpeed = 340f;
        private const float ChildScale = 0.62f;

        // The middle of the road painted in the StageMap pictures. Stage n is point 2n.
        private static readonly Vector2[] Road =
        {
            new Vector2(-6000f, -60f), new Vector2(-5300f, -150f), new Vector2(-4030f, -250f), new Vector2(-3720f, -60f),
            new Vector2(-3410f, 30f), new Vector2(-3100f, -150f), new Vector2(-2790f, -230f), new Vector2(-2480f, -40f),
            new Vector2(-2170f, 20f), new Vector2(-1860f, -170f), new Vector2(-1550f, -260f), new Vector2(-1240f, -60f),
            new Vector2(-930f, 40f), new Vector2(-620f, -150f), new Vector2(-310f, -240f), new Vector2(0f, -40f),
            new Vector2(310f, 30f), new Vector2(620f, -150f), new Vector2(930f, -250f), new Vector2(1240f, -60f),
            new Vector2(1550f, 40f), new Vector2(1860f, -150f), new Vector2(2170f, -220f), new Vector2(2480f, -50f),
            new Vector2(2790f, 30f), new Vector2(3100f, -160f), new Vector2(3410f, -250f), new Vector2(3720f, -120f),
            new Vector2(4030f, -60f), new Vector2(5300f, 60f), new Vector2(6000f, 0f)
        };

        // Where the child was when the map was last open, so finishing a stage shows the walk to the next one.
        private static int lastStage;

        private readonly RectTransform[] skyClouds = new RectTransform[10];
        private RectTransform rect;
        private RectTransform child;
        private ScrollRect scroll;
        private float place;
        private float target;
        // The place on the map to bring to the middle.
        private float? scrollGoal;
        private Action onArrived;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            lastStage = 0;
        }

        public static Vector2 StagePoint(int stage) => Road[stage * 2];

        private bool Walking => !Mathf.Approximately(place, target);

        /// <summary>Puts the child on the map and lets it walk to the stage that comes next.</summary>
        public void Open(int currentStage)
        {
            rect = (RectTransform)transform;
            place = (lastStage == 0 ? currentStage : lastStage) * 2f;
            target = currentStage * 2f;
            lastStage = currentStage;

            string art = PlayerPrefs.GetString("RoadSafety_SelectedCharacter") == "Girl" ? "Girl" : "Boy";
            child = new GameObject("Child", typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(transform, false);
            child.sizeDelta = new Vector2(205f, 285f);
            child.localScale = new Vector3(-ChildScale, ChildScale, 1f);
            MoveChild();
            CharacterRig.Create(child, art, CharacterRig.View.Side).FootstepSounds = true;

            for (int i = 0; i < skyClouds.Length; i++)
            {
                Image cloud = StageKit.NewImage(transform, "SkyCloud", Resources.Load<Sprite>("LevelPictures/Cloud"), new Color(1f, 1f, 1f, 0.6f), new Vector2(-4600f + i * 1000f, i % 2 == 0 ? 430f : 480f), new Vector2(300f, 140f));
                skyClouds[i] = cloud.rectTransform;
            }

            scroll = transform.parent.gameObject.AddComponent<ScrollRect>();
            scroll.vertical = false;
            scroll.content = rect;
            scroll.viewport = (RectTransform)transform.parent;
            scroll.scrollSensitivity = 60f;
            // It stops at the ends of the town: bouncing past them would show the empty space behind the map.
            scroll.movementType = ScrollRect.MovementType.Clamped;
            FitHeight();
            Canvas.ForceUpdateCanvases();
            SetScroll(ScrollFor(PointAt(place).x));
            scrollGoal = PointAt(target).x;
        }

        /// <summary>Walks to a stage first. A second press while walking goes there at once.</summary>
        public void WalkTo(int stage, Action arrived)
        {
            lastStage = stage;
            bool hurry = onArrived != null || Mathf.Approximately(place, stage * 2f);
            // From far away the child starts one stage before, so nobody has to wait for a long walk.
            place = Mathf.Clamp(place, stage * 2f - 2f, stage * 2f + 2f);
            target = stage * 2f;
            onArrived = arrived;
            MoveChild();
            if (hurry)
            {
                Arrive();
            }
        }

        public void ScrollTo(int stage) => scrollGoal = StagePoint(stage).x;

        private void Update()
        {
            FitHeight();
            for (int i = 0; i < skyClouds.Length; i++)
            {
                Vector2 position = skyClouds[i].anchoredPosition + new Vector2((12f + 4f * i) * Time.deltaTime, 0f);
                skyClouds[i].anchoredPosition = position.x > rect.rect.width * 0.5f + 200f ? new Vector2(-position.x, position.y) : position;
            }

            // The child's own hand always wins over the automatic scrolling.
            if (Input.GetMouseButton(0) || Input.mouseScrollDelta != Vector2.zero)
            {
                scrollGoal = null;
            }
            if (Walking)
            {
                Walk();
            }
            if (scrollGoal.HasValue)
            {
                float goal = ScrollFor(scrollGoal.Value);
                float now = Mathf.Lerp(rect.anchoredPosition.x, goal, 1f - Mathf.Exp(-6f * Time.deltaTime));
                SetScroll(now);
                if (Mathf.Abs(now - goal) < 1f)
                {
                    scrollGoal = null;
                }
            }
        }

        private void Walk()
        {
            float unitsPerPoint = Vector2.Distance(PointAt(place + 0.01f), PointAt(place - 0.01f)) / 0.02f;
            place = Mathf.MoveTowards(place, target, WalkSpeed * Time.deltaTime / unitsPerPoint);
            // The art faces left.
            child.localScale = new Vector3(target > place ? -ChildScale : ChildScale, ChildScale, 1f);
            MoveChild();
            if (!Walking && onArrived != null)
            {
                Arrive();
            }
        }

        // The pictures are taller than every normal screen; an even taller one enlarges the map.
        private void FitHeight()
        {
            rect.localScale = Vector3.one * Mathf.Max(1f, ((RectTransform)rect.parent).rect.height / rect.rect.height);
        }

        // The map position that shows a point in the middle, without going past the ends of the map.
        private float ScrollFor(float x)
        {
            float scale = rect.localScale.x;
            float room = Mathf.Max(0f, (rect.rect.width * scale - ((RectTransform)rect.parent).rect.width) * 0.5f);
            return Mathf.Clamp(-x * scale, -room, room);
        }

        private void SetScroll(float x)
        {
            scroll.velocity = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        private void Arrive()
        {
            Action arrived = onArrived;
            onArrived = null;
            arrived();
        }

        private void MoveChild()
        {
            // The feet are 88 units below the middle of the artwork.
            child.anchoredPosition = PointAt(place) + new Vector2(0f, 88f * ChildScale - 22f);
        }

        // Catmull-Rom curve, the same one the pictures were painted with.
        private static Vector2 PointAt(float at)
        {
            int i = Mathf.Clamp((int)at, 1, Road.Length - 3);
            float t = at - i;
            Vector2 a = Road[i - 1], b = Road[i], c = Road[i + 1], d = Road[i + 2];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }
    }
}
