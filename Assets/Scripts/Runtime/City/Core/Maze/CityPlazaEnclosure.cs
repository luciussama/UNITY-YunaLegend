using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>Visible human boundaries around the route, including dividers between nearby nonadjacent legs.</summary>
    public static class CityPlazaEnclosure
    {
        private const float Grid = 0.35f;
        private const float MinX = -22f;
        private const float MinZ = 30.5f;
        public const float CorridorHalfWidth = 1.4f;
        private const int Columns = 126;
        private const int Rows = 64;
        private static readonly object CacheLock = new object();
        private static CityWaypoint[] _cachedPath;
        private static IReadOnlyList<CityCrowdVisitorSpec> _cachedPeople;

        public static IReadOnlyList<CityCrowdVisitorSpec> Create(CityMazeCatalog catalog)
        {
            lock (CacheLock)
            {
                bool matches = _cachedPath != null && _cachedPath.Length == catalog.GoldenPath.Count;
                for (int i = 25; matches && i < _cachedPath.Length; i++)
                {
                    matches = _cachedPath[i].X == catalog.GoldenPath[i].X
                        && _cachedPath[i].Z == catalog.GoldenPath[i].Z;
                }
                if (matches)
                {
                    return _cachedPeople;
                }
                _cachedPeople = Build(catalog);
                _cachedPath = new CityWaypoint[catalog.GoldenPath.Count];
                for (int i = 0; i < _cachedPath.Length; i++)
                {
                    _cachedPath[i] = catalog.GoldenPath[i];
                }
                return _cachedPeople;
            }
        }

        private static IReadOnlyList<CityCrowdVisitorSpec> Build(CityMazeCatalog catalog)
        {
            var labels = new int[Columns * Rows];
            for (int z = 0; z < Rows; z++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    float wx = MinX + (x + 0.5f) * Grid;
                    float wz = MinZ + (z + 0.5f) * Grid;
                    float distance = DistanceToRoute(catalog, wx, wz, out int segment, out _, out _);
                    labels[z * Columns + x] = distance <= CorridorHalfWidth ? segment : -1;
                }
            }

            var edges = new List<(int A, int B)>();
            for (int z = 0; z < Rows; z++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    int label = labels[z * Columns + x];
                    if (x + 1 < Columns && IsBoundary(label, labels[z * Columns + x + 1]))
                    {
                        edges.Add((Vertex(x + 1, z), Vertex(x + 1, z + 1)));
                    }
                    if (z + 1 < Rows && IsBoundary(label, labels[(z + 1) * Columns + x]))
                    {
                        edges.Add((Vertex(x, z + 1), Vertex(x + 1, z + 1)));
                    }
                }
            }

            var people = new List<CityCrowdVisitorSpec>();
            var adjacency = new Dictionary<int, List<int>>();
            for (int i = 0; i < edges.Count; i++)
            {
                AddLink(adjacency, edges[i].A, i);
                AddLink(adjacency, edges[i].B, i);
            }

            var used = new bool[edges.Count];
            for (int i = 0; i < edges.Count; i++)
            {
                if (used[i])
                {
                    continue;
                }
                int start = adjacency[edges[i].A].Count != 2 ? edges[i].A : edges[i].B;
                var chain = new List<int> { start };
                int current = start;
                int edge = i;
                do
                {
                    used[edge] = true;
                    current = edges[edge].A == current ? edges[edge].B : edges[edge].A;
                    chain.Add(current);
                    if (current == start || adjacency[current].Count != 2)
                    {
                        break;
                    }
                    int next = -1;
                    foreach (int candidate in adjacency[current])
                    {
                        if (!used[candidate])
                        {
                            next = candidate;
                            break;
                        }
                    }
                    edge = next;
                }
                while (edge >= 0);

                int intervals = Math.Max(1, (int)Math.Ceiling((chain.Count - 1) * Grid / 0.90f));
                for (int j = 0; j <= intervals; j++)
                {
                    float position = (chain.Count - 1f) * j / intervals;
                    int index = Math.Min(chain.Count - 2, (int)position);
                    Point(chain[index], out float ax, out float az);
                    Point(chain[index + 1], out float bx, out float bz);
                    float t = position - index;
                    int seed = chain[index] * 37 + j;
                    float wx = ax + (bx - ax) * t + (CityCrowdVariation.Unit(seed, 0) - 0.5f) * 0.24f;
                    float wz = az + (bz - az) * t + (CityCrowdVariation.Unit(seed, 1) - 0.5f) * 0.24f;
                    AddPerson(catalog, people, wx, wz, 0.70f);
                }
            }

            // Cover junctions and bends with visible bodies, not invisible rectangles.
            // A player-radius-expanded body must cover every boundary sample.
            foreach (var edge in edges)
            {
                Point(edge.A, out float ax, out float az);
                Point(edge.B, out float bx, out float bz);
                for (int sample = 0; sample <= 5; sample++)
                {
                    float t = sample / 5f;
                    AddPerson(catalog, people, ax + (bx - ax) * t, az + (bz - az) * t, 0.54f);
                }
            }
            AddConversationGroups(catalog, people);
            return people.AsReadOnly();
        }

        private static void AddConversationGroups(CityMazeCatalog catalog, List<CityCrowdVisitorSpec> people)
        {
            int boundaryCount = people.Count;
            for (int i = 0; i < boundaryCount; i += 7)
            {
                CityCrowdVisitorSpec anchor = people[i];
                float distance = DistanceToRoute(catalog, anchor.X, anchor.Z, out _, out float nearX, out float nearZ);
                if (distance < 0.5f)
                {
                    continue;
                }
                float nx = (anchor.X - nearX) / distance;
                float nz = (anchor.Z - nearZ) / distance;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = anchor.X + nx * 0.95f - nz * side * 0.45f;
                    float z = anchor.Z + nz * 0.95f + nx * side * 0.45f;
                    if (DistanceToRoute(catalog, x, z, out _, out _, out _) < 1.95f)
                    {
                        continue;
                    }
                    float yaw = (float)(Math.Atan2(nz * side, -nx * side) * 180f / Math.PI);
                    AddPerson(catalog, people, x, z, 0.80f, yaw);
                }
            }
        }

        public static float DistanceToRoute(CityMazeCatalog catalog, float x, float z,
            out int segment, out float nearestX, out float nearestZ)
        {
            float best = float.MaxValue;
            segment = 25;
            nearestX = x;
            nearestZ = z;
            for (int i = 25; i < catalog.GoldenPath.Count - 1; i++)
            {
                CityWaypoint a = catalog.GoldenPath[i];
                CityWaypoint b = catalog.GoldenPath[i + 1];
                float dx = b.X - a.X;
                float dz = b.Z - a.Z;
                float t = Math.Max(0f, Math.Min(1f, ((x - a.X) * dx + (z - a.Z) * dz) / (dx * dx + dz * dz)));
                float px = a.X + t * dx;
                float pz = a.Z + t * dz;
                float d = (x - px) * (x - px) + (z - pz) * (z - pz);
                if (d < best)
                {
                    best = d;
                    segment = i;
                    nearestX = px;
                    nearestZ = pz;
                }
            }
            return (float)Math.Sqrt(best);
        }

        private static bool IsBoundary(int a, int b)
        {
            return (a >= 0) != (b >= 0) || (a >= 0 && b >= 0 && Math.Abs(a - b) > 1);
        }

        private static void AddPerson(CityMazeCatalog catalog, List<CityCrowdVisitorSpec> people,
            float x, float z, float minimumDistance, float? facingYaw = null)
        {
            if (x < -21.7f || x > 21.7f || z > 52.3f || CoveredByMonument(catalog, x, z))
            {
                return;
            }
            foreach (CityCrowdVisitorSpec person in people)
            {
                float dx = person.X - x;
                float dz = person.Z - z;
                if (dx * dx + dz * dz < minimumDistance * minimumDistance)
                {
                    return;
                }
            }
            DistanceToRoute(catalog, x, z, out _, out float nearX, out float nearZ);
            int seed = (int)Math.Round(x * 100f) * 977 + (int)Math.Round(z * 100f);
            float yaw = (float)(Math.Atan2(nearX - x, nearZ - z) * 180f / Math.PI)
                + (CityCrowdVariation.Unit(seed, 2) - 0.5f) * 70f;
            if (facingYaw.HasValue)
            {
                yaw = facingYaw.Value + (CityCrowdVariation.Unit(seed, 2) - 0.5f) * 20f;
            }
            people.Add(new CityCrowdVisitorSpec(x, z, yaw, seed));
        }

        private static bool CoveredByMonument(CityMazeCatalog catalog, float x, float z)
        {
            float dx = x - catalog.FountainX;
            float dz = z - catalog.FountainZ;
            float fountainMargin = catalog.FountainRadius + 0.32f;
            if (dx * dx + dz * dz < fountainMargin * fountainMargin)
            {
                return true;
            }
            foreach (float cx in new[] { catalog.WestStatueX, catalog.EastStatueX })
            {
                dx = x - cx;
                dz = z - catalog.StatueZ;
                float statueMargin = catalog.StatueRadius + 0.32f;
                if (dx * dx + dz * dz < statueMargin * statueMargin)
                {
                    return true;
                }
            }
            return false;
        }

        private static int Vertex(int x, int z) => z * (Columns + 1) + x;

        private static void Point(int vertex, out float x, out float z)
        {
            x = MinX + vertex % (Columns + 1) * Grid;
            z = MinZ + vertex / (Columns + 1) * Grid;
        }

        private static void AddLink(Dictionary<int, List<int>> links, int vertex, int edge)
        {
            if (!links.TryGetValue(vertex, out List<int> list))
            {
                list = new List<int>();
                links.Add(vertex, list);
            }
            list.Add(edge);
        }
    }
}
