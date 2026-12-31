using System;
using System.Collections;
using System.Collections.Generic;
using RoadSafetyLearningGame.Signs;
using RoadSafetyLearningGame.Stages;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace RoadSafetyLearningGame.Level1
{
    public sealed class TrafficLightLevelController : MonoBehaviour
    {
        public enum LightColor
        {
            Red,
            Green,
            Yellow
        }

        private const string SelectedCharacterKey = "RoadSafety_SelectedCharacter";
        private const int ChallengeRounds = 3;
        private static readonly Color EveningTint = new Color(0.62f, 0.62f, 0.86f, 1f);
        private const string LastStartingLightKey = "RoadSafety_Level1LastStartingLight";
        private const float WaitingPlayerScale = 0.9f;
        // Characters shrink a little with distance, and walk to the middle of the far sidewalk.
        private const float FarPlayerScale = 0.8f;
        private const float FarSidewalkFeetY = 6f;
        // The player's visible shoes must stop at the visual center of the refuge
        // (the point marked by the user), not at its upper edge beside the zebra.
        private const float WaitingIslandSurfaceOffset = 0f;
        // shortcut: cars enter and leave 1400 units from the center, off-screen up to 21:9; raise it for wider displays.
        private const float LaneHalfLength = 1400f;
        private const float CrossingHalfWidth = 125f;
        private const float StopBuffer = 75f;
        private const float CarAcceleration = 360f;

        // Set by Play Again so the child is not asked to choose a character again.
        private static bool replaySameCharacter;
        // Level 3 only: safe crossings so far.
        private static int roundsDone;
        // Points kept from the rounds before this one, and accidents since the stage was opened.
        private static int pointsBefore;
        private static int accidents;
        // The character PNGs have different transparent gaps below their shoes.
        // These measured ratios let the visible feet land on the waiting island.
        private const float BoyBottomPaddingRatio = 288f / 1536f;
        private const float GirlBottomPaddingRatio = 325f / 1536f;

        [Header("Level 3")]
        [Tooltip("Evening street, faster cars, and a road sign question before each of three crossings.")]
        [SerializeField] private bool eveningChallenge;

        [Header("Character Selection")]
        [SerializeField] private RectTransform characterChoiceOverlay;
        [SerializeField] private Button boyButton;
        [SerializeField] private Button girlButton;
        [SerializeField] private RectTransform boyRect;
        [SerializeField] private RectTransform girlRect;

        [Header("Near Lane - Left to Right")]
        [SerializeField] private RectTransform nearLaneSpawn;
        [SerializeField] private RectTransform nearLaneExit;
        [SerializeField] private RectTransform[] nearLaneCars;

        [Header("Far Lane - Right to Left")]
        [SerializeField] private RectTransform farLaneSpawn;
        [SerializeField] private RectTransform farLaneExit;
        [SerializeField] private RectTransform[] farLaneCars;

        [Header("Vehicle Spawning")]
        [SerializeField, Min(50f)] private float carSpeed = 250f;
        [SerializeField, Min(0.5f)] private float minimumSpawnInterval = 1.1f;
        [SerializeField, Min(0.5f)] private float maximumSpawnInterval = 1.8f;
        [SerializeField, Min(10f)] private float minimumSpacing = 105f;

        [Header("Lower Lane Signal - Traffic Moving Right")]
        [SerializeField] private Image nearRedLight;
        [SerializeField] private Image nearGreenLight;
        [SerializeField] private Image nearYellowLight;

        [Header("Upper Lane Signal - Traffic Moving Left")]
        [SerializeField] private Image farRedLight;
        [SerializeField] private Image farGreenLight;
        [SerializeField] private Image farYellowLight;
        [SerializeField] private float redDuration = 5f;
        [SerializeField] private float greenDuration = 6f;
        [SerializeField] private float yellowDuration = 3f;

        [Header("Crossing")]
        [SerializeField] private float bottomSidewalkY = -405f;
        [SerializeField] private float roadEntryY = -275f;
        [SerializeField] private float centerRefugeY = -90f;
        [SerializeField, Min(0.5f)] private float crossingDuration = 4.6f;

        [Header("Result Modal")]
        [SerializeField] private RectTransform resultPanel;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultMessage;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button levelSelectButton;

        private readonly Dictionary<RectTransform, float> carSpeeds = new Dictionary<RectTransform, float>();
        // Cars too close to stop when their light changes: they finish crossing instead of braking on the zebra.
        private readonly HashSet<RectTransform> committedCars = new HashSet<RectTransform>();
        private RectTransform[] laneBeingCrossed;
        private RectTransform environment;
        private RectTransform backButton;
        private Image crossButton;
        private TMP_Text crossLabel;
        private bool nextStageReady;
        private StageKit kit;
        private ScoreBadge score;
        private RectTransform island;
        private CharacterRig playerRig;
        private CharacterRig friendRig;
        private bool accident;
        private SignQuestionView signQuestion;
        private bool signSolved;
        private TextMeshProUGUI hintText;
        private RectTransform selectedPlayer;
        private RectTransform waitingAnchor;
        private Transform playerGameplayParent;
        private int playerGameplaySiblingIndex;
        private LightColor nearLightState = LightColor.Red;
        private LightColor farLightState = LightColor.Red;
        private int currentSignalPhase;
        private Coroutine lightCycleRoutine;
        private Coroutine nearSpawnerRoutine;
        private Coroutine farSpawnerRoutine;
        private Coroutine crossingRoutine;
        private bool gameplayStarted;
        private bool crossing;
        private bool waitingAtCenter;
        private bool centerInputArmed;
        private bool gameEnded;
        private bool crossingStartedDangerous;
        private float acceptInputAfter;
        private int nextNearCar;
        private int nextFarCar;
        private float startingPhaseRemaining;

        public LightColor NearLight => nearLightState;
        public LightColor FarLight => farLightState;
        public bool BothSignalsRed => nearLightState == LightColor.Red && farLightState == LightColor.Red;
        public bool GameplayStarted => gameplayStarted;
        public bool Crossing => crossing;
        public bool GameEnded => gameEnded;

        private void Awake()
        {
            if (!replaySameCharacter)
            {
                ResetProgress();
            }
            if (eveningChallenge)
            {
                carSpeed += 40f * roundsDone;
            }
            Level1TrafficVehicle.HeadlightsOn = eveningChallenge;

            EnsureSymmetricRoadLayout();
            EnsureWaitingIslandVisual();
            RestyleTrafficSignals();
            EnsureScenery();
            EnsureHud();
            FitEnvironment();
            minimumSpawnInterval = Mathf.Min(minimumSpawnInterval, 1.1f);
            maximumSpawnInterval = Mathf.Min(maximumSpawnInterval, 1.8f);
            SetActive(boyRect, false);
            SetActive(girlRect, false);
            SetActive(resultPanel, false);
            SetActive(characterChoiceOverlay, true);

            RegisterCars(nearLaneCars);
            RegisterCars(farLaneCars);
            ChooseStartingPhase();
            TintForEvening(nearLaneSpawn.parent.parent);
            TintForEvening(island);
        }

        private int Stage => eveningChallenge ? 3 : 1;

        private static void ResetProgress()
        {
            roundsDone = 0;
            pointsBefore = 0;
            accidents = 0;
        }

        private void TintForEvening(Transform root)
        {
            if (!eveningChallenge || root == null)
            {
                return;
            }

            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                image.color *= EveningTint;
            }
        }

        private void Start()
        {
            if (!replaySameCharacter)
            {
                UI.StageIntro.Show(transform, resultMessage.font, resultPanel.GetComponent<Image>().sprite, Stage);
                return;
            }

            replaySameCharacter = false;
            if (PlayerPrefs.GetString(SelectedCharacterKey) == "Girl")
            {
                SelectGirl();
            }
            else
            {
                SelectBoy();
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            FitEnvironment();
        }

        // The canvas is always 1080 units high, so the road art keeps that height and only its width follows the screen.
        private void FitEnvironment()
        {
            if (environment != null)
            {
                SetRect(environment, Vector2.zero, new Vector2(Mathf.Max(1920f, ((RectTransform)transform).rect.width), 1080f));
                if (island != null)
                {
                    island.sizeDelta = new Vector2(environment.sizeDelta.x - 20f, island.sizeDelta.y);
                }
            }
        }

        private void EnsureScenery()
        {
            RectTransform road = nearLaneSpawn != null ? nearLaneSpawn.parent.parent as RectTransform : null;
            if (road == null || island == null)
            {
                return;
            }

            // Painted on the asphalt, just ahead of where the first car stops.
            AddBehindRoad(CharacterRig.AddImage(transform, "NearStopLine", null, new Color(0.94f, 0.94f, 0.92f, 1f)).rectTransform, road, new Vector2(-184f, -200f), new Vector2(12f, 158f)).localRotation = Quaternion.Euler(0f, 0f, -15.5f);
            AddBehindRoad(CharacterRig.AddImage(transform, "FarStopLine", null, new Color(0.94f, 0.94f, 0.92f, 1f)).rectTransform, road, new Vector2(178f, -42f), new Vector2(10f, 42f)).localRotation = Quaternion.Euler(0f, 0f, 15f);
            AddBehindRoad(CharacterRig.AddImage(transform, "WaitingPad", "WaitingPad", Color.white).rectTransform, road, new Vector2(0f, centerRefugeY + 2f), new Vector2(230f, 32f));

            // Island trees stand between the lanes: in front of far cars, behind near cars.
            foreach (float x in new[] { -640f, 640f })
            {
                RectTransform tree = CharacterRig.AddImage(road, "IslandTree", "IslandTree", Color.white).rectTransform;
                SetRect(tree, new Vector2(x, 84f), new Vector2(102f, 134f));
                tree.SetSiblingIndex(nearLaneSpawn.parent.GetSiblingIndex());
            }

            AddPedestrian("NpcBoy", road, -860f, -170f, 62f);
            AddPedestrian("NpcGirl", road, 260f, 860f, 50f);
        }

        private RectTransform AddBehindRoad(RectTransform item, RectTransform road, Vector2 position, Vector2 size)
        {
            SetRect(item, position, size);
            item.SetSiblingIndex(road.GetSiblingIndex());
            TintForEvening(item);
            return item;
        }

        private CharacterRig AddFarCharacter(string art, RectTransform road, float x, CharacterRig.View view)
        {
            RectTransform root = new GameObject(art, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(transform, false);
            AddBehindRoad(root, road, new Vector2(x, StandingY(FarSidewalkFeetY + 4f, 285f, FarPlayerScale, BoyBottomPaddingRatio)), new Vector2(205f, 285f));
            root.localScale = Vector3.one * FarPlayerScale;
            CharacterRig rig = CharacterRig.Create(root, art, view);
            TintForEvening(root);
            return rig;
        }

        private void AddPedestrian(string art, RectTransform road, float from, float to, float speed)
        {
            AddFarCharacter(art, road, Random.Range(from, to), CharacterRig.View.Side).gameObject.AddComponent<Pedestrian>().Configure(from, to, speed);
        }

        private void EnsureHud()
        {
            environment = transform.Find("RoadCrossingEnvironment") as RectTransform;
            Image panel = resultPanel != null ? resultPanel.GetComponent<Image>() : null;
            if (panel == null || resultMessage == null || levelSelectButton == null)
            {
                return;
            }

            Image banner = new GameObject("HintBanner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            banner.transform.SetParent(transform, false);
            banner.sprite = panel.sprite;
            banner.type = Image.Type.Sliced;
            banner.color = new Color(0.02f, 0.11f, 0.27f, 0.92f);
            banner.raycastTarget = false;
            SetRect(banner.rectTransform, new Vector2(0f, 468f), new Vector2(660f, 100f));

            hintText = new GameObject("HintText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            hintText.transform.SetParent(banner.transform, false);
            hintText.font = resultMessage.font;
            hintText.fontSize = 30f;
            hintText.alignment = TextAlignmentOptions.Center;
            hintText.color = Color.white;
            hintText.raycastTarget = false;
            SetRect(hintText.rectTransform, Vector2.zero, new Vector2(620f, 90f));

            Button back = Instantiate(levelSelectButton, transform);
            back.name = "BackButton";
            back.onClick.AddListener(LevelSelect);
            back.GetComponentInChildren<TMP_Text>().text = "BACK";
            backButton = (RectTransform)back.transform;
            backButton.anchorMin = backButton.anchorMax = backButton.pivot = new Vector2(0f, 1f);
            backButton.sizeDelta = new Vector2(180f, 84f);
            backButton.anchoredPosition = new Vector2(28f, -28f);
            back.gameObject.AddComponent<UI.SafeAreaOffset>();

            banner.gameObject.SetActive(false);
            kit = new StageKit(resultMessage.font, panel.sprite, retryButton.image.sprite);
            score = ScoreBadge.Create(transform, kit, pointsBefore);

            // Shows when it is safe. It needs no click handler: a tap anywhere on the street also means "cross".
            Button cross = Instantiate(levelSelectButton, transform);
            cross.name = "CrossButton";
            cross.interactable = false;
            ColorBlock crossColors = cross.colors;
            crossColors.disabledColor = Color.white;
            cross.colors = crossColors;
            crossButton = cross.image;
            crossLabel = cross.GetComponentInChildren<TMP_Text>();
            crossLabel.fontSize = 44f;
            RectTransform crossRect = (RectTransform)cross.transform;
            // Bottom left: the near traffic light stands on the right.
            crossRect.anchorMin = crossRect.anchorMax = crossRect.pivot = Vector2.zero;
            crossRect.sizeDelta = new Vector2(270f, 130f);
            crossRect.anchoredPosition = new Vector2(36f, 36f);
            cross.gameObject.AddComponent<UI.SafeAreaOffset>();
            cross.gameObject.SetActive(false);

            // Keep both popups above the HUD.
            characterChoiceOverlay.SetAsLastSibling();
            resultPanel.SetAsLastSibling();
        }

        private void UpdateHint()
        {
            if (hintText == null)
            {
                return;
            }

            if (crossing)
            {
                hintText.text = "Keep walking.\nStay on the zebra crossing!";
                crossButton.gameObject.SetActive(false);
                return;
            }

            bool red = (waitingAtCenter ? farLightState : nearLightState) == LightColor.Red;
            string lane = waitingAtCenter ? "FAR" : "NEAR";
            crossButton.gameObject.SetActive(true);
            crossButton.color = red ? new Color(0.18f, 0.63f, 0.16f) : new Color(0.55f, 0.6f, 0.67f);
            crossLabel.text = red ? "CROSS" : "WAIT";
            hintText.text = red
                ? $"The {lane} LANE light is <color=#FF6B6B>RED</color>.\nCars stop. Tap to cross!"
                : $"STOP! Watch the {lane} LANE light.\nWait until it is <color=#FF6B6B>RED</color>.";
        }

        private void EnsureSymmetricRoadLayout()
        {
            if (nearLaneSpawn == null || farLaneSpawn == null)
            {
                return;
            }

            RectTransform nearParent = nearLaneSpawn.parent as RectTransform;
            RectTransform road = nearParent != null && nearParent.name == "TrafficViewport"
                ? nearParent
                : nearParent != null ? nearParent.parent as RectTransform : null;
            if (road == null)
            {
                return;
            }

            SetRect(road, new Vector2(0f, -124f), new Vector2(LaneHalfLength * 2f, 352f));
            if (road.GetComponent<RectMask2D>() == null)
            {
                road.gameObject.AddComponent<RectMask2D>();
            }

            RectTransform upperLane = GetOrCreateLane(road, "UpperLeftMovingLane", 120f, 120f);
            RectTransform lowerLane = GetOrCreateLane(road, "LowerRightMovingLane", -56f, 170f);
            MoveLaneToContainer(nearLaneSpawn, nearLaneExit, nearLaneCars, lowerLane);
            MoveLaneToContainer(farLaneSpawn, farLaneExit, farLaneCars, upperLane);
            nearLaneSpawn.anchoredPosition = new Vector2(-LaneHalfLength, 0f);
            nearLaneExit.anchoredPosition = new Vector2(LaneHalfLength, 0f);
            farLaneSpawn.anchoredPosition = new Vector2(LaneHalfLength, 0f);
            farLaneExit.anchoredPosition = new Vector2(-LaneHalfLength, 0f);
        }

        private static RectTransform GetOrCreateLane(RectTransform road, string name, float y, float height)
        {
            Transform existing = road.Find(name);
            RectTransform lane = existing as RectTransform;
            if (lane == null)
            {
                lane = new GameObject(name, typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
                lane.SetParent(road, false);
            }

            SetRect(lane, new Vector2(0f, y), new Vector2(LaneHalfLength * 2f, height));
            if (lane.GetComponent<RectMask2D>() == null)
            {
                lane.gameObject.AddComponent<RectMask2D>();
            }
            return lane;
        }

        private static void MoveLaneToContainer(RectTransform spawn, RectTransform exit, RectTransform[] cars, RectTransform lane)
        {
            MoveToLane(spawn, lane, null);
            MoveToLane(exit, lane, null);
            if (cars == null)
            {
                return;
            }

            Vector2[] nearSizes =
            {
                new Vector2(220f, 112f), new Vector2(285f, 112f), new Vector2(232f, 112f),
                new Vector2(232f, 112f), new Vector2(243f, 112f)
            };
            Vector2[] safeSizes = nearSizes;
            for (int i = 0; i < cars.Length; i++)
            {
                Vector2? size = i < safeSizes.Length ? safeSizes[i] : null;
                MoveToLane(cars[i], lane, size);
            }
        }

        private static void MoveToLane(RectTransform item, RectTransform lane, Vector2? size)
        {
            if (item == null)
            {
                return;
            }

            float x = item.anchoredPosition.x;
            if (item.parent != lane)
            {
                item.SetParent(lane, false);
            }
            item.anchoredPosition = new Vector2(x, 0f);
            if (size.HasValue)
            {
                item.sizeDelta = size.Value;
                BoxCollider2D collider = item.GetComponent<BoxCollider2D>();
                if (collider != null)
                {
                    collider.size = size.Value * new Vector2(0.82f, 0.52f);
                }
            }
        }

        private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void EnsureWaitingIslandVisual()
        {
            Canvas canvas = nearLaneSpawn != null ? nearLaneSpawn.GetComponentInParent<Canvas>() : null;
            if (canvas == null)
            {
                return;
            }

            island = canvas.transform.Find("CenterWaitingIsland") as RectTransform;
            if (island == null)
            {
                Sprite sprite = Resources.Load<Sprite>("Level1/CenterWaitingIsland");
                if (sprite == null)
                {
                    Texture2D texture = Resources.Load<Texture2D>("Level1/CenterWaitingIsland");
                    if (texture != null)
                    {
                        sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                    }
                }

                if (sprite == null)
                {
                    return;
                }

                Image image = new GameObject("CenterWaitingIsland", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(canvas.transform, false);
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                island = image.rectTransform;
            }

            SetRect(island, new Vector2(0f, centerRefugeY), new Vector2(1900f, 54f));
            Image islandImage = island.GetComponent<Image>();
            if (islandImage != null)
            {
                islandImage.preserveAspect = false;
            }

            RectTransform road = nearLaneSpawn.parent != null ? nearLaneSpawn.parent.parent as RectTransform : null;
            if (road != null && island.parent == road.parent)
            {
                island.SetSiblingIndex(road.GetSiblingIndex());
            }

            waitingAnchor = canvas.transform.Find("PlayerWaitingAnchor") as RectTransform;
            if (waitingAnchor == null)
            {
                waitingAnchor = new GameObject("PlayerWaitingAnchor", typeof(RectTransform)).GetComponent<RectTransform>();
                waitingAnchor.SetParent(canvas.transform, false);
            }
            SetRect(waitingAnchor, new Vector2(0f, centerRefugeY), Vector2.one);
            if (road != null)
            {
                waitingAnchor.SetSiblingIndex(Mathf.Min(road.GetSiblingIndex() + 1, waitingAnchor.parent.childCount - 1));
            }
        }

        private void RestyleTrafficSignals()
        {
            RectTransform nearRoot = nearRedLight != null ? nearRedLight.transform.parent.parent as RectTransform : null;
            RectTransform farRoot = farRedLight != null ? farRedLight.transform.parent.parent as RectTransform : null;
            TMP_FontAsset labelFont = resultTitle != null ? resultTitle.font : null;
            StyleTrafficSignal(nearRoot, nearRedLight, nearYellowLight, nearGreenLight, "NEAR LANE", new Vector2(400f, -315f), -104f, labelFont);
            StyleTrafficSignal(farRoot, farRedLight, farYellowLight, farGreenLight, "FAR LANE", new Vector2(-400f, 165f), 172f, labelFont);

            // The far signal stands on the far sidewalk, so passing cars are drawn in front of it.
            Transform road = nearLaneSpawn != null ? nearLaneSpawn.parent.parent : null;
            if (farRoot != null && road != null && farRoot.parent == road.parent && farRoot.GetSiblingIndex() > road.GetSiblingIndex())
            {
                farRoot.SetSiblingIndex(road.GetSiblingIndex());
            }
        }

        private static void StyleTrafficSignal(RectTransform root, Image red, Image yellow, Image green, string label, Vector2 position, float labelY, TMP_FontAsset font)
        {
            if (root == null || red == null || yellow == null || green == null)
            {
                return;
            }

            SetRect(root, position, new Vector2(150f, 320f));

            Image pole = GetOrCreateSignalPart(root, "Pole", new Color(0.15f, 0.17f, 0.18f, 1f));
            Image basePlate = GetOrCreateSignalPart(root, "Base", new Color(0.08f, 0.10f, 0.11f, 1f));
            pole.gameObject.SetActive(true);
            basePlate.gameObject.SetActive(true);
            SetRect(pole.rectTransform, new Vector2(0f, -92f), new Vector2(18f, 100f));
            SetRect(basePlate.rectTransform, new Vector2(0f, -148f), new Vector2(76f, 16f));
            pole.transform.SetAsFirstSibling();
            basePlate.transform.SetAsFirstSibling();

            RectTransform head = red.transform.parent as RectTransform;
            SetRect(head, new Vector2(0f, 42f), new Vector2(98f, 214f));
            SetRect(red.rectTransform, new Vector2(0f, 68f), new Vector2(54f, 54f));
            SetRect(yellow.rectTransform, Vector2.zero, new Vector2(54f, 54f));
            SetRect(green.rectTransform, new Vector2(0f, -68f), new Vector2(54f, 54f));
            StyleSignalLamp(red);
            StyleSignalLamp(yellow);
            StyleSignalLamp(green);

            Image plate = GetOrCreateSignalPart(root, "LabelPlate", new Color(0.02f, 0.11f, 0.27f, 1f));
            plate.sprite = head.GetComponent<Image>().sprite;
            plate.type = Image.Type.Sliced;
            SetRect(plate.rectTransform, new Vector2(0f, labelY), new Vector2(156f, 38f));

            TextMeshProUGUI direction = root.Find("DirectionLabel")?.GetComponent<TextMeshProUGUI>();
            if (direction == null)
            {
                direction = new GameObject("DirectionLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                direction.transform.SetParent(root, false);
            }

            direction.text = label;
            direction.font = font;
            direction.fontSize = 18f;
            direction.fontStyle = FontStyles.Bold;
            direction.alignment = TextAlignmentOptions.Center;
            direction.color = Color.white;
            direction.raycastTarget = false;
            SetRect(direction.rectTransform, new Vector2(0f, labelY), new Vector2(148f, 32f));
            direction.transform.SetAsLastSibling();
        }

        private static void StyleSignalLamp(Image lamp)
        {
            Outline bezel = lamp.GetComponent<Outline>();
            if (bezel == null)
            {
                bezel = lamp.gameObject.AddComponent<Outline>();
            }

            bezel.effectColor = new Color(0.015f, 0.02f, 0.025f, 1f);
            bezel.effectDistance = new Vector2(3f, -3f);
            bezel.useGraphicAlpha = true;
        }

        private static Image GetOrCreateSignalPart(RectTransform root, string name, Color color)
        {
            Image part = root.Find(name)?.GetComponent<Image>();
            if (part == null)
            {
                part = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                part.transform.SetParent(root, false);
            }

            part.color = color;
            part.raycastTarget = false;
            return part;
        }

        private void OnEnable()
        {
            Wire(boyButton, SelectBoy);
            Wire(girlButton, SelectGirl);
            Wire(retryButton, Retry);
            Wire(levelSelectButton, LeaveLevel);
        }

        private void OnDisable()
        {
            UI.PadNavigation.GameplayActive = false;
            Unwire(boyButton, SelectBoy);
            Unwire(girlButton, SelectGirl);
            Unwire(retryButton, Retry);
            Unwire(levelSelectButton, LeaveLevel);
        }

        private void Update()
        {
            if (!gameplayStarted || accident)
            {
                return;
            }

            MoveLane(nearLaneCars, 1f, nearLaneExit, Time.deltaTime);
            MoveLane(farLaneCars, -1f, farLaneExit, Time.deltaTime);

            if (gameEnded)
            {
                return;
            }

            UpdateHint();

            if (crossing && selectedPlayer != null && IsHitByMovingCar())
            {
                Accident();
                return;
            }

            if (waitingAtCenter && !centerInputArmed)
            {
                LockPlayerToWaitingArea();
                if (Time.unscaledTime >= acceptInputAfter && !PointerHeld())
                {
                    centerInputArmed = true;
                }
                return;
            }

            if (waitingAtCenter)
            {
                LockPlayerToWaitingArea();
            }

            if (!crossing && Time.unscaledTime >= acceptInputAfter && ((PointerPressed() && !PointerOverBackButton()) || UI.PadNavigation.CrossPressed))
            {
                if (waitingAtCenter)
                {
                    TryCrossSecondLane();
                }
                else
                {
                    TryCross();
                }
            }
        }

        public void SelectBoy()
        {
            SelectCharacter("Boy", boyRect, girlRect);
        }

        public void SelectGirl()
        {
            SelectCharacter("Girl", girlRect, boyRect);
        }

        private void AskAboutSign(Action onSolved)
        {
            if (signQuestion != null)
            {
                return;
            }

            SetActive(characterChoiceOverlay, false);
            signQuestion = SignQuestionView.Create(transform, kit, new Vector2(0f, -20f));
            signQuestion.Ask(Random.Range(0, SignQuestionView.Signs.Length), $"ROUND {roundsDone + 1} OF {ChallengeRounds}", wrongTries =>
            {
                // A round is worth 100 points: 40 for the sign and 30 for each lane.
                score.Add(Mathf.Max(10, 40 - 15 * wrongTries));
                signSolved = true;
                Destroy(signQuestion.gameObject);
                onSolved();
            });
        }

        private void SelectCharacter(string value, RectTransform player, RectTransform other)
        {
            if (gameplayStarted || player == null || other == null)
            {
                return;
            }

            if (eveningChallenge && !signSolved)
            {
                AskAboutSign(() => SelectCharacter(value, player, other));
                return;
            }

            selectedPlayer = player;
            playerGameplayParent = selectedPlayer.parent;
            playerGameplaySiblingIndex = selectedPlayer.GetSiblingIndex();
            selectedPlayer.anchoredPosition = new Vector2(0f, bottomSidewalkY);
            selectedPlayer.localScale = Vector3.one;
            playerRig = CharacterRig.Create(selectedPlayer, value, CharacterRig.View.Back, CharacterRig.View.Front);
            // The other child waits as a friend across the road.
            TintForEvening(selectedPlayer);
            friendRig = AddFarCharacter(value == "Boy" ? "Girl" : "Boy", nearLaneSpawn.parent.parent as RectTransform, 125f, CharacterRig.View.Front);
            SetActive(selectedPlayer, true);
            SetActive(other, false);
            SetActive(characterChoiceOverlay, false);

            PlayerPrefs.SetString(SelectedCharacterKey, value);
            PlayerPrefs.Save();

            gameplayStarted = true;
            UI.PadNavigation.GameplayActive = true;
            if (hintText != null)
            {
                hintText.transform.parent.gameObject.SetActive(true);
            }
            acceptInputAfter = Time.unscaledTime + 0.3f;
            PrimeLane(nearLaneCars, nearLaneSpawn, 1f);
            PrimeLane(farLaneCars, farLaneSpawn, -1f);
            lightCycleRoutine = StartCoroutine(TrafficLightCycle());
            nearSpawnerRoutine = StartCoroutine(SpawnLane(nearLaneCars, nearLaneSpawn, 1f, 0.1f));
            farSpawnerRoutine = StartCoroutine(SpawnLane(farLaneCars, farLaneSpawn, -1f, 0.9f));
        }

        public void TryCross()
        {
            if (!gameplayStarted || gameEnded || crossing || waitingAtCenter || selectedPlayer == null || Time.unscaledTime < acceptInputAfter)
            {
                return;
            }

            crossingStartedDangerous = nearLightState != LightColor.Red;
            laneBeingCrossed = nearLaneCars;
            crossingRoutine = StartCoroutine(CrossFirstLane());
        }

        private void TryCrossSecondLane()
        {
            if (!waitingAtCenter || !centerInputArmed || crossing || gameEnded || selectedPlayer == null || Time.unscaledTime < acceptInputAfter)
            {
                return;
            }

            if (farLightState != LightColor.Red)
            {
                acceptInputAfter = Time.unscaledTime + 0.3f;
                if (hintText != null)
                {
                    StartCoroutine(PopHint());
                }
                return;
            }

            waitingAtCenter = false;
            centerInputArmed = false;
            DetachPlayerFromWaitingAnchor();
            crossing = true;
            laneBeingCrossed = farLaneCars;
            crossingRoutine = StartCoroutine(CrossSecondLane());
        }

        // Draws the eye to "wait until it is red" after a tap that came too early.
        private IEnumerator PopHint()
        {
            Transform banner = hintText.transform.parent;
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                banner.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t / 0.3f * Mathf.PI));
                yield return null;
            }
            banner.localScale = Vector3.one;
        }

        public void NotifyVehicleCollision(Level1TrafficVehicle vehicle)
        {
            if (gameplayStarted && crossing && !gameEnded && Array.IndexOf(laneBeingCrossed, vehicle.transform as RectTransform) >= 0)
            {
                Accident();
            }
        }

        private void RegisterCars(RectTransform[] laneCars)
        {
            if (laneCars == null)
            {
                return;
            }

            foreach (RectTransform car in laneCars)
            {
                if (car == null)
                {
                    continue;
                }

                carSpeeds[car] = 0f;
                car.gameObject.SetActive(false);
            }
        }

        private void PrimeLane(RectTransform[] laneCars, RectTransform spawn, float direction)
        {
            if (laneCars == null || spawn == null)
            {
                return;
            }

            int count = Mathf.Min(2, laneCars.Length);
            for (int i = 0; i < count; i++)
            {
                RectTransform car = laneCars[i];
                if (car == null)
                {
                    continue;
                }

                float x = spawn.anchoredPosition.x + direction * (500f + i * 400f);
                car.anchoredPosition = new Vector2(x, 0f);
                carSpeeds[car] = 0f;
                car.gameObject.SetActive(true);
            }
        }

        private IEnumerator TrafficLightCycle()
        {
            int phase = currentSignalPhase;
            float duration = startingPhaseRemaining;
            while (!gameEnded)
            {
                ApplySignalPhase(phase);
                yield return new WaitForSeconds(duration);
                phase = (phase + 1) % 6;
                duration = DurationForPhase(phase);
            }
        }

        private void ChooseStartingPhase()
        {
            int last = PlayerPrefs.GetInt(LastStartingLightKey, -1);
            int selected = last >= 0 && last < 6
                ? (last + Random.Range(1, 6)) % 6
                : Random.Range(0, 6);

            currentSignalPhase = selected;
            float fullDuration = DurationForPhase(selected);
            startingPhaseRemaining = Random.Range(fullDuration * 0.45f, fullDuration);
            PlayerPrefs.SetInt(LastStartingLightKey, selected);
            PlayerPrefs.Save();
            ApplySignalPhase(selected);
        }

        private float DurationForPhase(int phase)
        {
            return phase switch
            {
                1 or 4 => greenDuration,
                2 or 5 => yellowDuration,
                _ => redDuration
            };
        }

        private void ApplySignalPhase(int phase)
        {
            currentSignalPhase = phase;
            switch (phase)
            {
                case 1:
                    SetIndependentSignals(LightColor.Green, LightColor.Red);
                    break;
                case 2:
                    SetIndependentSignals(LightColor.Yellow, LightColor.Red);
                    break;
                case 4:
                    SetIndependentSignals(LightColor.Red, LightColor.Green);
                    break;
                case 5:
                    SetIndependentSignals(LightColor.Red, LightColor.Yellow);
                    break;
                default:
                    SetIndependentSignals(LightColor.Red, LightColor.Red);
                    break;
            }
        }

        public void SetLightState(LightColor state)
        {
            SetIndependentSignals(state, state);
        }

        private void SetIndependentSignals(LightColor nearState, LightColor farState)
        {
            nearLightState = nearState;
            farLightState = farState;
            SetSignal(nearRedLight, nearYellowLight, nearGreenLight, nearState);
            SetSignal(farRedLight, farYellowLight, farGreenLight, farState);
        }

        private static void SetSignal(Image red, Image yellow, Image green, LightColor state)
        {
            SetLamp(red, state == LightColor.Red, new Color(1f, 0.08f, 0.08f, 1f));
            SetLamp(green, state == LightColor.Green, new Color(0.05f, 0.9f, 0.26f, 1f));
            SetLamp(yellow, state == LightColor.Yellow, new Color(1f, 0.66f, 0.04f, 1f));
        }

        private IEnumerator SpawnLane(RectTransform[] laneCars, RectTransform spawn, float direction, float initialDelay)
        {
            yield return new WaitForSeconds(initialDelay);
            while (!gameEnded)
            {
                if (CanSpawnAt(laneCars, spawn, direction))
                {
                    RectTransform car = direction > 0f
                        ? NextInactiveCar(laneCars, ref nextNearCar)
                        : NextInactiveCar(laneCars, ref nextFarCar);
                    if (car != null)
                    {
                        car.anchoredPosition = spawn.anchoredPosition;
                        carSpeeds[car] = 0f;
                        car.gameObject.SetActive(true);
                    }
                }

                float minimum = Mathf.Min(minimumSpawnInterval, maximumSpawnInterval);
                float maximum = Mathf.Max(minimumSpawnInterval, maximumSpawnInterval);
                yield return new WaitForSeconds(Random.Range(minimum, maximum));
            }
        }

        private RectTransform NextInactiveCar(RectTransform[] laneCars, ref int cursor)
        {
            if (laneCars == null || laneCars.Length == 0)
            {
                return null;
            }

            for (int offset = 0; offset < laneCars.Length; offset++)
            {
                int index = (cursor + offset) % laneCars.Length;
                RectTransform car = laneCars[index];
                if (car != null && !car.gameObject.activeSelf)
                {
                    cursor = (index + 1) % laneCars.Length;
                    return car;
                }
            }

            return null;
        }

        private bool CanSpawnAt(RectTransform[] laneCars, RectTransform spawn, float direction)
        {
            if (laneCars == null)
            {
                return false;
            }

            foreach (RectTransform car in laneCars)
            {
                if (car == null || !car.gameObject.activeSelf)
                {
                    continue;
                }

                float distanceFromSpawn = (car.anchoredPosition.x - spawn.anchoredPosition.x) * direction;
                float required = car.rect.width + minimumSpacing;
                if (distanceFromSpawn >= 0f && distanceFromSpawn < required)
                {
                    return false;
                }
            }

            return true;
        }

        private void MoveLane(RectTransform[] laneCars, float direction, RectTransform exit, float deltaTime)
        {
            if (laneCars == null || exit == null)
            {
                return;
            }

            foreach (RectTransform car in laneCars)
            {
                if (car == null || !car.gameObject.activeSelf)
                {
                    continue;
                }

                float x = car.anchoredPosition.x;
                float gap = DistanceToStop(car, laneCars, direction);
                // Fastest speed from which the car can still brake to a stop within the gap.
                float targetSpeed = Mathf.Min(carSpeed, Mathf.Sqrt(2f * CarAcceleration * gap));
                float speed = targetSpeed < carSpeeds[car]
                    ? targetSpeed
                    : Mathf.MoveTowards(carSpeeds[car], targetSpeed, deltaTime * CarAcceleration);
                float step = Mathf.Min(speed * deltaTime, gap);
                x += step * direction;
                carSpeeds[car] = speed;
                // Lane containers define the travel line; never allow vertical drift.
                car.anchoredPosition = new Vector2(x, 0f);

                if ((direction > 0f && x >= exit.anchoredPosition.x) || (direction < 0f && x <= exit.anchoredPosition.x))
                {
                    car.gameObject.SetActive(false);
                    carSpeeds[car] = 0f;
                    committedCars.Remove(car);
                }
            }
        }

        /// <summary>Free road ahead of the car: up to the stop line if it must stop, and never into the car in front.</summary>
        private float DistanceToStop(RectTransform car, RectTransform[] laneCars, float direction)
        {
            float x = car.anchoredPosition.x * direction;
            float halfWidth = car.rect.width * 0.5f;
            float toLine = -CrossingHalfWidth - StopBuffer - halfWidth - x;
            float speed = carSpeeds[car];
            LightColor light = direction > 0f ? nearLightState : farLightState;
            // Drivers also wait for a child who started crossing on red, even if the light changes meanwhile.
            bool childOnRoad = crossing && !crossingStartedDangerous && laneBeingCrossed == laneCars;
            bool mayGo = light == LightColor.Green && !childOnRoad;

            if (mayGo && toLine < speed * speed / (2f * CarAcceleration))
            {
                committedCars.Add(car);
            }

            float gap = mayGo || committedCars.Contains(car) ? float.MaxValue : Mathf.Max(0f, toLine);
            foreach (RectTransform other in laneCars)
            {
                if (other == null || other == car || !other.gameObject.activeSelf)
                {
                    continue;
                }

                float ahead = other.anchoredPosition.x * direction - x;
                if (ahead > 0f)
                {
                    // Add the leader's own braking distance, so a moving queue keeps moving.
                    float leaderSpeed = carSpeeds[other];
                    float leaderBraking = leaderSpeed * leaderSpeed / (2f * CarAcceleration);
                    gap = Mathf.Min(gap, Mathf.Max(0f, ahead - other.rect.width * 0.5f - halfWidth - minimumSpacing + leaderBraking));
                }
            }

            return gap;
        }

        private IEnumerator CrossFirstLane()
        {
            crossing = true;
            float centerStandingY = CenterStandingY();
            yield return MovePlayerSegment(selectedPlayer.anchoredPosition.y, centerStandingY, crossingDuration * 0.5f, crossingStartedDangerous, WaitingPlayerScale);
            if (gameEnded)
            {
                yield break;
            }

            selectedPlayer.anchoredPosition = new Vector2(0f, centerStandingY);
            selectedPlayer.localScale = Vector3.one * WaitingPlayerScale;
            AttachPlayerToWaitingAnchor();
            crossing = false;
            waitingAtCenter = true;
            score.Add(eveningChallenge ? 30 : 100);
            centerInputArmed = false;
            crossingRoutine = null;
            acceptInputAfter = Time.unscaledTime + 1f;
        }

        private IEnumerator CrossSecondLane()
        {
            float farStandingY = StandingY(FarSidewalkFeetY, selectedPlayer.rect.height, FarPlayerScale, CharacterBottomPaddingRatio());
            yield return MovePlayerSegment(selectedPlayer.anchoredPosition.y, farStandingY, crossingDuration * 0.5f, false, FarPlayerScale);
            if (!gameEnded)
            {
                selectedPlayer.anchoredPosition = new Vector2(0f, farStandingY);
                CompleteCrossing();
            }
        }

        private float CenterStandingY()
        {
            return StandingY(centerRefugeY + WaitingIslandSurfaceOffset, selectedPlayer.rect.height, WaitingPlayerScale, CharacterBottomPaddingRatio());
        }

        // Center height that puts the visible shoes, not the transparent edge of the picture, at feetY.
        private static float StandingY(float feetY, float height, float scale, float bottomPadding)
        {
            return feetY + height * scale * (0.5f - bottomPadding);
        }

        private float CharacterBottomPaddingRatio()
        {
            return selectedPlayer == girlRect ? GirlBottomPaddingRatio : BoyBottomPaddingRatio;
        }

        private void LockPlayerToWaitingArea()
        {
            if (selectedPlayer == null)
            {
                return;
            }

            if (waitingAnchor != null && selectedPlayer.parent != waitingAnchor)
            {
                AttachPlayerToWaitingAnchor();
            }
            SetRect(waitingAnchor, new Vector2(0f, CenterStandingY()), Vector2.one);
            selectedPlayer.anchoredPosition = Vector2.zero;
            selectedPlayer.localScale = Vector3.one * WaitingPlayerScale;
            selectedPlayer.localRotation = Quaternion.identity;
        }

        private void AttachPlayerToWaitingAnchor()
        {
            if (selectedPlayer == null || waitingAnchor == null)
            {
                return;
            }

            SetRect(waitingAnchor, new Vector2(0f, CenterStandingY()), Vector2.one);
            selectedPlayer.SetParent(waitingAnchor, false);
            selectedPlayer.anchoredPosition = Vector2.zero;
            selectedPlayer.localScale = Vector3.one * WaitingPlayerScale;
            selectedPlayer.localRotation = Quaternion.identity;
        }

        private void DetachPlayerFromWaitingAnchor()
        {
            if (selectedPlayer == null || playerGameplayParent == null || selectedPlayer.parent != waitingAnchor)
            {
                return;
            }

            selectedPlayer.SetParent(playerGameplayParent, true);
            selectedPlayer.SetSiblingIndex(Mathf.Clamp(playerGameplaySiblingIndex, 0, playerGameplayParent.childCount - 1));
            selectedPlayer.localScale = Vector3.one * WaitingPlayerScale;
            selectedPlayer.localRotation = Quaternion.identity;
        }

        private IEnumerator MovePlayerSegment(float startY, float endY, float duration, bool enteredAgainstSignal, float endScale)
        {
            float elapsed = 0f;
            bool dangerFeedbackTriggered = false;
            float startScale = selectedPlayer.localScale.x;

            while (elapsed < duration && !gameEnded)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease in and out, but keep a steady walking pace in between.
                float eased = Mathf.Lerp(t, t * t * (3f - 2f * t), 0.5f);
                float y = Mathf.Lerp(startY, endY, eased);
                float scale = Mathf.Lerp(startScale, endScale, eased);
                selectedPlayer.localScale = Vector3.one * scale;
                selectedPlayer.localRotation = Quaternion.identity;
                selectedPlayer.anchoredPosition = new Vector2(0f, y);

                float playerFootY = y - selectedPlayer.rect.height * Mathf.Abs(selectedPlayer.localScale.y) * 0.5f;
                if (enteredAgainstSignal && !dangerFeedbackTriggered && playerFootY >= roadEntryY)
                {
                    dangerFeedbackTriggered = true;
                    Accident();
                    yield break;
                }

                yield return null;
            }

            if (!gameEnded)
            {
                selectedPlayer.localScale = Vector3.one * endScale;
                selectedPlayer.localRotation = Quaternion.identity;
                selectedPlayer.anchoredPosition = new Vector2(0f, endY);
            }
        }

        private bool IsHitByMovingCar()
        {
            Rect playerRect = WorldRect(selectedPlayer, 0.5f, 0.72f);
            foreach (RectTransform car in laneBeingCrossed)
            {
                if (car == null || !car.gameObject.activeSelf || carSpeeds[car] < 1f)
                {
                    continue;
                }

                if (playerRect.Overlaps(WorldRect(car, 0.86f, 0.58f)))
                {
                    return true;
                }
            }

            return false;
        }

        private static Rect WorldRect(RectTransform target, float widthScale, float heightScale)
        {
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Rect rect = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            Vector2 center = rect.center;
            rect.width *= widthScale;
            rect.height *= heightScale;
            rect.center = center;
            return rect;
        }

        private void Accident()
        {
            if (gameEnded)
            {
                return;
            }

            // The round starts again, so the points earned in it are lost too.
            accidents++;
            pointsBefore = Mathf.Max(0, pointsBefore - 30);
            EndRound("ACCIDENT!", "That was dangerous.\nCheck each lane and cross only when its light is RED.", false);
        }

        private void CompleteCrossing()
        {
            score.Add(eveningChallenge ? 30 : Mathf.Max(50, 200 - 50 * accidents));
            if (eveningChallenge)
            {
                roundsDone++;
                pointsBefore = score.Points;
                if (roundsDone < ChallengeRounds)
                {
                    retryButton.GetComponentInChildren<TMP_Text>().text = "NEXT ROUND";
                    EndRound($"ROUND {roundsDone} DONE!", "Safe crossing! The next round has faster cars.", true);
                    return;
                }

                FinishStage("ROAD SAFETY HERO!", "You cross safely, even in the evening!");
                return;
            }

            FinishStage("GREAT JOB!", "You checked both lights and crossed safely!");
        }

        private void FinishStage(string title, string message)
        {
            bool newBest = StageList.Finish(Stage, score.Points);
            nextStageReady = true;
            levelSelectButton.GetComponentInChildren<TMP_Text>().text = "NEXT STAGE";
            // Make room for the stars between the title and the message.
            resultPanel.sizeDelta += new Vector2(0f, 150f);
            resultMessage.rectTransform.anchoredPosition += new Vector2(0f, -65f);
            ResetProgress();
            EndRound(title, $"<size=130%>{StageKit.ScoreLine(score.Points, newBest, Stage)}</size>\n{message}", true);
        }

        private void EndRound(string title, string message, bool success)
        {
            gameEnded = true;
            accident = !success;
            crossing = false;
            waitingAtCenter = false;
            centerInputArmed = false;
            StopGameplayCoroutines();

            if (resultTitle != null)
            {
                resultTitle.text = title;
                resultTitle.color = success ? new Color(0.05f, 0.64f, 0.26f, 1f) : new Color(0.86f, 0.08f, 0.08f, 1f);
            }

            if (resultMessage != null)
            {
                resultMessage.text = message;
            }

            StartCoroutine(ShowResult(success));
            if (hintText != null)
            {
                hintText.transform.parent.gameObject.SetActive(false);
                crossButton.gameObject.SetActive(false);
            }
            UI.PadNavigation.GameplayActive = false;
        }

        // Lets the child see what happened before the message covers the road.
        private IEnumerator ShowResult(bool success)
        {
            if (success)
            {
                playerRig.Cheer();
                friendRig.Cheer();
                StartCoroutine(Confetti());
            }
            else
            {
                playerRig.Startle();
            }

            yield return new WaitForSeconds(success ? 1.5f : 0.7f);
            resultPanel.SetAsLastSibling();
            SetActive(resultPanel, true);
            if (nextStageReady)
            {
                StageKit.AddStars(this, resultPanel, StageList.StarsFor(score.Points), new Vector2(0f, 95f), 130f);
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
            {
                // Ease out with a small overshoot.
                float u = t - 1f;
                resultPanel.localScale = Vector3.one * (1f + 2.7f * u * u * u + 1.7f * u * u);
                yield return null;
            }
            resultPanel.localScale = Vector3.one;
        }

        private IEnumerator Confetti()
        {
            Color[] colors = { new Color(1f, 0.8f, 0.1f), new Color(0.2f, 0.75f, 0.3f), new Color(0.95f, 0.25f, 0.3f), new Color(0.2f, 0.55f, 0.95f) };
            var pieces = new RectTransform[48];
            var velocities = new Vector2[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = CharacterRig.AddImage(transform, "Confetti", null, colors[i % colors.Length]).rectTransform;
                SetRect(pieces[i], new Vector2(Random.Range(-60f, 60f), 160f), new Vector2(14f, 20f));
                velocities[i] = new Vector2(Random.Range(-480f, 480f), Random.Range(250f, 760f));
            }

            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                for (int i = 0; i < pieces.Length; i++)
                {
                    velocities[i] = new Vector2(velocities[i].x * (1f - Time.deltaTime), Mathf.Max(-420f, velocities[i].y - 900f * Time.deltaTime));
                    pieces[i].anchoredPosition += velocities[i] * Time.deltaTime;
                    pieces[i].localRotation = Quaternion.Euler(0f, 0f, t * 300f + i * 40f);
                }
                yield return null;
            }

            foreach (RectTransform piece in pieces)
            {
                Destroy(piece.gameObject);
            }
        }

        private void StopGameplayCoroutines()
        {
            if (lightCycleRoutine != null) StopCoroutine(lightCycleRoutine);
            if (nearSpawnerRoutine != null) StopCoroutine(nearSpawnerRoutine);
            if (farSpawnerRoutine != null) StopCoroutine(farSpawnerRoutine);
            if (crossingRoutine != null) StopCoroutine(crossingRoutine);
            lightCycleRoutine = null;
            nearSpawnerRoutine = null;
            farSpawnerRoutine = null;
            crossingRoutine = null;
        }

        public void Retry()
        {
            replaySameCharacter = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void LeaveLevel()
        {
            if (nextStageReady)
            {
                StageList.OpenNext(Stage);
            }
            else
            {
                LevelSelect();
            }
        }

        public void LevelSelect()
        {
            SceneManager.LoadScene("LevelSelect");
        }

        private static void SetLamp(Image lamp, bool active, Color activeColor)
        {
            if (lamp != null)
            {
                SignalLamp signal = lamp.GetComponent<SignalLamp>();
                if (signal == null)
                {
                    signal = lamp.gameObject.AddComponent<SignalLamp>();
                }
                signal.SetLit(active, activeColor);
            }
        }

        private bool PointerOverBackButton()
        {
            return backButton != null && RectTransformUtility.RectangleContainsScreenPoint(backButton, Input.mousePosition, GetComponent<Canvas>().worldCamera);
        }

        private static bool PointerPressed()
        {
            return Input.GetMouseButtonDown(0) ||
                   (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
        }

        private static bool PointerHeld()
        {
            return Input.GetMouseButton(0) || Input.touchCount > 0;
        }

        private static void SetActive(RectTransform target, bool active)
        {
            if (target != null)
            {
                target.gameObject.SetActive(active);
            }
        }

        private static void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(action);
                button.onClick.AddListener(action);
            }
        }

        private static void Unwire(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(action);
            }
        }
    }
}
