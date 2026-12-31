using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>All stages in order, which of them are open, and the best score of each.</summary>
    public static class StageList
    {
        public const int MaxPoints = 300;
        private const string GamesScene = "StageGames";

        public static readonly (string title, string scene)[] All =
        {
            ("TRAFFIC LIGHT CROSSING", "Level1_TrafficLight"),
            ("TRAFFIC SIGN PUZZLE", "Level2_TrafficSigns"),
            ("SAFE ROAD CHALLENGE", "Level3_SafeRoadChallenge"),
            ("WALK TO SCHOOL MAZE", GamesScene),
            ("SIGN MEMORY", GamesScene),
            ("FIND THE SIGNS MAZE", GamesScene),
            ("SAFE OR NOT SAFE?", GamesScene),
            ("PACK YOUR SAFETY BAG", GamesScene),
            ("NIGHT MAZE", GamesScene),
            ("STEP BY STEP", GamesScene),
            ("SCOOTER RIDE", GamesScene),
            ("TRAFFIC HELPER", GamesScene),
            ("BIG TOWN MAZE", GamesScene),
            ("ROAD SAFETY HERO", GamesScene)
        };

        public static int Count => All.Length;

        /// <summary>The stage being played. Stages from 4 on share one scene, which reads this.</summary>
        public static int Current { get; private set; } = 4;

        public static int TotalPoints
        {
            get
            {
                int total = 0;
                for (int stage = 1; stage <= Count; stage++)
                {
                    total += BestPoints(stage);
                }
                return total;
            }
        }

        public static bool IsComplete(int stage) => PlayerPrefs.GetInt($"RoadSafety_Level{stage}Complete", 0) == 1;

        public static bool IsUnlocked(int stage) => stage == 1 || IsComplete(stage - 1);

        public static int BestPoints(int stage) => PlayerPrefs.GetInt($"RoadSafety_Level{stage}Points", 0);

        /// <summary>Stars for a finished stage. Stages finished before there were points count as one star.</summary>
        public static int StarsFor(int points) => points >= 255 ? 3 : points >= 165 ? 2 : 1;

        /// <summary>Saves a finished stage and keeps its best score. Returns true for a new best.</summary>
        public static bool Finish(int stage, int points)
        {
            bool best = points > BestPoints(stage);
            if (best)
            {
                PlayerPrefs.SetInt($"RoadSafety_Level{stage}Points", points);
            }
            PlayerPrefs.SetInt($"RoadSafety_Level{stage}Complete", 1);
            PlayerPrefs.Save();
            return best;
        }

        public static void Open(int stage)
        {
            Current = stage;
            SceneManager.LoadScene(All[stage - 1].scene);
        }

        /// <summary>The stage after this one, or the map after the last stage.</summary>
        public static void OpenNext(int stage)
        {
            if (stage < Count)
            {
                Open(stage + 1);
            }
            else
            {
                OpenMap();
            }
        }

        public static void OpenMap() => SceneManager.LoadScene("LevelSelect");
    }
}
