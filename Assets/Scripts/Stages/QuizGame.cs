using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>Stage 14: the last one. Ten questions about everything the child has learned.</summary>
    public sealed class QuizGame : StageGame
    {
        private const int QuestionCount = 10;

        // The first answer is the right one; the game shuffles them.
        private static readonly (string picture, string question, string[] answers)[] Questions =
        {
            ("Items/RedLight", "The car light is red. What do the cars do?", new[] { "They stop", "They go faster", "They turn around" }),
            ("Signs/Crossing", "Where is the best place to cross?", new[] { "On the zebra crossing", "Between parked cars", "Anywhere I like" }),
            ("Items/LookLeft", "What do you do before you cross?", new[] { "Stop and look both ways", "Close my eyes", "Run very fast" }),
            ("Items/Ball", "Your ball rolls into the road. What now?", new[] { "Stop and ask a grown-up", "Run after it", "Climb on a car" }),
            ("Items/Helmet", "What protects your head on a bike?", new[] { "A helmet", "Sunglasses", "A balloon" }),
            ("Items/Vest", "How can drivers see you in the dark?", new[] { "I wear bright clothes", "I wear dark clothes", "I hide" }),
            ("Items/Phone", "When do you put your phone away?", new[] { "Before I cross", "After I cross", "Never" }),
            ("Items/SideCar1", "How do you sit in a car?", new[] { "With my seat belt on", "Standing up", "On the floor" }),
            ("Signs/Hospital", "Where does this sign lead?", new[] { "To a hospital", "To a hotel", "To a playground" }),
            ("Signs/Stop", "What does this sign tell drivers?", new[] { "Stop and look", "Drive fast", "Park here" }),
            ("Items/Headphones", "Why no loud music near the road?", new[] { "I must hear the cars", "Cars like music", "It is too quiet" }),
            ("Items/Scooter", "Where do you ride your scooter?", new[] { "On the path", "Between the cars", "On the railway" }),
            ("Signs/NoPedestrians", "What does this sign mean?", new[] { "No walking here", "Run here", "Play here" })
        };

        private readonly Button[] buttons = new Button[3];
        private readonly int[] order = { 0, 1, 2 };
        private Image picture;
        private TMP_Text count;
        private TMP_Text question;
        private int current;
        private int mistakes;
        private int firstTry;
        private bool solved;

        public int CorrectAnswer => System.Array.IndexOf(order, 0);

        protected override void Build()
        {
            Shuffle(Questions);
            Image card = Kit.NewPanel(Canvas, "Question", Color.white, PlayCenter, new Vector2(1240f, 800f));
            count = Kit.NewText(card.transform, 30f, StageKit.Blue, new Vector2(0f, 350f), new Vector2(600f, 44f));
            question = Kit.NewText(card.transform, 46f, StageKit.Navy, new Vector2(0f, 255f), new Vector2(1160f, 120f));
            picture = StageKit.NewImage(card.transform, "Picture", null, Color.white, new Vector2(-340f, -90f), new Vector2(400f, 400f));
            picture.preserveAspect = true;
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                buttons[i] = Kit.NewButton(card.transform, "Answer" + i, string.Empty, StageKit.Blue, new Vector2(255f, 75f - i * 165f), new Vector2(620f, 140f), () => Answer(index));
                buttons[i].GetComponentInChildren<TMP_Text>().fontSize = 40f;
            }
            Ask();
        }

        private void Ask()
        {
            solved = false;
            mistakes = 0;
            Shuffle(order);
            count.text = $"QUESTION {current + 1} OF {QuestionCount}";
            question.text = Questions[current].question;
            picture.sprite = Resources.Load<Sprite>(Questions[current].picture);
            StartCoroutine(StageKit.Pop(picture.transform));
            for (int i = 0; i < 3; i++)
            {
                buttons[i].interactable = true;
                buttons[i].image.color = StageKit.Blue;
                buttons[i].GetComponentInChildren<TMP_Text>().text = Questions[current].answers[order[i]];
            }
            Say("The last stage! Show what you have learned.");
        }

        public void Answer(int index)
        {
            if (solved || Finished || !buttons[index].interactable)
            {
                return;
            }

            if (index != CorrectAnswer)
            {
                mistakes++;
                buttons[index].interactable = false;
                buttons[index].image.color = StageKit.Red;
                UI.GameAudio.Play("Bad");
                StartCoroutine(StageKit.Shake((RectTransform)buttons[index].transform));
                Say("Not this one. Try again!");
                return;
            }

            solved = true;
            if (mistakes == 0)
            {
                firstTry++;
            }
            buttons[index].image.color = StageKit.Green;
            StartCoroutine(StageKit.Pop(buttons[index].transform));
            Score.Add(Mathf.Max(10, StageList.MaxPoints / QuestionCount - 10 * mistakes));
            Say("That is right!");
            StartCoroutine(Next());
        }

        private IEnumerator Next()
        {
            yield return new WaitForSeconds(1.5f);
            current++;
            if (current < QuestionCount)
            {
                Ask();
            }
            else
            {
                Finish($"{firstTry} of {QuestionCount} right on the first try. You are a road safety hero!");
            }
        }
    }
}
