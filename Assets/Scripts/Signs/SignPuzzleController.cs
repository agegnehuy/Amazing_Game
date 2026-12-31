using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Signs
{
    /// <summary>Level 2: name every road sign. Fewer mistakes earn more stars.</summary>
    public sealed class SignPuzzleController : MonoBehaviour
    {
        private const string Level2CompleteKey = "RoadSafety_Level2Complete";

        [SerializeField] private Button backButton;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite buttonSprite;
        [SerializeField] private TMP_FontAsset font;

        private SignQuestionView view;
        private int[] order;
        private int current;
        private int mistakes;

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

            view = SignQuestionView.Create(backButton.transform.parent, panelSprite, buttonSprite, font, new Vector2(0f, -10f));
            AskNext();
            UI.StageIntro.Show(backButton.transform.parent, font, panelSprite, 2, "TRAFFIC SIGN PUZZLE");
        }

        private void AskNext()
        {
            view.Ask(order[current], $"SIGN {current + 1} OF {order.Length}", wrongTries =>
            {
                mistakes += wrongTries;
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
            PlayerPrefs.SetInt(Level2CompleteKey, 1);
            PlayerPrefs.Save();
            int stars = mistakes <= 1 ? 3 : mistakes <= 4 ? 2 : 1;
            view.ShowResult("GREAT JOB!", "You know your road signs!", stars,
                ("NEXT STAGE", () => SceneManager.LoadScene("Level3_SafeRoadChallenge")),
                ("PLAY AGAIN", () => SceneManager.LoadScene(SceneManager.GetActiveScene().name)));
        }
    }
}
