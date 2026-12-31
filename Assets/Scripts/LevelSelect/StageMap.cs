using System;
using RoadSafetyLearningGame.Level1;
using UnityEngine;

namespace RoadSafetyLearningGame.LevelSelect
{
    /// <summary>The town map behind the stages. The chosen child stands at a stage and walks along the road to the next one.</summary>
    public sealed class StageMap : MonoBehaviour
    {
        private const float WalkSpeed = 300f;
        private const float ChildScale = 0.62f;

        // The middle of the road painted in StageMap.png. Stages 1, 2 and 3 are points 2, 4 and 6.
        private static readonly Vector2[] Road =
        {
            new Vector2(-1700f, -60f), new Vector2(-1300f, -150f), new Vector2(-620f, -250f), new Vector2(-310f, -60f), new Vector2(0f, 30f),
            new Vector2(310f, -150f), new Vector2(620f, 40f), new Vector2(1300f, 190f), new Vector2(1700f, 150f)
        };

        // Where the child was when the map was last open, so finishing a stage shows the walk to the next one.
        private static int lastStage;

        private RectTransform rect;
        private RectTransform child;
        private float place;
        private float target;
        private Action onArrived;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            lastStage = 0;
        }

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
            CharacterRig.Create(child, art, CharacterRig.View.Side);
        }

        /// <summary>Walks to a stage first. A second press while walking goes there at once.</summary>
        public void WalkTo(int stage, Action arrived)
        {
            lastStage = stage;
            bool hurry = onArrived != null || Mathf.Approximately(place, stage * 2f);
            target = stage * 2f;
            onArrived = arrived;
            if (hurry)
            {
                Arrive();
            }
        }

        private void Update()
        {
            // The art covers every screen up to 21:9 at its own size; anything beyond that enlarges it.
            Vector2 canvas = ((RectTransform)rect.parent).rect.size;
            rect.localScale = Vector3.one * Mathf.Max(1f, canvas.x / rect.rect.width, canvas.y / rect.rect.height);

            if (Mathf.Approximately(place, target))
            {
                return;
            }

            float unitsPerPoint = Vector2.Distance(PointAt(place + 0.01f), PointAt(place - 0.01f)) / 0.02f;
            place = Mathf.MoveTowards(place, target, WalkSpeed * Time.deltaTime / unitsPerPoint);
            // The art faces left.
            child.localScale = new Vector3(target > place ? -ChildScale : ChildScale, ChildScale, 1f);
            MoveChild();
            if (Mathf.Approximately(place, target) && onArrived != null)
            {
                Arrive();
            }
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

        // Catmull-Rom curve, the same one the picture was painted with.
        private static Vector2 PointAt(float at)
        {
            int i = Mathf.Clamp((int)at, 1, Road.Length - 3);
            float t = at - i;
            Vector2 a = Road[i - 1], b = Road[i], c = Road[i + 1], d = Road[i + 2];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }
    }
}
