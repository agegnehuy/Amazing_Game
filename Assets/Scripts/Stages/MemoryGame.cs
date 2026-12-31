using System.Collections;
using RoadSafetyLearningGame.Signs;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>Stage 5: turn over two cards at a time and find the six pairs of road signs.</summary>
    public sealed class MemoryGame : StageGame
    {
        private const int Pairs = 6;

        private readonly Button[] cards = new Button[Pairs * 2];
        private readonly Image[] faces = new Image[Pairs * 2];
        private readonly bool[] open = new bool[Pairs * 2];
        private int[] signs;
        private int first = -1;
        private int misses;
        private int found;
        private bool busy;

        /// <summary>The sign on every card, by position.</summary>
        public int[] Signs => signs;

        protected override void Build()
        {
            var all = new int[SignQuestionView.Signs.Length];
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = i;
            }
            Shuffle(all);
            signs = new int[cards.Length];
            for (int i = 0; i < signs.Length; i++)
            {
                signs[i] = all[i / 2];
            }
            Shuffle(signs);

            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                Vector2 position = PlayCenter + new Vector2((i % 4 - 1.5f) * 290f, (1 - i / 4) * 290f);
                cards[i] = Kit.NewButton(Canvas, "Card" + i, "?", StageKit.Blue, position, new Vector2(264f, 264f), () => Turn(index));
                cards[i].GetComponentInChildren<TMPro.TMP_Text>().fontSize = 120f;
                faces[i] = StageKit.NewImage(cards[i].transform, "Sign", Resources.Load<Sprite>("Signs/" + SignQuestionView.Signs[signs[i]].sprite), Color.white, new Vector2(0f, 4f), new Vector2(206f, 206f));
                faces[i].gameObject.SetActive(false);
            }
            Say("Find two cards with the same road sign!");
        }

        public void Turn(int index)
        {
            if (busy || open[index] || Finished)
            {
                return;
            }

            StartCoroutine(Flip(index, true));
            if (first < 0)
            {
                first = index;
                return;
            }

            StartCoroutine(Compare(first, index));
            first = -1;
        }

        private IEnumerator Compare(int a, int b)
        {
            busy = true;
            yield return new WaitForSeconds(0.45f);
            (string _, string meaning, string advice) = SignQuestionView.Signs[signs[a]];
            if (signs[a] == signs[b])
            {
                cards[a].image.color = cards[b].image.color = new Color(0.72f, 0.94f, 0.7f);
                StartCoroutine(StageKit.Pop(cards[a].transform));
                StartCoroutine(StageKit.Pop(cards[b].transform));
                Say($"{meaning}! {advice}");
                // The first few misses are free: nobody knows the cards yet.
                Score.Add(Mathf.Max(20, 50 - 5 * Mathf.Max(0, misses - 2)));
                misses = 0;
                found++;
                if (found == Pairs)
                {
                    yield return new WaitForSeconds(1.6f);
                    Finish("You found every pair of signs!");
                }
            }
            else
            {
                misses++;
                Say("Not the same. Remember where they are!");
                yield return new WaitForSeconds(0.7f);
                StartCoroutine(Flip(a, false));
                yield return Flip(b, false);
            }
            busy = false;
        }

        private IEnumerator Flip(int index, bool show)
        {
            open[index] = show;
            UI.GameAudio.Play("Flip");
            Transform card = cards[index].transform;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.24f)
            {
                if (t > 0.5f)
                {
                    SetFace(index, show);
                }
                card.localScale = new Vector3(Mathf.Max(0.03f, Mathf.Abs(1f - 2f * t)), 1f, 1f);
                yield return null;
            }
            SetFace(index, show);
            card.localScale = Vector3.one;
        }

        private void SetFace(int index, bool show)
        {
            faces[index].gameObject.SetActive(show);
            cards[index].GetComponentInChildren<TMPro.TMP_Text>(true).gameObject.SetActive(!show);
            cards[index].image.color = show ? Color.white : StageKit.Blue;
        }
    }
}
