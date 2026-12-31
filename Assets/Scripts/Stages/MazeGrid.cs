using System.Collections.Generic;
using UnityEngine;

namespace RoadSafetyLearningGame.Stages
{
    /// <summary>
    /// A maze of squares. Paths are on odd columns and rows. A road runs from top to bottom between two parts
    /// of the maze, and its one zebra crossing is the only way over it, so every place can be reached.
    /// </summary>
    public sealed class MazeGrid
    {
        public readonly int Columns;
        public readonly int Rows;
        /// <summary>The column of each road, from left to right.</summary>
        public readonly int[] Roads;
        /// <summary>The row of the zebra crossing on each road.</summary>
        public readonly int[] ZebraRows;
        private readonly bool[,] open;

        public MazeGrid(int columns, int rows, int[] roads, System.Random random)
        {
            Columns = columns;
            Rows = rows;
            Roads = roads;
            ZebraRows = new int[roads.Length];
            open = new bool[columns, rows];

            int left = 1;
            for (int part = 0; part <= roads.Length; part++)
            {
                int right = part < roads.Length ? roads[part] - 1 : columns - 2;
                Carve(left, right, random);
                left = right + 2;
            }

            for (int i = 0; i < roads.Length; i++)
            {
                // The traffic light needs a wall diagonal to the zebra. The top and bottom rows always have one.
                do
                {
                    ZebraRows[i] = 1 + 2 * random.Next((rows - 1) / 2);
                }
                while (!TryGetLightSquare(i, out _));
            }
            for (int i = 0; i < roads.Length; i++)
            {
                open[roads[i], ZebraRows[i]] = true;
            }
        }

        public bool IsOpen(Vector2Int cell) => cell.x >= 0 && cell.y >= 0 && cell.x < Columns && cell.y < Rows && open[cell.x, cell.y];

        /// <summary>A wall square diagonal to the zebra crossing, where its traffic light can stand.</summary>
        public bool TryGetLightSquare(int road, out Vector2Int square)
        {
            foreach (Vector2Int corner in new[] { new Vector2Int(-1, 1), new Vector2Int(1, 1), new Vector2Int(-1, -1), new Vector2Int(1, -1) })
            {
                square = new Vector2Int(Roads[road], ZebraRows[road]) + corner;
                if (!IsOpen(square))
                {
                    return true;
                }
            }
            square = default;
            return false;
        }

        public int RoadAt(int column) => System.Array.IndexOf(Roads, column);

        /// <summary>Steps from a square to every other one; -1 for walls.</summary>
        public int[,] StepsFrom(Vector2Int start)
        {
            var steps = new int[Columns, Rows];
            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    steps[x, y] = -1;
                }
            }
            steps[start.x, start.y] = 0;
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                foreach (Vector2Int side in Sides)
                {
                    Vector2Int next = cell + side;
                    if (IsOpen(next) && steps[next.x, next.y] < 0)
                    {
                        steps[next.x, next.y] = steps[cell.x, cell.y] + 1;
                        queue.Enqueue(next);
                    }
                }
            }
            return steps;
        }

        public static readonly Vector2Int[] Sides = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        // Depth-first maze between two columns.
        private void Carve(int left, int right, System.Random random)
        {
            var path = new Stack<Vector2Int>();
            path.Push(new Vector2Int(left, 1));
            open[left, 1] = true;
            var choices = new List<Vector2Int>();
            while (path.Count > 0)
            {
                Vector2Int cell = path.Peek();
                choices.Clear();
                foreach (Vector2Int side in Sides)
                {
                    Vector2Int next = cell + side * 2;
                    if (next.x >= left && next.x <= right && next.y >= 1 && next.y <= Rows - 2 && !open[next.x, next.y])
                    {
                        choices.Add(side);
                    }
                }
                if (choices.Count == 0)
                {
                    path.Pop();
                    continue;
                }
                Vector2Int chosen = choices[random.Next(choices.Count)];
                open[cell.x + chosen.x, cell.y + chosen.y] = true;
                open[cell.x + chosen.x * 2, cell.y + chosen.y * 2] = true;
                path.Push(cell + chosen * 2);
            }
        }
    }
}
