using System;
using System.Collections;
using System.Collections.Generic;
using RoadSafetyLearningGame.Stages;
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


        private readonly Button[] answers = new Button[3];
        private TMP_Text title;
        private TMP_Text feedback;
        private Image sign;
        private Action<int> onSolved;
        private string advice;
        private int mistakes;
        private bool solved;

        public int CorrectAnswer { get; private set; }

        public static SignQuestionView Create(Transform parent, StageKit kit, Vector2 position)
        {
            Image card = kit.NewPanel(parent, "SignQuestion", Color.white, position, new Vector2(1120f, 700f));
            card.raycastTarget = true;
            SignQuestionView view = card.gameObject.AddComponent<SignQuestionView>();
            view.title = kit.NewText(card.transform, 44f, StageKit.Navy, new Vector2(0f, 285f), new Vector2(1040f, 70f));
            view.sign = StageKit.NewImage(card.transform, "Sign", null, Color.white, new Vector2(-300f, 20f), new Vector2(390f, 390f));
            view.feedback = kit.NewText(card.transform, 32f, StageKit.Navy, new Vector2(0f, -280f), new Vector2(1040f, 90f));
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                view.answers[i] = kit.NewButton(card.transform, "Answer" + i, string.Empty, StageKit.Blue, new Vector2(245f, 155f - i * 135f), new Vector2(500f, 112f), () => view.Answer(index));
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
            feedback.color = StageKit.Navy;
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
                answers[i].image.color = StageKit.Blue;
                answers[i].interactable = true;
            }

            StartCoroutine(StageKit.Pop(sign.transform));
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
                UI.GameAudio.Play("Bad");
                answers[index].interactable = false;
                answers[index].image.color = StageKit.Red;
                feedback.text = "Not this one. Look again!";
                feedback.color = StageKit.Red;
                StartCoroutine(StageKit.Shake((RectTransform)answers[index].transform));
                return;
            }

            solved = true;
            UI.GameAudio.Play("Good");
            answers[index].image.color = StageKit.Green;
            feedback.text = "Yes! " + advice;
            feedback.color = StageKit.Green;
            StartCoroutine(StageKit.Pop(answers[index].transform));
            StartCoroutine(FinishSoon());
        }

        private IEnumerator FinishSoon()
        {
            yield return new WaitForSeconds(1.6f);
            onSolved?.Invoke(mistakes);
        }
    }
}
