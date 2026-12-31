using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>Runs every stage from 4 on in one shared scene: it adds the game that belongs to the chosen stage.</summary>
    public sealed class StageGameHost : MonoBehaviour
    {
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite buttonSprite;
        [SerializeField] private TMP_FontAsset font;

        private void Start()
        {
            int stage = StageList.Current;
            backButton.onClick.AddListener(StageList.OpenMap);
            RectTransform back = (RectTransform)backButton.transform;
            back.anchorMin = back.anchorMax = back.pivot = new Vector2(0f, 1f);
            back.sizeDelta = new Vector2(180f, 84f);
            back.anchoredPosition = new Vector2(28f, -28f);
            backButton.gameObject.AddComponent<UI.SafeAreaOffset>();
            title.text = StageList.All[stage - 1].title;
            if (stage == 9)
            {
                // The night maze darkens the sky behind it.
                title.color = Color.white;
            }

            StageGame game = stage switch
            {
                5 => gameObject.AddComponent<MemoryGame>(),
                7 => gameObject.AddComponent<SafeOrNotGame>(),
                8 => gameObject.AddComponent<BagGame>(),
                10 => gameObject.AddComponent<OrderGame>(),
                11 => gameObject.AddComponent<RideGame>(),
                12 => gameObject.AddComponent<HelperGame>(),
                14 => gameObject.AddComponent<QuizGame>(),
                _ => gameObject.AddComponent<MazeGame>()
            };
            game.Begin(stage, (RectTransform)backButton.transform.parent, new StageKit(font, panelSprite, buttonSprite));
        }
    }

    /// <summary>What all games in the shared scene have: a score, a hint line, and a result at the end.</summary>
    public abstract class StageGame : MonoBehaviour
    {
        // The space under the title and hint, on the smallest screen shape.
        protected static readonly Vector2 PlayArea = new Vector2(1400f, 900f);
        protected static readonly Vector2 PlayCenter = new Vector2(0f, -78f);
        private const float IntroTime = 1.9f;

        private TMP_Text hint;
        private float startTime;

        protected StageKit Kit { get; private set; }
        protected RectTransform Canvas { get; private set; }
        protected ScoreBadge Score { get; private set; }
        protected int Stage { get; private set; }
        protected bool Finished { get; private set; }
        /// <summary>True once the stage title is gone and until the stage is finished.</summary>
        protected bool Playing => !Finished && Time.time > startTime;

        public void Begin(int stage, RectTransform canvas, StageKit kit)
        {
            Stage = stage;
            Canvas = canvas;
            Kit = kit;
            startTime = Time.time + IntroTime;
            Image plate = kit.NewPanel(canvas, "Hint", new Color(0.02f, 0.11f, 0.27f, 0.92f), Vector2.zero, new Vector2(920f, 58f));
            plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = plate.rectTransform.pivot = new Vector2(0.5f, 1f);
            plate.rectTransform.anchoredPosition = new Vector2(0f, -84f);
            hint = kit.NewText(plate.transform, 30f, Color.white, Vector2.zero, new Vector2(870f, 52f));
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 20f;
            hint.fontSizeMax = 30f;
            Score = ScoreBadge.Create(canvas, kit, 0);
            Build();
            UI.StageIntro.Show(canvas, kit.Font, kit.Panel, stage);
        }

        protected abstract void Build();

        protected void Say(string message) => hint.text = message;

        protected void Finish(string message)
        {
            if (Finished)
            {
                return;
            }

            Finished = true;
            UI.PadNavigation.GameplayActive = false;
            Kit.ShowResult(this, Canvas, Stage, Mathf.Min(Score.Points, StageList.MaxPoints), message);
        }

        // Back can leave in the middle of a game.
        private void OnDisable() => UI.PadNavigation.GameplayActive = false;

        protected static string ChildArt => PlayerPrefs.GetString("RoadSafety_SelectedCharacter") == "Girl" ? "Girl" : "Boy";

        /// <summary>Where a finger or the mouse is held, in units from the center of the given area.</summary>
        protected static bool TryGetPointer(RectTransform area, out Vector2 point)
        {
            point = Vector2.zero;
            if (!Input.GetMouseButton(0))
            {
                return false;
            }

            UnityEngine.Canvas canvas = area.GetComponentInParent<UnityEngine.Canvas>().rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(area, Input.mousePosition, camera, out point);
        }

        protected static void Shuffle<T>(T[] items)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
