using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace RoadSafetyLearningGame.Signs
{
    /// <summary>A card that shows one road sign and three possible meanings. Used by Level 2 and Level 3.</summary>
    public sealed class SignQuestionView : MonoBehaviour
    {
        /// <summary>Sprite name in Resources/Signs, its short meaning, and what a child should do.</summary>
        public static readonly (string sprite, string meaning, string advice)[] Signs =
        {
            ("Stop", "Stop", "Every car must stop here and look."),
            ("Crossing", "Cross here", "Use the zebra crossing to cross the road."),
            ("TrafficLights", "Traffic lights ahead", "Get ready to watch the lights."),
            ("NoPedestrians", "No walking here", "Find another, safer way to walk."),
            ("Yield", "Give way", "Drivers let others go first."),
            ("NoEntry", "Do not enter", "Cars must not drive in here."),
            ("SpeedLimit", "Drive 30 or slower", "Slow cars can stop in time."),
            ("Hospital", "Hospital", "You can get help here.")
        };

        private static readonly Color Navy = new Color(0.035f, 0.176f, 0.369f);
        private static readonly Color Blue = new Color(0.09f, 0.455f, 0.851f);
        private static readonly Color Green = new Color(0.18f, 0.63f, 0.16f);
        private static readonly Color Red = new Color(0.86f, 0.17f, 0.17f);

        private readonly Button[] answers = new Button[3];
        private TMP_Text title;
        private TMP_Text feedback;
        private Image sign;
        private Sprite buttonSprite;
        private TMP_FontAsset font;
        private Action<int> onSolved;
        private string advice;
        private int mistakes;
        private bool solved;

        public int CorrectAnswer { get; private set; }

        public static SignQuestionView Create(Transform parent, Sprite panelSprite, Sprite buttonSprite, TMP_FontAsset font, Vector2 position)
        {
            Image card = NewImage(parent, "SignQuestion", panelSprite, Color.white, position, new Vector2(1120f, 700f));
            card.type = Image.Type.Sliced;
            card.raycastTarget = true;
            SignQuestionView view = card.gameObject.AddComponent<SignQuestionView>();
            view.font = font;
            view.buttonSprite = buttonSprite;
            view.title = view.NewText(card.transform, 44f, Navy, new Vector2(0f, 285f), new Vector2(1040f, 70f));
            view.sign = NewImage(card.transform, "Sign", null, Color.white, new Vector2(-300f, 20f), new Vector2(390f, 390f));
            view.feedback = view.NewText(card.transform, 32f, Navy, new Vector2(0f, -280f), new Vector2(1040f, 90f));
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                view.answers[i] = view.NewButton("Answer" + i, Blue, new Vector2(245f, 155f - i * 135f), new Vector2(500f, 112f), () => view.Answer(index));
            }
            return view;
        }

        /// <param name="solvedCallback">Called with the number of wrong tries, a moment after the right answer.</param>
        public void Ask(int signIndex, string heading, Action<int> solvedCallback)
        {
            onSolved = solvedCallback;
            mistakes = 0;
            solved = false;
            title.text = heading;
            feedback.text = "What does this sign mean?";
            feedback.color = Navy;
            sign.sprite = Resources.Load<Sprite>("Signs/" + Signs[signIndex].sprite);

            var others = new List<int>();
            for (int i = 0; i < Signs.Length; i++)
            {
                if (i != signIndex)
                {
                    others.Add(i);
                }
            }

            CorrectAnswer = Random.Range(0, 3);
            for (int i = 0; i < 3; i++)
            {
                int choice = signIndex;
                if (i != CorrectAnswer)
                {
                    int pick = Random.Range(0, others.Count);
                    choice = others[pick];
                    others.RemoveAt(pick);
                }
                answers[i].GetComponentInChildren<TMP_Text>().text = Signs[choice].meaning;
                answers[i].image.color = Blue;
                answers[i].interactable = true;
            }

            StartCoroutine(Pop(sign.transform));
            advice = Signs[signIndex].advice;
        }

        public void Answer(int index)
        {
            if (solved || !answers[index].interactable)
            {
                return;
            }

            if (index != CorrectAnswer)
            {
                mistakes++;
                answers[index].interactable = false;
                answers[index].image.color = Red;
                feedback.text = "Not this one. Look again!";
                feedback.color = Red;
                StartCoroutine(Shake((RectTransform)answers[index].transform));
                return;
            }

            solved = true;
            answers[index].image.color = Green;
            feedback.text = "Yes! " + advice;
            feedback.color = Green;
            StartCoroutine(Pop(answers[index].transform));
            StartCoroutine(FinishSoon());
        }

        /// <summary>Replaces the question with a result: stars, a message and up to two buttons.</summary>
        public void ShowResult(string heading, string message, int stars, (string label, Action action) first, (string label, Action action) second)
        {
            title.text = heading;
            title.color = Green;
            feedback.text = message;
            feedback.color = Navy;
            feedback.rectTransform.anchoredPosition = new Vector2(0f, -60f);
            sign.gameObject.SetActive(false);
            foreach (Button answer in answers)
            {
                answer.gameObject.SetActive(false);
            }

            for (int i = 0; i < 3; i++)
            {
                Color color = i < stars ? new Color(1f, 0.76f, 0.1f) : new Color(0.84f, 0.87f, 0.91f);
                Image star = NewImage(transform, "Star", Resources.Load<Sprite>("Signs/Star"), color, new Vector2((i - 1) * 200f, i == 1 ? 130f : 105f), new Vector2(170f, 170f));
                StartCoroutine(Pop(star.transform, i * 0.25f));
            }

            NewButton("First", Green, new Vector2(-215f, -230f), new Vector2(390f, 108f), () => first.action()).GetComponentInChildren<TMP_Text>().text = first.label;
            NewButton("Second", Blue, new Vector2(215f, -230f), new Vector2(390f, 108f), () => second.action()).GetComponentInChildren<TMP_Text>().text = second.label;
        }

        private IEnumerator FinishSoon()
        {
            yield return new WaitForSeconds(1.6f);
            onSolved?.Invoke(mistakes);
        }

        private static IEnumerator Pop(Transform target, float delay = 0f)
        {
            target.localScale = delay > 0f ? Vector3.zero : Vector3.one * 0.8f;
            yield return new WaitForSeconds(delay);
            float from = target.localScale.x;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
            {
                float u = t - 1f;
                target.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, 1f + 2.7f * u * u * u + 1.7f * u * u);
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        private static IEnumerator Shake(RectTransform target)
        {
            Vector2 home = target.anchoredPosition;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                target.anchoredPosition = home + new Vector2(Mathf.Sin(t * 50f) * 14f * (1f - t / 0.4f), 0f);
                yield return null;
            }
            target.anchoredPosition = home;
        }

        private Button NewButton(string name, Color color, Vector2 position, Vector2 size, Action onClick)
        {
            Image image = NewImage(transform, name, buttonSprite, color, position, size);
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.78f, 0.8f);
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            NewText(image.transform, 34f, Color.white, new Vector2(0f, 4f), size - new Vector2(30f, 16f));
            return button;
        }

        private TMP_Text NewText(Transform parent, float size, Color color, Vector2 position, Vector2 area)
        {
            TextMeshProUGUI text = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = area;
            return text;
        }

        private static Image NewImage(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size)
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
    }
}
