using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>The score in the top right corner. It counts up or down, and the change floats below it.</summary>
    public sealed class ScoreBadge : MonoBehaviour
    {
        private StageKit kit;
        private TMP_Text label;
        private float shown;

        public int Points { get; private set; }

        public static ScoreBadge Create(Transform canvas, StageKit kit, int points)
        {
            Image plate = kit.NewPanel(canvas, "ScoreBadge", new Color(0.02f, 0.11f, 0.27f, 0.92f), Vector2.zero, new Vector2(230f, 84f));
            RectTransform rect = plate.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-28f, -28f);
            StageKit.NewImage(plate.transform, "Star", Resources.Load<Sprite>("Signs/Star"), StageKit.Gold, new Vector2(-70f, 1f), new Vector2(56f, 56f));
            ScoreBadge badge = plate.gameObject.AddComponent<ScoreBadge>();
            badge.kit = kit;
            badge.label = kit.NewText(plate.transform, 42f, Color.white, new Vector2(30f, 0f), new Vector2(140f, 70f));
            badge.Points = points;
            badge.shown = points;
            badge.label.text = points.ToString();
            plate.gameObject.AddComponent<UI.SafeAreaOffset>();
            return badge;
        }

        /// <summary>Adds points, or takes them away. The score never drops below zero.</summary>
        public void Add(int change)
        {
            UI.GameAudio.Play(change > 0 ? "Good" : "Bad");
            int before = Points;
            Points = Mathf.Max(0, Points + change);
            if (Points == before)
            {
                return;
            }

            StartCoroutine(StageKit.Pop(label.transform));
            StartCoroutine(FloatChange(Points - before));
        }

        private void Update()
        {
            shown = Mathf.MoveTowards(shown, Points, 160f * Time.deltaTime);
            label.text = Mathf.RoundToInt(shown).ToString();
        }

        private IEnumerator FloatChange(int change)
        {
            Image plate = kit.NewPanel(transform, "Change", change > 0 ? StageKit.Green : StageKit.Red, Vector2.zero, new Vector2(130f, 62f));
            TMP_Text text = kit.NewText(plate.transform, 38f, Color.white, Vector2.zero, new Vector2(130f, 60f));
            text.text = change > 0 ? $"+{change}" : change.ToString();
            CanvasGroup group = plate.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
            {
                plate.rectTransform.anchoredPosition = new Vector2(30f, -78f - 20f * t);
                group.alpha = Mathf.Clamp01(3f - 3f * t);
                yield return null;
            }
            Destroy(plate.gameObject);
        }
    }
}
