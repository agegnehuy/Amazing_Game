using System.Collections.Generic;
using RoadSafetyLearningGame.Level1;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>
    /// Stage 12: the child runs the traffic light. Stop the cars so that children can cross, then let the cars
    /// go again, but never while somebody is still on the zebra crossing.
    /// </summary>
    public sealed class HelperGame : StageGame
    {
        private const int Goal = 10;
        private const float RoadY = -150f;
        private const float StopX = -170f;
        private const float CarWidth = 270f;
        private const float CarSpeed = 420f;
        private const float WaitY = -345f;
        private const float FarY = 45f;
        private const float WalkSpeed = 150f;
        private const float YellowTime = 1.1f;
        private const float Patience = 9f;

        private enum Light
        {
            Green,
            Yellow,
            Red
        }

        private readonly List<RectTransform> cars = new List<RectTransform>();
        private readonly List<RectTransform> waiting = new List<RectTransform>();
        private readonly List<RectTransform> crossing = new List<RectTransform>();
        private readonly Image[] lamps = new Image[3];
        private Light state = Light.Green;
        private float stateTime;
        private float nextChild;
        private float nextCar;
        private float nextStart;
        private bool warned;
        private int childrenCame;
        private int childrenDone;
        private int carsDone;
        private TMP_Text count;
        private Button button;

        public bool CarsStopped => state == Light.Red;
        public int Waiting => waiting.Count;
        public bool ZebraEmpty => crossing.Count == 0;

        protected override void Build()
        {
            StageKit.NewImage(Canvas, "Sidewalk", null, new Color(0.88f, 0.8f, 0.7f), new Vector2(0f, -300f), new Vector2(4000f, 900f));
            StageKit.NewImage(Canvas, "Road", null, new Color(0.29f, 0.31f, 0.36f), new Vector2(0f, RoadY), new Vector2(4000f, 250f));
            foreach (float edge in new[] { -128f, 128f })
            {
                StageKit.NewImage(Canvas, "Curb", null, new Color(0.7f, 0.68f, 0.66f), new Vector2(0f, RoadY + edge), new Vector2(4000f, 14f));
            }
            for (int i = 0; i < 6; i++)
            {
                StageKit.NewImage(Canvas, "Stripe", null, Color.white, new Vector2(0f, RoadY + (i - 2.5f) * 41f), new Vector2(230f, 22f));
            }
            StageKit.NewImage(Canvas, "StopLine", null, Color.white, new Vector2(StopX + 22f, RoadY), new Vector2(12f, 240f));

            foreach (float x in new[] { -860f, -560f, 330f, 610f, 880f })
            {
                StageKit.NewImage(Canvas, "Tree", Resources.Load<Sprite>("Items/Tree"), Color.white, new Vector2(x, 150f), new Vector2(200f, 230f));
            }
            Image box = Kit.NewPanel(Canvas, "Light", new Color(0.1f, 0.12f, 0.16f), new Vector2(-215f, 115f), new Vector2(92f, 240f));
            for (int i = 0; i < 3; i++)
            {
                lamps[i] = StageKit.NewImage(box.transform, "Lamp", Resources.Load<Sprite>("LevelPictures/Disc"), Color.white, new Vector2(0f, (1 - i) * 72f), new Vector2(62f, 62f));
            }

            button = Kit.NewButton(Canvas, "LightButton", "STOP CARS", StageKit.Red, new Vector2(430f, -430f), new Vector2(460f, 150f), Toggle);
            button.GetComponentInChildren<TMP_Text>().fontSize = 46f;
            Image plate = Kit.NewPanel(Canvas, "Count", new Color(0.02f, 0.11f, 0.27f, 0.92f), new Vector2(-430f, -430f), new Vector2(460f, 110f));
            count = Kit.NewText(plate.transform, 32f, Color.white, Vector2.zero, new Vector2(430f, 100f));

            for (int i = 0; i < 3; i++)
            {
                AddCar(-200f - i * 420f);
            }
            AddChild();
            ShowState();
            Say("Children want to cross. Stop the cars for them!");
            UI.PadNavigation.GameplayActive = true;
        }

        public void Toggle()
        {
            if (!Playing || state == Light.Yellow)
            {
                return;
            }

            if (state == Light.Red && crossing.Count > 0)
            {
                Score.Add(-10);
                Say("Wait! Somebody is still on the zebra crossing.");
                return;
            }

            SetState(state == Light.Green ? Light.Yellow : Light.Green);
            Say(state == Light.Green ? "Cars may go. Watch who is waiting." : "Yellow: the cars slow down.");
        }

        private void SetState(Light value)
        {
            state = value;
            stateTime = 0f;
            warned = false;
            ShowState();
        }

        private void ShowState()
        {
            lamps[0].color = state == Light.Red ? new Color(1f, 0.2f, 0.18f) : new Color(0.32f, 0.1f, 0.1f);
            lamps[1].color = state == Light.Yellow ? new Color(1f, 0.8f, 0.15f) : new Color(0.32f, 0.27f, 0.08f);
            lamps[2].color = state == Light.Green ? new Color(0.25f, 0.9f, 0.35f) : new Color(0.08f, 0.28f, 0.12f);
            button.image.color = state == Light.Green ? StageKit.Red : state == Light.Red ? StageKit.Green : new Color(0.55f, 0.6f, 0.67f);
            button.GetComponentInChildren<TMP_Text>().text = state == Light.Green ? "STOP CARS" : state == Light.Red ? "CARS GO" : "WAIT";
        }

        private void Update()
        {
            if (!Playing)
            {
                return;
            }

            if (UI.PadNavigation.CrossPressed)
            {
                Toggle();
            }
            stateTime += Time.deltaTime;
            if (state == Light.Yellow && stateTime >= YellowTime)
            {
                SetState(Light.Red);
                Say("Red! The cars stop and the children cross.");
            }

            DriveCars();
            MoveChildren();
            CheckPatience();
            count.text = $"Children {childrenDone} of {Goal}\nCars {Mathf.Min(carsDone, Goal)} of {Goal}";
            if (childrenDone >= Goal && carsDone >= Goal)
            {
                Finish("Everybody got across safely. Thank you, helper!");
            }
        }

        private void AddCar(float x)
        {
            Sprite art = Resources.Load<Sprite>("Items/SideCar" + Random.Range(1, 5));
            RectTransform car = StageKit.NewImage(Canvas, "Car", art, Color.white, new Vector2(x, RoadY + 12f), new Vector2(CarWidth, CarWidth * art.rect.height / art.rect.width)).rectTransform;
            // Behind the children and the buttons.
            car.SetSiblingIndex(lamps[0].transform.parent.GetSiblingIndex());
            cars.Add(car);
        }

        private void DriveCars()
        {
            nextCar -= Time.deltaTime;
            float last = float.MaxValue;
            foreach (RectTransform car in cars)
            {
                last = Mathf.Min(last, car.anchoredPosition.x);
            }
            if (nextCar <= 0f && last > -1500f)
            {
                AddCar(Mathf.Min(-1500f, last - CarWidth - 60f));
                nextCar = Random.Range(1.6f, 2.6f);
            }

            for (int i = cars.Count - 1; i >= 0; i--)
            {
                float x = cars[i].anchoredPosition.x;
                float room = float.MaxValue;
                float front = x + CarWidth * 0.5f;
                if (state != Light.Green && front <= StopX + 1f)
                {
                    room = StopX - front;
                }
                foreach (RectTransform other in cars)
                {
                    if (other != cars[i] && other.anchoredPosition.x > x)
                    {
                        room = Mathf.Min(room, other.anchoredPosition.x - x - CarWidth - 24f);
                    }
                }
                float moved = x + Mathf.Min(CarSpeed, Mathf.Max(0f, room) * 4f) * Time.deltaTime;
                cars[i].anchoredPosition = new Vector2(moved, cars[i].anchoredPosition.y);
                if (x < 300f && moved >= 300f)
                {
                    carsDone++;
                    if (carsDone <= Goal)
                    {
                        Score.Add(10);
                    }
                }
                if (moved > 1500f)
                {
                    Destroy(cars[i].gameObject);
                    cars.RemoveAt(i);
                }
            }
        }

        private bool ZebraFreeOfCars => cars.TrueForAll(car => Mathf.Abs(car.anchoredPosition.x) > 130f + CarWidth * 0.5f);

        private void AddChild()
        {
            RectTransform child = new GameObject("Child", typeof(RectTransform)).GetComponent<RectTransform>();
            child.Under(Canvas, new Vector2(205f, 285f), Vector3.one * 0.72f);
            child.anchoredPosition = new Vector2(0f, WaitY - 160f);
            CharacterRig.Create(child, childrenCame % 2 == 0 ? "Boy" : "Girl", CharacterRig.View.Back);
            waiting.Add(child);
            childrenCame++;
        }

        private void MoveChildren()
        {
            nextChild -= Time.deltaTime;
            if (nextChild <= 0f && childrenCame < Goal && waiting.Count < 4)
            {
                AddChild();
                nextChild = Random.Range(2.2f, 3.6f);
            }

            for (int i = 0; i < waiting.Count; i++)
            {
                // Side by side at the edge of the zebra.
                Vector2 spot = new Vector2((i - 1.5f) * 78f, WaitY);
                waiting[i].anchoredPosition = Vector2.MoveTowards(waiting[i].anchoredPosition, spot, WalkSpeed * Time.deltaTime);
            }

            nextStart -= Time.deltaTime;
            if (state == Light.Red && nextStart <= 0f && waiting.Count > 0 && waiting[0].anchoredPosition.y > WaitY - 5f && ZebraFreeOfCars)
            {
                crossing.Add(waiting[0]);
                waiting.RemoveAt(0);
                nextStart = 0.5f;
            }

            for (int i = crossing.Count - 1; i >= 0; i--)
            {
                RectTransform child = crossing[i];
                child.anchoredPosition += Vector2.up * (WalkSpeed * 1.15f * Time.deltaTime);
                child.localScale = Vector3.one * Mathf.Lerp(0.72f, 0.6f, Mathf.InverseLerp(WaitY, FarY, child.anchoredPosition.y));
                if (child.anchoredPosition.y >= FarY)
                {
                    crossing.RemoveAt(i);
                    childrenDone++;
                    Score.Add(20);
                    Destroy(child.gameObject, 0.6f);
                }
            }
        }

        // Waiting too long costs a few points once for each light.
        private void CheckPatience()
        {
            if (warned || stateTime < Patience)
            {
                return;
            }

            bool childrenWait = state == Light.Green && waiting.Count > 0 && childrenDone + crossing.Count < Goal;
            bool carsWait = state == Light.Red && crossing.Count == 0;
            if (childrenWait || carsWait)
            {
                warned = true;
                Score.Add(-5);
                Say(childrenWait ? "The children have waited a long time. Stop the cars!" : "The zebra is empty. Let the cars go!");
            }
        }
    }
}
