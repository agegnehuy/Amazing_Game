using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>Stage 7: ten small stories. Is the child being safe or not?</summary>
    public sealed class SafeOrNotGame : StageGame
    {
        private static readonly (string picture, string story, bool safe, string why)[] Stories =
        {
            ("Signs/Crossing", "Sara crosses the road on the zebra crossing.", true, "Drivers look for people on the zebra."),
            ("Items/Ball", "Dawit runs into the road to get his ball.", false, "Stop! Ask a grown-up to get the ball."),
            ("Items/Helmet", "Hana wears a helmet when she rides her bike.", true, "A helmet protects your head."),
            ("Items/Phone", "Yonas looks at a phone while he crosses.", false, "Eyes on the road, not on the phone."),
            ("Items/Vest", "Marta wears a bright vest in the evening.", true, "Drivers can see bright clothes."),
            ("Items/Car", "Abel walks out from between parked cars.", false, "Drivers cannot see you between cars."),
            ("Signs/TrafficLights", "Liya waits until the car light is red.", true, "Red means cars stop. Then look and cross."),
            ("Signs/NoPedestrians", "Samuel walks past this sign.", false, "This sign means: no walking here."),
            ("Items/Headphones", "Ruth listens to loud music by the road.", false, "You must be able to hear the cars."),
            ("Items/Torch", "Noah carries a light when it is dark.", true, "A light helps drivers see you.")
        };

        private Button safeButton;
        private Button unsafeButton;
        private Image picture;
        private TMP_Text count;
        private TMP_Text story;
        private int current;
        private int right;
        private bool answered;

        /// <summary>The right answer to the story on the screen.</summary>
        public bool CurrentIsSafe => Stories[current].safe;

        protected override void Build()
        {
            Shuffle(Stories);
            Image card = Kit.NewPanel(Canvas, "Story", Color.white, PlayCenter + new Vector2(0f, 105f), new Vector2(1180f, 610f));
            count = Kit.NewText(card.transform, 30f, StageKit.Blue, new Vector2(0f, 260f), new Vector2(500f, 44f));
            picture = StageKit.NewImage(card.transform, "Picture", null, Color.white, new Vector2(0f, 65f), new Vector2(330f, 330f));
            picture.preserveAspect = true;
            story = Kit.NewText(card.transform, 42f, StageKit.Navy, new Vector2(0f, -190f), new Vector2(1080f, 130f));
            safeButton = Kit.NewButton(Canvas, "SafeButton", "SAFE", StageKit.Green, PlayCenter + new Vector2(-280f, -310f), new Vector2(500f, 140f), () => Answer(true));
            unsafeButton = Kit.NewButton(Canvas, "UnsafeButton", "NOT SAFE", StageKit.Red, PlayCenter + new Vector2(280f, -310f), new Vector2(500f, 140f), () => Answer(false));
            safeButton.GetComponentInChildren<TMP_Text>().fontSize = unsafeButton.GetComponentInChildren<TMP_Text>().fontSize = 50f;
            ShowStory();
        }

        private void ShowStory()
        {
            answered = false;
            count.text = $"STORY {current + 1} OF {Stories.Length}";
            story.text = Stories[current].story;
            story.color = StageKit.Navy;
            picture.sprite = Resources.Load<Sprite>(Stories[current].picture);
            StartCoroutine(StageKit.Pop(picture.transform));
            Say("Is this safe or not safe?");
        }

        public void Answer(bool safe)
        {
            if (answered || Finished)
            {
                return;
            }

            answered = true;
            bool correct = safe == Stories[current].safe;
            if (correct)
            {
                right++;
                Score.Add(StageList.MaxPoints / Stories.Length);
            }
            else
            {
                UI.GameAudio.Play("Bad");
                StartCoroutine(StageKit.Shake(picture.rectTransform));
            }

            Say(correct ? "Yes, that is right!" : Stories[current].safe ? "Look again: this one is safe." : "Careful! This one is not safe.");
            story.text = Stories[current].why;
            story.color = correct ? StageKit.Green : StageKit.Red;
            StartCoroutine(Next());
        }

        private IEnumerator Next()
        {
            yield return new WaitForSeconds(2.4f);
            if (current + 1 < Stories.Length)
            {
                current++;
                ShowStory();
            }
            else
            {
                Finish($"You were right {right} times out of {Stories.Length}.");
            }
        }
    }
}
