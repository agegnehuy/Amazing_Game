using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
        private const string Level1CompleteKey = "RoadSafety_Level1Complete";
        private const string LastStartingLightKey = "RoadSafety_Level1LastStartingLight";
        private const float WaitingPlayerScale = 1f;
        // The player's visible shoes must stop at the visual center of the refuge
        // (the point marked by the user), not at its upper edge beside the zebra.
        private const float WaitingIslandSurfaceOffset = 0f;
        // The character PNGs have different transparent gaps below their shoes.
        // These measured ratios let the visible feet land on the waiting island.
        private const float BoyBottomPaddingRatio = 288f / 1536f;
        private const float GirlBottomPaddingRatio = 325f / 1536f;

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
        [SerializeField] private float topSidewalkY = 150f;
        [SerializeField, Min(0.5f)] private float crossingDuration = 2.6f;

        [Header("Result Modal")]
        [SerializeField] private RectTransform resultPanel;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultMessage;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button levelSelectButton;
        [SerializeField] private float accidentResetDelay = 2.2f;

        private readonly Dictionary<RectTransform, float> carSpeeds = new Dictionary<RectTransform, float>();
        private readonly Dictionary<RectTransform, CanvasGroup> carCanvasGroups = new Dictionary<RectTransform, CanvasGroup>();
        private readonly List<RectTransform> allCars = new List<RectTransform>();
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
            EnsureSymmetricRoadLayout();
            EnsureWaitingIslandVisual();
            RestyleTrafficSignals();
            minimumSpawnInterval = Mathf.Min(minimumSpawnInterval, 1.1f);
            maximumSpawnInterval = Mathf.Min(maximumSpawnInterval, 1.8f);
            SetActive(boyRect, false);
            SetActive(girlRect, false);
            SetActive(resultPanel, false);
            SetActive(characterChoiceOverlay, true);

            RegisterCars(nearLaneCars);
            RegisterCars(farLaneCars);
            ChooseStartingPhase();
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

            SetRect(road, new Vector2(0f, -124f), new Vector2(1920f, 352f));
            if (road.GetComponent<RectMask2D>() == null)
            {
                road.gameObject.AddComponent<RectMask2D>();
            }

            RectTransform upperLane = GetOrCreateLane(road, "UpperLeftMovingLane", 120f, 120f);
            RectTransform lowerLane = GetOrCreateLane(road, "LowerRightMovingLane", -56f, 170f);
            MoveLaneToContainer(nearLaneSpawn, nearLaneExit, nearLaneCars, lowerLane);
            MoveLaneToContainer(farLaneSpawn, farLaneExit, farLaneCars, upperLane);
            nearLaneSpawn.anchoredPosition = new Vector2(-820f, 0f);
            nearLaneExit.anchoredPosition = new Vector2(1120f, 0f);
            farLaneSpawn.anchoredPosition = new Vector2(820f, 0f);
            farLaneExit.anchoredPosition = new Vector2(-1120f, 0f);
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

            SetRect(lane, new Vector2(0f, y), new Vector2(1920f, height));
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

            RectTransform island = canvas.transform.Find("CenterWaitingIsland") as RectTransform;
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

            SetRect(island, new Vector2(0f, centerRefugeY), new Vector2(1900f, 130f));
            island.pivot = new Vector2(0.5f, 0.22f);
            island.anchoredPosition = new Vector2(0f, centerRefugeY);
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
            StyleTrafficSignal(nearRoot, nearRedLight, nearYellowLight, nearGreenLight, "RIGHT LANE", new Vector2(-400f, -315f), labelFont);
            StyleTrafficSignal(farRoot, farRedLight, farYellowLight, farGreenLight, "LEFT LANE", new Vector2(400f, 155f), labelFont);
        }

        private static void StyleTrafficSignal(RectTransform root, Image red, Image yellow, Image green, string label, Vector2 position, TMP_FontAsset font)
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
            SetRect(direction.rectTransform, new Vector2(0f, -104f), new Vector2(148f, 32f));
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
            Wire(levelSelectButton, LevelSelect);
        }

        private void OnDisable()
        {
            Unwire(boyButton, SelectBoy);
            Unwire(girlButton, SelectGirl);
            Unwire(retryButton, Retry);
            Unwire(levelSelectButton, LevelSelect);
        }

        private void Update()
        {
            if (!gameplayStarted || gameEnded)
            {
                return;
            }

            MoveLane(nearLaneCars, 1f, nearLaneExit, Time.deltaTime);
            MoveLane(farLaneCars, -1f, farLaneExit, Time.deltaTime);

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

            if (!crossing && Time.unscaledTime >= acceptInputAfter && PointerPressed())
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

        private void SelectCharacter(string value, RectTransform player, RectTransform other)
        {
            if (gameplayStarted || player == null || other == null)
            {
                return;
            }

            selectedPlayer = player;
            playerGameplayParent = selectedPlayer.parent;
            playerGameplaySiblingIndex = selectedPlayer.GetSiblingIndex();
            selectedPlayer.anchoredPosition = new Vector2(0f, bottomSidewalkY);
            selectedPlayer.localScale = Vector3.one;
            SetActive(selectedPlayer, true);
            SetActive(other, false);
            SetActive(characterChoiceOverlay, false);

            PlayerPrefs.SetString(SelectedCharacterKey, value);
            PlayerPrefs.Save();

            gameplayStarted = true;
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
                return;
            }

            waitingAtCenter = false;
            centerInputArmed = false;
            DetachPlayerFromWaitingAnchor();
            crossing = true;
            crossingRoutine = StartCoroutine(CrossSecondLane());
        }

        public void NotifyVehicleCollision()
        {
            if (gameplayStarted && crossing && !gameEnded)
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

                allCars.Add(car);
                carSpeeds[car] = 0f;
                CanvasGroup canvasGroup = car.GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = car.gameObject.AddComponent<CanvasGroup>();
                }
                canvasGroup.alpha = 0f;
                carCanvasGroups[car] = canvasGroup;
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

                float x = spawn.anchoredPosition.x + direction * (220f + i * 430f);
                car.anchoredPosition = new Vector2(x, 0f);
                carSpeeds[car] = 0f;
                car.gameObject.SetActive(true);
                UpdateCarEntryVisibility(car, direction, x);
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
            if (nearState == LightColor.Red)
            {
                ClearCarsFromZebra(nearLaneCars, 1f);
            }
            if (farState == LightColor.Red)
            {
                ClearCarsFromZebra(farLaneCars, -1f);
            }
        }

        private void ClearCarsFromZebra(RectTransform[] laneCars, float direction)
        {
            if (laneCars == null)
            {
                return;
            }

            const float crossingHalfWidth = 125f;
            const float clearance = 42f;
            foreach (RectTransform car in laneCars)
            {
                if (car == null || !car.gameObject.activeSelf)
                {
                    continue;
                }

                float halfWidth = car.rect.width * 0.5f;
                float left = car.anchoredPosition.x - halfWidth;
                float right = car.anchoredPosition.x + halfWidth;
                if (right <= -crossingHalfWidth || left >= crossingHalfWidth)
                {
                    continue;
                }

                bool passedCrossingCenter = car.anchoredPosition.x * direction >= 0f;
                float clearedX = (passedCrossingCenter ? direction : -direction) *
                                 (crossingHalfWidth + clearance + halfWidth);
                car.anchoredPosition = new Vector2(clearedX, 0f);
                carSpeeds[car] = passedCrossingCenter ? carSpeed : 0f;
            }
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
                        if (carCanvasGroups.TryGetValue(car, out CanvasGroup canvasGroup))
                        {
                            canvasGroup.alpha = 0f;
                        }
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
                float targetSpeed = DetermineTargetSpeed(car, laneCars, direction);
                float speed = Mathf.MoveTowards(carSpeeds[car], targetSpeed, deltaTime * 360f);
                x += speed * direction * deltaTime;
                carSpeeds[car] = speed;
                // Lane containers define the travel line; never allow vertical drift.
                car.anchoredPosition = new Vector2(x, 0f);
                UpdateCarEntryVisibility(car, direction, x);

                if ((direction > 0f && x >= exit.anchoredPosition.x) || (direction < 0f && x <= exit.anchoredPosition.x))
                {
                    car.gameObject.SetActive(false);
                    carSpeeds[car] = 0f;
                }
            }
        }

        private void UpdateCarEntryVisibility(RectTransform car, float direction, float x)
        {
            if (!carCanvasGroups.TryGetValue(car, out CanvasGroup canvasGroup))
            {
                return;
            }

            canvasGroup.alpha = direction > 0f
                ? Mathf.InverseLerp(-650f, -500f, x)
                : Mathf.InverseLerp(650f, 500f, x);
        }

        private float DetermineTargetSpeed(RectTransform car, RectTransform[] laneCars, float direction)
        {
            const float crossingHalfWidth = 125f;
            const float stopBuffer = 42f;
            const float brakingDistance = 230f;
            float halfWidth = car.rect.width * 0.5f;
            float x = car.anchoredPosition.x;
            float baseStopX = direction > 0f
                ? -crossingHalfWidth - stopBuffer - halfWidth
                : crossingHalfWidth + stopBuffer + halfWidth;
            float desiredStopX = QueueStopPosition(car, laneCars, direction, baseStopX);
            bool alreadyClearing = direction > 0f
                ? x - halfWidth > crossingHalfWidth
                : x + halfWidth < -crossingHalfWidth;
            LightColor laneLight = direction > 0f ? nearLightState : farLightState;

            if (laneLight == LightColor.Green || alreadyClearing)
            {
                return carSpeed;
            }

            float remaining = (desiredStopX - x) * direction;
            if (laneLight == LightColor.Yellow)
            {
                bool closeToCrossing = remaining < brakingDistance * 0.7f;
                return closeToCrossing ? carSpeed : carSpeed * 0.42f;
            }

            if (remaining <= 0f)
            {
                car.anchoredPosition = new Vector2(desiredStopX, car.anchoredPosition.y);
                return 0f;
            }

            return remaining < brakingDistance
                ? carSpeed * Mathf.Clamp01(remaining / brakingDistance)
                : carSpeed;
        }

        private float QueueStopPosition(RectTransform car, RectTransform[] laneCars, float direction, float baseStopX)
        {
            float stopX = baseStopX;
            float x = car.anchoredPosition.x;
            float halfWidth = car.rect.width * 0.5f;

            foreach (RectTransform other in laneCars)
            {
                if (other == null || other == car || !other.gameObject.activeSelf)
                {
                    continue;
                }

                float signedAhead = (other.anchoredPosition.x - x) * direction;
                if (signedAhead <= 0f)
                {
                    continue;
                }

                float queued = other.anchoredPosition.x - direction * (other.rect.width * 0.5f + halfWidth + minimumSpacing);
                stopX = direction > 0f ? Mathf.Min(stopX, queued) : Mathf.Max(stopX, queued);
            }

            return stopX;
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
            centerInputArmed = false;
            crossingRoutine = null;
            acceptInputAfter = Time.unscaledTime + 1f;
        }

        private IEnumerator CrossSecondLane()
        {
            yield return MovePlayerSegment(selectedPlayer.anchoredPosition.y, topSidewalkY, crossingDuration * 0.5f, false, 1f);
            if (!gameEnded)
            {
                selectedPlayer.anchoredPosition = new Vector2(0f, topSidewalkY);
                CompleteCrossing();
            }
        }

        private float CenterStandingY()
        {
            float halfHeight = selectedPlayer.rect.height * WaitingPlayerScale * 0.5f;
            float transparentPadding = selectedPlayer.rect.height * WaitingPlayerScale * CharacterBottomPaddingRatio();
            return centerRefugeY + WaitingIslandSurfaceOffset + halfHeight - transparentPadding;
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
            selectedPlayer.localScale = Vector3.one;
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
            selectedPlayer.localScale = Vector3.one;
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
            selectedPlayer.localScale = Vector3.one;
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
                float eased = t * t * (3f - 2f * t);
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
            foreach (RectTransform car in allCars)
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

            EndRound("ACCIDENT!", "That was dangerous.\nCheck each lane and cross only when its light is RED.", false);
            StartCoroutine(RestartAfterAccident());
        }

        private IEnumerator RestartAfterAccident()
        {
            yield return new WaitForSecondsRealtime(accidentResetDelay);
            Retry();
        }

        private void CompleteCrossing()
        {
            PlayerPrefs.SetInt(Level1CompleteKey, 1);
            PlayerPrefs.Save();
            EndRound("GREAT JOB!", "You stopped in the middle, checked the second light, and crossed safely!", true);
        }

        private void EndRound(string title, string message, bool success)
        {
            gameEnded = true;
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

            SetActive(resultPanel, true);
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
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void LevelSelect()
        {
            SceneManager.LoadScene("LevelSelect");
        }

        private static void SetLamp(Image lamp, bool active, Color activeColor)
        {
            if (lamp != null)
            {
                Color unlitHousing = new Color(0.025f, 0.03f, 0.035f, 1f);
                lamp.color = active ? activeColor : Color.Lerp(unlitHousing, activeColor, 0.18f);
            }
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
