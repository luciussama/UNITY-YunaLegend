using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>Conservative broadphase. Ordered results preserve the existing narrowphase order.</summary>
    public sealed class CitySpatialIndex
    {
        private readonly float _cellSize;
        private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();
        private readonly Dictionary<int, long> _points = new Dictionary<int, long>();

        public CitySpatialIndex(float cellSize = 4f)
        {
            if (cellSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize));
            }

            _cellSize = cellSize;
        }

        public void AddBounds(int id, float minX, float minZ, float maxX, float maxZ)
        {
            for (int z = Cell(minZ); z <= Cell(maxZ); z++)
            {
                for (int x = Cell(minX); x <= Cell(maxX); x++)
                {
                    AddToCell(Key(x, z), id);
                }
            }
        }

        public void MovePoint(int id, float x, float z)
        {
            long key = Key(Cell(x), Cell(z));
            if (_points.TryGetValue(id, out long previous))
            {
                if (previous == key)
                {
                    return;
                }

                _cells[previous].Remove(id);
            }

            _points[id] = key;
            AddToCell(key, id);
        }

        public int Next(float x, float z, float radius, int after = -1)
        {
            int next = int.MaxValue;
            for (int cz = Cell(z - radius); cz <= Cell(z + radius); cz++)
            {
                for (int cx = Cell(x - radius); cx <= Cell(x + radius); cx++)
                {
                    if (!_cells.TryGetValue(Key(cx, cz), out List<int> ids))
                    {
                        continue;
                    }

                    for (int i = 0; i < ids.Count; i++)
                    {
                        int id = ids[i];
                        if (id > after && id < next)
                        {
                            next = id;
                        }
                    }
                }
            }

            return next == int.MaxValue ? -1 : next;
        }

        private void AddToCell(long key, int id)
        {
            if (!_cells.TryGetValue(key, out List<int> ids))
            {
                ids = new List<int>();
                _cells.Add(key, ids);
            }

            ids.Add(id);
        }

        private int Cell(float value)
        {
            return (int)Math.Floor(value / _cellSize);
        }

        private static long Key(int x, int z)
        {
            return ((long)x << 32) | (uint)z;
        }
    }
}
