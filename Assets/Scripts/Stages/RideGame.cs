using System.Collections.Generic;
using RoadSafetyLearningGame.Level1;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>Stage 11: ride a scooter on the path, collect stars and steer around cones and puddles.</summary>
    public sealed class RideGame : StageGame
    {
        private const int Waves = 24;
        private const int StarWaves = 12;
        private const float LaneHeight = 150f;
        private const float PathY = -260f;
        private const float RiderX = -430f;
        private const float RiderScale = 0.85f;

        private sealed class Thing
        {
            public RectTransform Rect;
            public int Lane;
            public bool Star;
            public bool Touched;
        }

        private readonly List<Thing> things = new List<Thing>();
        private readonly List<RectTransform> scenery = new List<RectTransform>();
        private readonly bool[] starWaves = new bool[Waves];
        private readonly RectTransform[] cars = new RectTransform[3];
        private RectTransform rider;
        private int lane = 1;
        private int wave;
        private float untilWave = 0.6f;
        private float wobble;
        private bool steerReady = true;
        private int stars;

        /// <summary>The lane to be in now, 0 at the top: a star if there is one, or any free lane.</summary>
        public int BestLane
        {
            get
            {
                Thing star = null, danger = null;
                foreach (Thing thing in things)
                {
                    float ahead = thing.Rect.anchoredPosition.x - RiderX;
                    if (thing.Touched || ahead < -110f || ahead > 620f)
                    {
                        continue;
                    }
                    if (thing.Star && star == null) star = thing;
                    if (!thing.Star && thing.Lane == lane) danger = thing;
                }
                if (star != null) return star.Lane;
                if (danger == null) return lane;
                for (int i = 0; i < 3; i++)
                {
                    if (!things.Exists(thing => !thing.Star && thing.Lane == i && Mathf.Abs(thing.Rect.anchoredPosition.x - danger.Rect.anchoredPosition.x) < 50f)) return i;
                }
                return lane;
            }
        }

        public int Lane => lane;

        protected override void Build()
        {
            for (int i = 0; i < StarWaves; i++)
            {
                starWaves[i] = true;
            }
            Shuffle(starWaves);

            // Wide strips: grass, the road with cars, grass, and the path of three lanes.
            StageKit.NewImage(Canvas, "Grass", null, new Color(0.45f, 0.75f, 0.36f), new Vector2(0f, -300f), new Vector2(4000f, 860f));
            StageKit.NewImage(Canvas, "Road", null, new Color(0.31f, 0.33f, 0.38f), new Vector2(0f, 60f), new Vector2(4000f, 130f));
            StageKit.NewImage(Canvas, "Path", null, new Color(0.95f, 0.87f, 0.69f), new Vector2(0f, PathY), new Vector2(4000f, LaneHeight * 3f));
            for (int i = 0; i < 6; i++)
            {
                scenery.Add(StageKit.NewImage(Canvas, "Tree", Resources.Load<Sprite>("Items/Tree"), Color.white, new Vector2(-1600f + i * 600f + 90f * (i % 2), 224f), new Vector2(180f, 207f)).rectTransform);
            }
            for (int i = 0; i < 9; i++)
            {
                scenery.Add(StageKit.NewImage(Canvas, "RoadLine", null, new Color(1f, 0.92f, 0.6f), new Vector2(-1600f + i * 400f, 55f), new Vector2(120f, 9f)).rectTransform);
                scenery.Add(StageKit.NewImage(Canvas, "LaneLine", null, new Color(1f, 1f, 1f, 0.75f), new Vector2(-1600f + i * 400f, PathY + LaneHeight * 0.5f), new Vector2(150f, 8f)).rectTransform);
                scenery.Add(StageKit.NewImage(Canvas, "LaneLine", null, new Color(1f, 1f, 1f, 0.75f), new Vector2(-1600f + i * 400f, PathY - LaneHeight * 0.5f), new Vector2(150f, 8f)).rectTransform);
            }
            for (int i = 0; i < cars.Length; i++)
            {
                Sprite art = Resources.Load<Sprite>("Items/SideCar" + (i + 1));
                cars[i] = StageKit.NewImage(Canvas, "Car", art, Color.white, new Vector2(-1500f + i * 1000f, 100f), new Vector2(230f, 230f * art.rect.height / art.rect.width)).rectTransform;
            }

            rider = new GameObject("Rider", typeof(RectTransform)).GetComponent<RectTransform>();
            rider.SetParent(Canvas, false);
            rider.sizeDelta = new Vector2(205f, 285f);
            rider.anchoredPosition = new Vector2(RiderX, LaneY(lane) + 70f);
            CharacterRig rig = CharacterRig.Create(new GameObject("Child", typeof(RectTransform)).GetComponent<RectTransform>().Under(rider, new Vector2(205f, 285f), new Vector3(-RiderScale, RiderScale, 1f)), ChildArt, CharacterRig.View.Side);
            rig.StandStill = true;
            StageKit.NewImage(rider, "Scooter", Resources.Load<Sprite>("Items/Scooter"), Color.white, new Vector2(24f, -13f), new Vector2(190f, 190f));
            StageKit.NewImage(rider, "Helmet", Resources.Load<Sprite>("Items/HelmetWorn"), Color.white, new Vector2(2f, 100f), new Vector2(104f, 54f));

            Say("Ride on the path! Catch the stars and go around the cones.");
            UI.PadNavigation.GameplayActive = true;
        }

        // Lane 0 is the top one.
        private static float LaneY(int index) => PathY + (1 - index) * LaneHeight - 30f;

        private void Update()
        {
            if (!Playing)
            {
                return;
            }

            float speed = 430f + 8f * wave;
            Steer();
            foreach (RectTransform item in scenery)
            {
                float x = item.anchoredPosition.x - speed * Time.deltaTime;
                item.anchoredPosition = new Vector2(x < -1800f ? x + 3600f : x, item.anchoredPosition.y);
            }
            foreach (RectTransform car in cars)
            {
                float x = car.anchoredPosition.x + 190f * Time.deltaTime;
                car.anchoredPosition = new Vector2(x > 1500f ? x - 3000f : x, car.anchoredPosition.y);
            }

            untilWave -= Time.deltaTime;
            if (untilWave <= 0f && wave < Waves)
            {
                SpawnWave();
                untilWave = Mathf.Lerp(1.7f, 1.25f, wave / (float)Waves);
            }

            for (int i = things.Count - 1; i >= 0; i--)
            {
                Thing thing = things[i];
                thing.Rect.anchoredPosition += Vector2.left * (speed * Time.deltaTime);
                float ahead = thing.Rect.anchoredPosition.x - RiderX;
                if (!thing.Touched && Mathf.Abs(ahead) < 85f && thing.Lane == lane && Mathf.Abs(rider.anchoredPosition.y - 70f - LaneY(lane)) < 70f)
                {
                    thing.Touched = true;
                    Touch(thing);
                }
                if (thing.Rect == null || thing.Rect.anchoredPosition.x < -1700f)
                {
                    if (thing.Rect != null)
                    {
                        Destroy(thing.Rect.gameObject);
                    }
                    things.RemoveAt(i);
                }
            }

            if (wave == Waves && !things.Exists(thing => thing.Rect.anchoredPosition.x > RiderX - 200f))
            {
                Finish($"A safe ride with {stars} of {StarWaves} stars!");
            }
        }

        private void Steer()
        {
            int turn = 0;
            Vector2 held = UI.PadNavigation.HeldDirection;
            if (held != Vector2.zero)
            {
                turn = Mathf.Abs(held.y) > 0.4f ? (held.y > 0f ? -1 : 1) : 0;
            }
            else if (TryGetPointer(Canvas, out Vector2 point))
            {
                // Hold a lane to ride there. It moves one lane at a time.
                int wanted = Mathf.Clamp(Mathf.FloorToInt((PathY + LaneHeight * 1.5f - point.y) / LaneHeight), 0, 2);
                turn = wanted.CompareTo(lane);
                steerReady |= Mathf.Abs(rider.anchoredPosition.y - 70f - LaneY(lane)) < 5f;
            }

            if (turn == 0)
            {
                steerReady = true;
            }
            else if (steerReady)
            {
                lane = Mathf.Clamp(lane + turn, 0, 2);
                steerReady = false;
            }

            float y = Mathf.MoveTowards(rider.anchoredPosition.y, LaneY(lane) + 70f, 720f * Time.deltaTime);
            float tilt = (LaneY(lane) + 70f - y) * 0.08f;
            wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime);
            rider.anchoredPosition = new Vector2(RiderX, y);
            rider.localRotation = Quaternion.Euler(0f, 0f, tilt + Mathf.Sin(Time.time * 32f) * 9f * wobble);
        }

        private void SpawnWave()
        {
            int free = Random.Range(0, 3);
            int blocked = wave < 4 ? 1 : Random.Range(1, 3);
            for (int i = 0; i < blocked; i++)
            {
                Spawn((free + 1 + i) % 3, Random.value < 0.5f ? "Items/Cone" : "Items/Puddle", false);
            }
            if (starWaves[wave])
            {
                Spawn(free, "Signs/Star", true);
            }
            // The rider and near lanes stay in front of what is behind them.
            rider.SetAsLastSibling();
            wave++;
        }

        private void Spawn(int index, string sprite, bool star)
        {
            // Outside the widest screens.
            Image image = StageKit.NewImage(Canvas, star ? "Star" : "Obstacle", Resources.Load<Sprite>(sprite), star ? StageKit.Gold : Color.white, new Vector2(1500f, LaneY(index) + 20f), Vector2.one * (star ? 100f : 125f));
            things.Add(new Thing { Rect = image.rectTransform, Lane = index, Star = star });
        }

        private void Touch(Thing thing)
        {
            if (thing.Star)
            {
                stars++;
                Score.Add(StageList.MaxPoints / StarWaves);
                Destroy(thing.Rect.gameObject);
                thing.Rect = null;
                return;
            }

            wobble = 0.7f;
            Score.Add(-15);
            Say("Careful! Look ahead and steer around it.");
        }
    }
}
