using System.Collections.Generic;
using RoadSafetyLearningGame.Level1;
using RoadSafetyLearningGame.Signs;
using UnityEngine;
using UnityEngine.UI;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>
    /// The mazes. Stage 4: collect stars on the way to school. Stage 6: find three road signs in the right order.
    /// Stage 9: find the way home at night with a light. Stage 13: a big town where four things must be packed first. Roads may only be crossed while the car light is red.
    /// </summary>
    public sealed class MazeGame : StageGame
    {
        private const float WalkSpeed = 4.6f;
        private const float CarSpeed = 5.2f;
        private const float CarLength = 1.7f;
        private const float GreenTime = 4f;
        private const float YellowTime = 1.6f;
        private const float RedTime = 5f;
        private const int StarCount = 5;
        private static readonly string[] SafetyItems = { "Helmet", "Vest", "Torch", "Bag" };

        private sealed class Road
        {
            public int Column;
            public float ZebraY;
            public float Time;
            public Image[] Lamps;
            public readonly List<RectTransform> Cars = new List<RectTransform>();
            public bool Fined;
            // 0 red, 1 yellow, 2 green.
            public int Light => Time < RedTime ? 0 : Time < RedTime + GreenTime ? 2 : 1;
        }

        private readonly Dictionary<Vector2Int, GameObject> pickups = new Dictionary<Vector2Int, GameObject>();
        private readonly Dictionary<Vector2Int, int> signs = new Dictionary<Vector2Int, int>();
        private readonly List<Road> roads = new List<Road>();
        private MazeGrid grid;
        private RectTransform board;
        private RectTransform child;
        private RectTransform darkness;
        private CharacterRig rig;
        private Vector2Int cell;
        private Vector2Int next;
        private Vector2Int goal;
        private float step;
        private float tile;
        private float childScale;
        private int[] wanted;
        private int wantedIndex;
        private int stars;

        private bool SignHunt => Stage == 6;
        private bool Night => Stage == 9;
        private bool Packing => Stage == 13;

        public MazeGrid Grid => grid;
        public Vector2Int Cell => cell;
        public Vector2Int Goal => goal;
        /// <summary>The square of the sign to find now, or the goal.</summary>
        public Vector2Int Target
        {
            get
            {
                if (SignHunt && wantedIndex < wanted.Length)
                {
                    foreach (KeyValuePair<Vector2Int, int> sign in signs)
                    {
                        if (sign.Value == wanted[wantedIndex])
                        {
                            return sign.Key;
                        }
                    }
                }
                if (Packing && pickups.Count > 0)
                {
                    foreach (Vector2Int square in pickups.Keys)
                    {
                        return square;
                    }
                }
                return goal;
            }
        }

        public bool CarsStopped(int column) => roads.Find(road => road.Column == column).Light == 0;

        protected override void Build()
        {
            var random = new System.Random(Random.Range(0, int.MaxValue));
            grid = Stage == 4 ? new MazeGrid(13, 9, new[] { 6 }, random) : Packing ? new MazeGrid(21, 13, new[] { 6, 10, 16 }, random) : new MazeGrid(17, 11, new[] { 6, 12 }, random);
            if (Night)
            {
                Image night = StageKit.NewImage(Canvas, "Night", null, new Color(0.02f, 0.04f, 0.18f, 0.8f), Vector2.zero, Vector2.zero);
                night.rectTransform.anchorMin = Vector2.zero;
                night.rectTransform.anchorMax = Vector2.one;
                // Behind the title, score and back button.
                night.transform.SetSiblingIndex(2);
            }
            tile = Mathf.Min(PlayArea.x / grid.Columns, PlayArea.y / grid.Rows);
            childScale = tile / 175f;

            Image floor = StageKit.NewImage(Canvas, "Maze", null, SignHunt ? new Color(0.8f, 0.83f, 0.87f) : new Color(0.95f, 0.88f, 0.7f), PlayCenter, new Vector2(grid.Columns, grid.Rows) * tile);
            // The cars drive in and out under the edge of the board.
            floor.gameObject.AddComponent<RectMask2D>();
            board = floor.rectTransform;

            BuildWalls();
            for (int i = 0; i < grid.Roads.Length; i++)
            {
                BuildRoad(i);
            }

            cell = next = new Vector2Int(1, 1 + 2 * random.Next((grid.Rows - 1) / 2));
            PlaceGoal();
            if (SignHunt)
            {
                PlaceSigns();
            }
            else if (Packing)
            {
                PlaceItems();
            }
            else
            {
                PlaceStars();
            }

            child = new GameObject("Child", typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(board, false);
            child.sizeDelta = new Vector2(205f, 285f);
            rig = CharacterRig.Create(child, ChildArt, CharacterRig.View.Side, CharacterRig.View.Back, CharacterRig.View.Front);
            rig.FootstepSounds = true;
            Face(Vector2Int.right);
            MoveChild();

            if (Night)
            {
                // Wide enough to cover the board wherever the child stands.
                darkness = StageKit.NewImage(board, "Darkness", Resources.Load<Sprite>("Maze/Darkness"), Color.white, child.anchoredPosition, Vector2.one * 3400f).rectTransform;
            }

            SayTask();
            UI.PadNavigation.GameplayActive = true;
        }

        private void BuildWalls()
        {
            Sprite hedge = Resources.Load<Sprite>("Maze/Hedge");
            Sprite roof = Resources.Load<Sprite>("Maze/Roof");
            Color[] roofs = { new Color(0.93f, 0.55f, 0.42f), new Color(0.98f, 0.78f, 0.42f), new Color(0.56f, 0.74f, 0.9f), new Color(0.72f, 0.84f, 0.55f) };
            // From the top down, so a lower wall covers the edge of the one above it.
            for (int y = grid.Rows - 1; y >= 0; y--)
            {
                for (int x = 0; x < grid.Columns; x++)
                {
                    if (!grid.IsOpen(new Vector2Int(x, y)) && grid.RoadAt(x) < 0)
                    {
                        Color color = SignHunt ? roofs[(x * 7 + y * 3) % roofs.Length] : Color.white;
                        StageKit.NewImage(board, "Wall", SignHunt ? roof : hedge, color, At(x, y), Vector2.one * (tile * 1.08f));
                    }
                }
            }
        }

        private void BuildRoad(int index)
        {
            var road = new Road { Column = grid.Roads[index], ZebraY = grid.ZebraRows[index], Time = RedTime + 1.5f * index };
            float x = At(road.Column, 0).x;
            StageKit.NewImage(board, "Road", null, new Color(0.29f, 0.31f, 0.35f), new Vector2(x, 0f), new Vector2(tile, board.sizeDelta.y));
            for (float y = -board.sizeDelta.y * 0.5f; y < board.sizeDelta.y * 0.5f; y += tile * 0.7f)
            {
                StageKit.NewImage(board, "Line", null, new Color(1f, 0.92f, 0.6f), new Vector2(x, y), new Vector2(tile * 0.05f, tile * 0.32f));
            }

            Vector2 zebra = At(road.Column, grid.ZebraRows[index]);
            StageKit.NewImage(board, "Zebra", null, new Color(0.29f, 0.31f, 0.35f), zebra, new Vector2(tile, tile));
            for (int i = 0; i < 4; i++)
            {
                StageKit.NewImage(board, "Stripe", null, Color.white, zebra + new Vector2(0f, (i - 1.5f) * tile * 0.25f), new Vector2(tile * 0.94f, tile * 0.14f));
            }

            Sprite art = Resources.Load<Sprite>("Maze/CarTop");
            Color[] colors = { new Color(0.95f, 0.3f, 0.26f), new Color(0.25f, 0.6f, 0.95f), new Color(1f, 0.8f, 0.2f) };
            for (int i = 0; i < 3; i++)
            {
                road.Cars.Add(StageKit.NewImage(board, "Car", art, colors[(i + index) % colors.Length], new Vector2(x, 0f), new Vector2(tile * 0.8f, tile * CarLength)).rectTransform);
                SetCar(road.Cars[i], grid.Rows + CarLength + i * 4.2f);
            }

            grid.TryGetLightSquare(index, out Vector2Int post);
            Image box = Kit.NewPanel(board, "Light", new Color(0.1f, 0.12f, 0.16f), At(post.x, post.y), new Vector2(tile * 0.5f, tile * 1.02f));
            Sprite disc = Resources.Load<Sprite>("LevelPictures/Disc");
            road.Lamps = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                road.Lamps[i] = StageKit.NewImage(box.transform, "Lamp", disc, Color.white, new Vector2(0f, (1 - i) * tile * 0.3f), Vector2.one * (tile * 0.27f));
            }
            roads.Add(road);
        }

        private void PlaceGoal()
        {
            // The end of the maze that is farthest away in the last part.
            int[,] steps = grid.StepsFrom(cell);
            int far = -1;
            for (int y = 1; y < grid.Rows; y += 2)
            {
                if (steps[grid.Columns - 2, y] > far)
                {
                    far = steps[grid.Columns - 2, y];
                    goal = new Vector2Int(grid.Columns - 2, y);
                }
            }
            StageKit.NewImage(board, "Goal", Resources.Load<Sprite>(Night ? "Maze/Home" : "Maze/School"), Color.white, At(goal.x, goal.y), Vector2.one * (tile * 1.25f));
        }

        // Squares where paths meet or end, in random order, without the start and the goal.
        private Vector2Int[] FreeSquares(int fromColumn, int toColumn)
        {
            var squares = new List<Vector2Int>();
            for (int x = fromColumn; x <= toColumn; x += 2)
            {
                for (int y = 1; y < grid.Rows; y += 2)
                {
                    var square = new Vector2Int(x, y);
                    if (square != cell && square != goal)
                    {
                        squares.Add(square);
                    }
                }
            }
            Vector2Int[] result = squares.ToArray();
            Shuffle(result);
            return result;
        }

        private void PlaceStars()
        {
            Vector2Int[] squares = FreeSquares(1, grid.Columns - 2);
            for (int i = 0; i < StarCount; i++)
            {
                pickups[squares[i]] = StageKit.NewImage(board, "Star", Resources.Load<Sprite>("Signs/Star"), StageKit.Gold, At(squares[i].x, squares[i].y), Vector2.one * (tile * 0.62f)).gameObject;
            }
        }

        private void PlaceItems()
        {
            // One thing in each part of the town.
            int from = 1;
            for (int i = 0; i < SafetyItems.Length; i++)
            {
                int to = i < grid.Roads.Length ? grid.Roads[i] - 1 : grid.Columns - 2;
                Vector2Int square = FreeSquares(from, to)[0];
                pickups[square] = StageKit.NewImage(board, SafetyItems[i], Resources.Load<Sprite>("Items/" + SafetyItems[i]), Color.white, At(square.x, square.y), Vector2.one * (tile * 0.95f)).gameObject;
                from = to + 2;
            }
        }

        private void PlaceSigns()
        {
            var all = new int[SignQuestionView.Signs.Length];
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = i;
            }
            Shuffle(all);
            wanted = new[] { all[0], all[1], all[2] };
            // One sign in each part of the town, so every road has to be crossed.
            int[] parts = { 0, 1, 2 };
            Shuffle(parts);
            for (int i = 0; i < wanted.Length; i++)
            {
                int from = parts[i] == 0 ? 1 : grid.Roads[parts[i] - 1] + 1;
                int to = parts[i] == grid.Roads.Length ? grid.Columns - 2 : grid.Roads[parts[i]] - 1;
                Vector2Int square = FreeSquares(from, to)[0];
                signs[square] = wanted[i];
                pickups[square] = StageKit.NewImage(board, "Sign", Resources.Load<Sprite>("Signs/" + SignQuestionView.Signs[wanted[i]].sprite), Color.white, At(square.x, square.y), Vector2.one * (tile * 0.86f)).gameObject;
            }
        }

        private void SayTask()
        {
            if (SignHunt)
            {
                Say(wantedIndex < wanted.Length ? $"Find this sign: <color=#FFD51E>{SignQuestionView.Signs[wanted[wantedIndex]].meaning}</color>" : "You have all the signs. Now walk to school!");
            }
            else if (Packing)
            {
                Say(pickups.Count > 0 ? $"Find your safety things! {pickups.Count} left. Then go to school." : "You have everything. Now go to school!");
            }
            else
            {
                Say(Night ? "It is dark! Use your light and find the way home." : "Collect the stars and walk to school!");
            }
        }

        private void Update()
        {
            if (Finished)
            {
                return;
            }

            foreach (Road road in roads)
            {
                Drive(road);
            }

            if (Playing)
            {
                Walk();
            }
            if (Night)
            {
                darkness.anchoredPosition = child.anchoredPosition + new Vector2(0f, tile * 0.3f);
            }
        }

        private void Walk()
        {
            if (cell == next)
            {
                Vector2Int direction = ReadDirection();
                if (direction == Vector2Int.zero)
                {
                    return;
                }

                Face(direction);
                if (!grid.IsOpen(cell + direction) || !MayEnter(cell + direction))
                {
                    return;
                }
                next = cell + direction;
                step = 0f;
            }

            step += WalkSpeed * Time.deltaTime;
            if (step >= 1f)
            {
                cell = next;
                step = 0f;
                Arrive();
            }
            MoveChild();
        }

        private bool MayEnter(Vector2Int square)
        {
            Road road = roads.Find(item => item.Column == square.x);
            if (road == null || road.Light == 0)
            {
                if (road != null)
                {
                    SayTask();
                }
                return true;
            }

            Say("STOP! Wait here until the car light is <color=#FF6B6B>RED</color>.");
            // One reminder is enough while the same light is on.
            if (!road.Fined)
            {
                road.Fined = true;
                Score.Add(-10);
            }
            return false;
        }

        private void Arrive()
        {
            if (cell == goal && (!SignHunt || wantedIndex == wanted.Length) && (!Packing || pickups.Count == 0))
            {
                rig.Cheer();
                Score.Add(SignHunt ? 90 : Packing ? 100 : 150);
                Finish(Packing ? "Everything packed, and three roads crossed safely!" : SignHunt ? "You found every sign and crossed safely!" : Night ? $"Home safe in the dark, with {stars} of {StarCount} stars!" : $"You are at school, with {stars} of {StarCount} stars!");
                return;
            }

            if (!pickups.TryGetValue(cell, out GameObject pickup))
            {
                return;
            }

            if (SignHunt)
            {
                if (signs[cell] != wanted[wantedIndex])
                {
                    Say($"That is \"{SignQuestionView.Signs[signs[cell]].meaning}\". Find: <color=#FFD51E>{SignQuestionView.Signs[wanted[wantedIndex]].meaning}</color>");
                    return;
                }
                wantedIndex++;
                Score.Add(70);
                SayTask();
            }
            else if (Packing)
            {
                Score.Add(50);
            }
            else
            {
                stars++;
                Score.Add(StageList.MaxPoints / 2 / StarCount);
            }
            pickups.Remove(cell);
            Destroy(pickup);
            if (Packing)
            {
                SayTask();
            }
        }

        private Vector2Int ReadDirection()
        {
            Vector2 held = UI.PadNavigation.HeldDirection;
            if (held == Vector2.zero && TryGetPointer(board, out Vector2 point))
            {
                // Walk toward the finger, but stand still when it is on the child.
                held = point - At(cell.x, cell.y);
                if (Mathf.Abs(held.x) < tile * 0.5f)
                {
                    held.x = 0f;
                }
                if (Mathf.Abs(held.y) < tile * 0.5f)
                {
                    held.y = 0f;
                }
            }

            Vector2Int sideways = held.x == 0f ? Vector2Int.zero : held.x > 0f ? Vector2Int.right : Vector2Int.left;
            Vector2Int upright = held.y == 0f ? Vector2Int.zero : held.y > 0f ? Vector2Int.up : Vector2Int.down;
            bool sidewaysFirst = Mathf.Abs(held.x) >= Mathf.Abs(held.y);
            Vector2Int main = sidewaysFirst ? sideways : upright;
            Vector2Int other = sidewaysFirst ? upright : sideways;
            return main != Vector2Int.zero && !grid.IsOpen(cell + main) && other != Vector2Int.zero && grid.IsOpen(cell + other) ? other : main;
        }

        private void Drive(Road road)
        {
            bool childOnZebra = cell.x == road.Column || next.x == road.Column;
            // The light stays red until the child is off the zebra.
            if (!(childOnZebra && road.Light == 0 && road.Time + Time.deltaTime >= RedTime))
            {
                int before = road.Light;
                road.Time = (road.Time + Time.deltaTime) % (RedTime + GreenTime + YellowTime);
                if (road.Light != before)
                {
                    road.Fined = false;
                }
            }
            road.Lamps[0].color = road.Light == 0 ? new Color(1f, 0.2f, 0.18f) : new Color(0.32f, 0.1f, 0.1f);
            road.Lamps[1].color = road.Light == 1 ? new Color(1f, 0.8f, 0.15f) : new Color(0.32f, 0.27f, 0.08f);
            road.Lamps[2].color = road.Light == 2 ? new Color(0.25f, 0.9f, 0.35f) : new Color(0.08f, 0.28f, 0.12f);

            float stopAt = road.ZebraY + 0.6f + CarLength * 0.5f;
            foreach (RectTransform car in road.Cars)
            {
                float y = CarY(car);
                float room = float.MaxValue;
                if (road.Light != 2 && y >= stopAt - 0.01f)
                {
                    room = y - stopAt;
                }
                foreach (RectTransform other in road.Cars)
                {
                    if (other != car && CarY(other) < y)
                    {
                        room = Mathf.Min(room, y - CarY(other) - CarLength - 0.35f);
                    }
                }
                y -= Mathf.Min(CarSpeed, Mathf.Max(0f, room) * 5f) * Time.deltaTime;
                if (y < -CarLength)
                {
                    // Back to the end of the line above the board.
                    y = grid.Rows + CarLength;
                    foreach (RectTransform other in road.Cars)
                    {
                        y = Mathf.Max(y, CarY(other) + CarLength + 1.5f);
                    }
                }
                SetCar(car, y);
            }
        }

        private float CarY(RectTransform car) => car.anchoredPosition.y / tile + (grid.Rows - 1) * 0.5f;

        private void SetCar(RectTransform car, float y) => car.anchoredPosition = new Vector2(car.anchoredPosition.x, (y - (grid.Rows - 1) * 0.5f) * tile);

        private Vector2 At(float x, float y) => new Vector2(x - (grid.Columns - 1) * 0.5f, y - (grid.Rows - 1) * 0.5f) * tile;

        private void MoveChild()
        {
            // The feet are 88 units below the middle of the artwork, and stand low in the square.
            child.anchoredPosition = Vector2.Lerp(At(cell.x, cell.y), At(next.x, next.y), step) + new Vector2(0f, 88f * childScale - tile * 0.32f);
        }

        private void Face(Vector2Int direction)
        {
            rig.Show(direction.y > 0 ? CharacterRig.View.Back : direction.y < 0 ? CharacterRig.View.Front : CharacterRig.View.Side);
            // The art faces left.
            child.localScale = new Vector3(direction.x > 0 ? -childScale : childScale, childScale, 1f);
        }
    }
}
