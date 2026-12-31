using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>The font, sprites and building blocks every stage screen is made of.</summary>
    public sealed class StageKit
    {
        public static readonly Color Navy = new Color(0.035f, 0.176f, 0.369f);
        public static readonly Color Blue = new Color(0.09f, 0.455f, 0.851f);
        public static readonly Color Green = new Color(0.18f, 0.63f, 0.16f);
        public static readonly Color Red = new Color(0.86f, 0.17f, 0.17f);
        public static readonly Color Gold = new Color(1f, 0.76f, 0.1f);
        private static readonly Color EmptyStar = new Color(0.84f, 0.87f, 0.91f);

        public readonly TMP_FontAsset Font;
        public readonly Sprite Panel;
        public readonly Sprite ButtonSprite;

        public StageKit(TMP_FontAsset font, Sprite panel, Sprite button)
        {
            Font = font;
            Panel = panel;
            ButtonSprite = button;
        }

        public static Image NewImage(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
            return image;
        }

        public Image NewPanel(Transform parent, string name, Color color, Vector2 position, Vector2 size)
        {
            Image image = NewImage(parent, name, Panel, color, position, size);
            image.type = Image.Type.Sliced;
            return image;
        }

        public TMP_Text NewText(Transform parent, float size, Color color, Vector2 position, Vector2 area)
        {
            TextMeshProUGUI text = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = Font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = area;
            return text;
        }

        public Button NewButton(Transform parent, string name, string label, Color color, Vector2 position, Vector2 size, Action onClick)
        {
            Image image = NewImage(parent, name, ButtonSprite, color, position, size);
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.78f, 0.8f);
            button.colors = colors;
            UI.GameAudio.AddTap(button);
            button.onClick.AddListener(() => onClick());
            NewText(image.transform, 34f, Color.white, new Vector2(0f, 4f), size - new Vector2(30f, 16f)).text = label;
            return button;
        }

        /// <summary>Three stars that pop in one after another.</summary>
        public static void AddStars(MonoBehaviour owner, Transform parent, int stars, Vector2 center, float size)
        {
            for (int i = 0; i < 3; i++)
            {
                Vector2 position = center + new Vector2((i - 1) * size * 1.18f, i == 1 ? size * 0.15f : 0f);
                Image star = NewImage(parent, "Star", Resources.Load<Sprite>("Signs/Star"), i < stars ? Gold : EmptyStar, position, Vector2.one * size);
                owner.StartCoroutine(Pop(star.transform, i * 0.25f));
            }
        }

        public static string ScoreLine(int points, bool newBest, int stage)
        {
            return newBest ? $"SCORE {points}   NEW BEST!" : $"SCORE {points}   BEST {StageList.BestPoints(stage)}";
        }

        /// <summary>Saves the stage and shows its stars and score, with buttons for the next stage and another try.</summary>
        public void ShowResult(MonoBehaviour owner, Transform canvas, int stage, int points, string message)
        {
            bool newBest = StageList.Finish(stage, points);
            Image dim = NewImage(canvas, "StageResult", null, new Color(0.02f, 0.08f, 0.2f, 0.65f), Vector2.zero, Vector2.zero);
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.raycastTarget = true;
            Transform card = NewPanel(dim.transform, "Card", Color.white, Vector2.zero, new Vector2(1000f, 690f)).transform;

            string child = PlayerPrefs.GetString("ChildName", string.Empty).Trim();
            TMP_Text heading = NewText(card, 60f, Green, new Vector2(0f, 270f), new Vector2(900f, 80f));
            heading.enableAutoSizing = true;
            heading.fontSizeMin = 30f;
            heading.fontSizeMax = 60f;
            heading.richText = false;
            heading.text = child.Length == 0 ? "GREAT JOB!" : $"GREAT JOB, {child.ToUpper()}!";
            AddStars(owner, card, StageList.StarsFor(points), new Vector2(0f, 105f), 180f);
            NewText(card, 46f, Navy, new Vector2(0f, -45f), new Vector2(900f, 60f)).text = ScoreLine(points, newBest, stage);
            NewText(card, 32f, Navy, new Vector2(0f, -120f), new Vector2(900f, 90f)).text = message;
            NewButton(card, "PlayAgain", "PLAY AGAIN", Blue, new Vector2(-215f, -245f), new Vector2(390f, 108f), () => StageList.Open(stage));
            bool reward = stage == StageList.Count && Certificate.Earned;
            string next = reward ? "MY CERTIFICATE" : stage < StageList.Count ? "NEXT STAGE" : "STAGE MAP";
            NewButton(card, "NextStage", next, Green, new Vector2(215f, -245f), new Vector2(390f, 108f), () =>
            {
                if (reward)
                {
                    Certificate.Show(owner, canvas, this);
                }
                else
                {
                    StageList.OpenNext(stage);
                }
            });
            owner.StartCoroutine(Pop(card));
            owner.StartCoroutine(Confetti(dim.transform));
            UI.GameAudio.Play("Win");
        }

        public static IEnumerator Pop(Transform target, float delay = 0f)
        {
            target.localScale = delay > 0f ? Vector3.zero : Vector3.one * 0.8f;
            yield return new WaitForSeconds(delay);
            float from = delay > 0f ? 0f : 0.8f;
            for (float t = 0f; t < 1f && target != null; t += Time.deltaTime / 0.3f)
            {
                // Ease out with a small overshoot.
                float u = t - 1f;
                target.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, 1f + 2.7f * u * u * u + 1.7f * u * u);
                yield return null;
            }
            if (target != null)
            {
                target.localScale = Vector3.one;
            }
        }

        public static IEnumerator Confetti(Transform canvas)
        {
            Color[] colors = { new Color(1f, 0.8f, 0.1f), new Color(0.2f, 0.75f, 0.3f), new Color(0.95f, 0.25f, 0.3f), new Color(0.2f, 0.55f, 0.95f) };
            var pieces = new RectTransform[60];
            var velocities = new Vector2[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = NewImage(canvas, "Confetti", null, colors[i % colors.Length], new Vector2(Random.Range(-60f, 60f), 160f), new Vector2(14f, 20f)).rectTransform;
                velocities[i] = new Vector2(Random.Range(-620f, 620f), Random.Range(250f, 800f));
            }

            // The screen, and the confetti with it, can be closed before the last piece has landed.
            for (float t = 0f; t < 3f && canvas != null; t += Time.deltaTime)
            {
                for (int i = 0; i < pieces.Length; i++)
                {
                    velocities[i] = new Vector2(velocities[i].x * (1f - Time.deltaTime), Mathf.Max(-420f, velocities[i].y - 900f * Time.deltaTime));
                    pieces[i].anchoredPosition += velocities[i] * Time.deltaTime;
                    pieces[i].localRotation = Quaternion.Euler(0f, 0f, t * 300f + i * 40f);
                }
                yield return null;
            }

            for (int i = 0; canvas != null && i < pieces.Length; i++)
            {
                UnityEngine.Object.Destroy(pieces[i].gameObject);
            }
        }

        public static IEnumerator Shake(RectTransform target)
        {
            Vector2 home = target.anchoredPosition;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                target.anchoredPosition = home + new Vector2(Mathf.Sin(t * 50f) * 14f * (1f - t / 0.4f), 0f);
                yield return null;
            }
            target.anchoredPosition = home;
        }
    }

    public static class RectTransformExtensions
    {
        /// <summary>Puts a new object under a parent with a size and scale.</summary>
        public static RectTransform Under(this RectTransform rect, Transform parent, Vector2 size, Vector3 scale)
        {
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.localScale = scale;
            return rect;
        }
    }
}
