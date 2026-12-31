using RoadSafetyLearningGame.Stages;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Signs
{
    /// <summary>Level 2: name every road sign. Fewer mistakes earn more stars.</summary>
    public sealed class SignPuzzleController : MonoBehaviour
    {
        [SerializeField] private Button backButton;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite buttonSprite;
        [SerializeField] private TMP_FontAsset font;

        private SignQuestionView view;
        private int[] order;
        private int current;
        private StageKit kit;
        private ScoreBadge score;

        private void Start()
        {
            backButton.onClick.AddListener(() => SceneManager.LoadScene("LevelSelect"));
            order = new int[SignQuestionView.Signs.Length];
            for (int i = 0; i < order.Length; i++)
            {
                // Inside-out shuffle.
                int j = Random.Range(0, i + 1);
                order[i] = order[j];
                order[j] = i;
            }

            kit = new StageKit(font, panelSprite, buttonSprite);
            score = ScoreBadge.Create(backButton.transform.parent, kit, 0);
            view = SignQuestionView.Create(backButton.transform.parent, kit, new Vector2(0f, -10f));
            AskNext();
            UI.StageIntro.Show(backButton.transform.parent, font, panelSprite, 2);
        }

        private void AskNext()
        {
            view.Ask(order[current], $"SIGN {current + 1} OF {order.Length}", wrongTries =>
            {
                // 8 signs at 30 points and 60 for the whole set make 300.
                score.Add(Mathf.Max(10, 30 - 10 * wrongTries));
                current++;
                if (current < order.Length)
                {
                    AskNext();
                }
                else
                {
                    Finish();
                }
            });
        }

        private void Finish()
        {
            score.Add(60);
            kit.ShowResult(this, backButton.transform.parent, 2, score.Points, "You know your road signs!");
        }
    }
}
