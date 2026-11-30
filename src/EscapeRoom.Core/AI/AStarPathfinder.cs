using System;
using System.Collections.Generic;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.AI
{
    /// <summary>
    /// Thuật toán tìm đường ngắn nhất A* trên IRoomGrid với heuristic Manhattan.
    /// Hỗ trợ xử lý đường bị chặn kín, đích ngoài biên hoặc nằm trên vật cản.
    /// </summary>
    public sealed class AStarPathfinder
    {
        private static readonly GridCoord[] CardinalOffsets =
        {
            new GridCoord(1, 0),
            new GridCoord(-1, 0),
            new GridCoord(0, 1),
            new GridCoord(0, -1)
        };

        public static int ManhattanDistance(GridCoord a, GridCoord b)
        {
            return Math.Abs(a.X - b.X) + Math.Abs(a.Z - b.Z);
        }

        public IReadOnlyList<GridCoord> FindPath(IRoomGrid grid, GridCoord start, GridCoord goal)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (!grid.IsInBounds(start)
                || !grid.IsInBounds(goal)
                || !grid.IsWalkable(start)
                || !grid.IsWalkable(goal))
            {
                return Array.Empty<GridCoord>();
            }

            if (start == goal)
            {
                return new[] { start };
            }

            MinHeap openQueue = new MinHeap();
            Dictionary<GridCoord, GridCoord> cameFrom = new Dictionary<GridCoord, GridCoord>();
            Dictionary<GridCoord, int> gScore = new Dictionary<GridCoord, int>
            {
                { start, 0 }
            };
            HashSet<GridCoord> closedSet = new HashSet<GridCoord>();

            openQueue.Enqueue(start, ManhattanDistance(start, goal));

            while (openQueue.Count > 0)
            {
                GridCoord current = openQueue.Dequeue();

                if (!closedSet.Add(current))
                {
                    continue;
                }

                if (current == goal)
                {
                    return ReconstructPath(cameFrom, current);
                }

                int currentG = gScore[current];

                for (int i = 0; i < CardinalOffsets.Length; i++)
                {
                    GridCoord offset = CardinalOffsets[i];
                    GridCoord neighbor = new GridCoord(current.X + offset.X, current.Z + offset.Z);

                    if (!grid.IsWalkable(neighbor) || closedSet.Contains(neighbor))
                    {
                        continue;
                    }

                    int tentativeG = currentG + 1;
                    if (gScore.TryGetValue(neighbor, out int existingG) && tentativeG >= existingG)
                    {
                        continue;
                    }

                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    int fScore = tentativeG + ManhattanDistance(neighbor, goal);
                    openQueue.Enqueue(neighbor, fScore);
                }
            }

            return Array.Empty<GridCoord>();
        }

        public IReadOnlyList<Vec3> FindWorldPath(IRoomGrid grid, Vec3 startWorld, Vec3 goalWorld)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            GridCoord start = grid.WorldToGrid(startWorld);
            GridCoord goal = grid.WorldToGrid(goalWorld);
            IReadOnlyList<GridCoord> gridPath = FindPath(grid, start, goal);

            if (gridPath.Count == 0)
            {
                return Array.Empty<Vec3>();
            }

            Vec3[] worldPath = new Vec3[gridPath.Count];
            for (int i = 0; i < gridPath.Count; i++)
            {
                Vec3 cellCenter = grid.GridToWorld(gridPath[i]);
                worldPath[i] = new Vec3(cellCenter.X, startWorld.Y, cellCenter.Z);
            }

            return worldPath;
        }

        private static IReadOnlyList<GridCoord> ReconstructPath(
            IReadOnlyDictionary<GridCoord, GridCoord> cameFrom,
            GridCoord goal)
        {
            List<GridCoord> path = new List<GridCoord> { goal };
            GridCoord current = goal;

            while (cameFrom.TryGetValue(current, out GridCoord previous))
            {
                path.Add(previous);
                current = previous;
            }

            path.Reverse();
            return path;
        }

        private sealed class MinHeap
        {
            private readonly List<HeapEntry> _items = new List<HeapEntry>();

            public int Count => _items.Count;

            public void Enqueue(GridCoord coord, int priority)
            {
                _items.Add(new HeapEntry(coord, priority));
                SiftUp(_items.Count - 1);
            }

            public GridCoord Dequeue()
            {
                if (_items.Count == 0)
                {
                    throw new InvalidOperationException("Heap is empty.");
                }

                GridCoord root = _items[0].Coord;
                int lastIndex = _items.Count - 1;
                _items[0] = _items[lastIndex];
                _items.RemoveAt(lastIndex);

                if (_items.Count > 0)
                {
                    SiftDown(0);
                }

                return root;
            }

            private void SiftUp(int index)
            {
                while (index > 0)
                {
                    int parent = (index - 1) / 2;
                    if (_items[index].Priority >= _items[parent].Priority)
                    {
                        break;
                    }

                    Swap(index, parent);
                    index = parent;
                }
            }

            private void SiftDown(int index)
            {
                int count = _items.Count;
                while (true)
                {
                    int left = index * 2 + 1;
                    int right = left + 1;
                    int smallest = index;

                    if (left < count && _items[left].Priority < _items[smallest].Priority)
                    {
                        smallest = left;
                    }

                    if (right < count && _items[right].Priority < _items[smallest].Priority)
                    {
                        smallest = right;
                    }

                    if (smallest == index)
                    {
                        break;
                    }

                    Swap(index, smallest);
                    index = smallest;
                }
            }

            private void Swap(int i, int j)
            {
                HeapEntry temp = _items[i];
                _items[i] = _items[j];
                _items[j] = temp;
            }

            private readonly struct HeapEntry
            {
                public HeapEntry(GridCoord coord, int priority)
                {
                    Coord = coord;
                    Priority = priority;
                }

                public GridCoord Coord { get; }
                public int Priority { get; }
            }
        }
    }
}
