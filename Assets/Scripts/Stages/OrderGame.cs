using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>Stage 10: tap four pictures in the right order. Three small lessons of four steps each.</summary>
    public sealed class OrderGame : StageGame
    {
        private const int Steps = 4;

        private static readonly (string task, (string picture, string step)[] steps)[] Rounds =
        {
            ("Cross the road", new[] { ("Signs/Stop", "Stop at the edge"), ("Items/LookLeft", "Look left"), ("Items/LookRight", "Look right"), ("Signs/Crossing", "Walk on the zebra") }),
            ("Cross at the lights", new[] { ("Items/RedLight", "Wait for the red car light"), ("Items/SideCar2", "Check that the cars stopped"), ("Signs/Crossing", "Walk on the zebra"), ("Maze/School", "Arrive at school") }),
            ("Go for a ride", new[] { ("Items/Helmet", "Put on your helmet"), ("Items/Scooter", "Get on your scooter"), ("Items/BikePath", "Ride on the path"), ("Signs/Stop", "Stop before the road") })
        };

        private readonly Button[] cards = new Button[Steps];
        private readonly int[] order = new int[Steps];
        private int round;
        private int next;
        private int mistakes;
        private bool busy;

        /// <summary>The card that shows the step to tap now.</summary>
        public int CorrectCard => System.Array.IndexOf(order, next);

        protected override void Build() => ShowRound();

        private void ShowRound()
        {
            next = 0;
            mistakes = 0;
            busy = false;
            for (int i = 0; i < Steps; i++)
            {
                order[i] = i;
            }
            Shuffle(order);

            for (int i = 0; i < Steps; i++)
            {
                if (cards[i] != null)
                {
                    Destroy(cards[i].gameObject);
                }
                int index = i;
                (string picture, string step) = Rounds[round].steps[order[i]];
                cards[i] = Kit.NewButton(Canvas, "Step" + i, step, Color.white, PlayCenter + new Vector2((i - 1.5f) * 345f, 0f), new Vector2(325f, 500f), () => Tap(index));
                TMP_Text label = cards[i].GetComponentInChildren<TMP_Text>();
                label.color = StageKit.Navy;
                label.rectTransform.anchoredPosition = new Vector2(0f, -155f);
                label.rectTransform.sizeDelta = new Vector2(285f, 130f);
                Image art = StageKit.NewImage(cards[i].transform, "Picture", Resources.Load<Sprite>(picture), Color.white, new Vector2(0f, 65f), new Vector2(250f, 250f));
                art.preserveAspect = true;
                StartCoroutine(StageKit.Pop(cards[i].transform, 0.05f + i * 0.08f));
            }
            Say($"{round + 1} of {Rounds.Length}: {Rounds[round].task}. What comes first?");
        }

        public void Tap(int index)
        {
            if (busy || Finished || order[index] < next)
            {
                return;
            }

            if (order[index] != next)
            {
                mistakes++;
                UI.GameAudio.Play("Bad");
                StartCoroutine(StageKit.Shake((RectTransform)cards[index].transform));
                Say(next == 0 ? "Not yet. What do you do first?" : "Not yet. Something else comes before that.");
                return;
            }

            // 12 steps at 25 points make 300.
            Score.Add(Mathf.Max(10, 25 - 5 * mistakes));
            mistakes = 0;
            next++;
            cards[index].image.color = new Color(0.72f, 0.94f, 0.7f);
            Image badge = StageKit.NewImage(cards[index].transform, "Number", Resources.Load<Sprite>("LevelPictures/Disc"), StageKit.Green, new Vector2(-118f, 205f), new Vector2(84f, 84f));
            Kit.NewText(badge.transform, 50f, Color.white, Vector2.zero, new Vector2(84f, 80f)).text = next.ToString();
            StartCoroutine(StageKit.Pop(badge.transform));
            if (next < Steps)
            {
                Say("Yes! And then?");
                return;
            }

            busy = true;
            Say("Perfect! That is the safe way.");
            StartCoroutine(NextRound());
        }

        private IEnumerator NextRound()
        {
            yield return new WaitForSeconds(1.7f);
            round++;
            if (round < Rounds.Length)
            {
                ShowRound();
            }
            else
            {
                round--;
                Finish("You know every step by heart!");
            }
        }
    }
}
