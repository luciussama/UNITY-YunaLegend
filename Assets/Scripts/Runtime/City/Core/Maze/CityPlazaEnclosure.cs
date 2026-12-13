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
        private static IReadOnlyList<CityCordonSegment> _cachedCordons;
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

        public static IReadOnlyList<CityCordonSegment> GetCordons(CityMazeCatalog catalog)
        {
            lock (CacheLock)
            {
                Create(catalog);
                return _cachedCordons;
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

            var cordons = new List<CityCordonSegment>();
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

                var run = new List<CityCordonSegment>();
                for (int j = 1; j < chain.Count; j++)
                {
                    Point(chain[j - 1], out float ax, out float az);
                    Point(chain[j], out float bx, out float bz);
                    float x = (ax + bx) * 0.5f;
                    float z = (az + bz) * 0.5f;
                    if (x >= -21.7f && x <= 21.7f && z <= 52.3f && !CoveredByMonument(catalog, x, z))
                    {
                        run.Add(new CityCordonSegment(ax, az, bx, bz));
                    }
                }
                cordons.AddRange(CityCordonLayout.Simplify(run, 0.26f));

                int intervals = Math.Max(1, (int)Math.Ceiling((chain.Count - 1) * Grid / 1.10f));
                for (int j = 0; j <= intervals; j++)
                {
                    float position = (chain.Count - 1f) * j / intervals;
                    int index = Math.Min(chain.Count - 2, (int)position);
                    Point(chain[index], out float ax, out float az);
                    Point(chain[index + 1], out float bx, out float bz);
                    float t = position - index;
                    float wx = ax + (bx - ax) * t;
                    float wz = az + (bz - az) * t;
                    AddPerson(catalog, people, wx, wz, 0.02f);
                }
            }

            // Cover junctions and bends with visible bodies, not invisible rectangles.
            // A player-radius-expanded body must cover every boundary sample.
            foreach (var edge in edges)
            {
                Point(edge.A, out float ax, out float az);
                Point(edge.B, out float bx, out float bz);
                for (int sample = 0; sample <= 10; sample++)
                {
                    float t = sample / 10f;
                    float x = ax + (bx - ax) * t;
                    float z = az + (bz - az) * t;
                    if (BoundaryCovered(catalog, people, x, z))
                    {
                        continue;
                    }
                    ProjectOutsideMonuments(catalog, ref x, ref z);
                    AddPerson(catalog, people, x, z, 0.02f);
                }
            }

            RemoveRedundantPeople(people, edges);
            _cachedCordons = cordons.AsReadOnly();
            var selected = CityOrganicCrowdLayout.SelectDistributed(people, (people.Count + 1) / 2);
            return CityCrowdStaging.PlaceInFront(selected, _cachedCordons, catalog);
        }

        private static void RemoveRedundantPeople(List<CityCrowdVisitorSpec> people, List<(int A, int B)> edges)
        {
            // Keep the same physical boundary: remove a body only when every
            // boundary sample it protects is also protected by another body.
            var coverage = new List<int>();
            var protectedSamples = new List<int>[people.Count];
            for (int i = 0; i < people.Count; i++)
            {
                protectedSamples[i] = new List<int>();
            }
            float reach = CityCrowdVisitorSpec.BodyRadius + CityRun.PlayerRadius - 0.02f;
            foreach (var edge in edges)
            {
                Point(edge.A, out float ax, out float az);
                Point(edge.B, out float bx, out float bz);
                for (int sample = 0; sample <= 20; sample++)
                {
                    float t = sample / 20f;
                    float x = ax + (bx - ax) * t;
                    float z = az + (bz - az) * t;
                    int index = coverage.Count;
                    int count = 0;
                    for (int i = 0; i < people.Count; i++)
                    {
                        float dx = people[i].X - x;
                        float dz = people[i].Z - z;
                        if (dx * dx + dz * dz <= reach * reach)
                        {
                            protectedSamples[i].Add(index);
                            count++;
                        }
                    }
                    coverage.Add(count);
                }
            }
            for (int i = people.Count - 1; i >= 0; i--)
            {
                bool redundant = true;
                foreach (int sample in protectedSamples[i])
                {
                    if (coverage[sample] <= 1)
                    {
                        redundant = false;
                        break;
                    }
                }
                if (!redundant)
                {
                    continue;
                }
                foreach (int sample in protectedSamples[i])
                {
                    coverage[sample]--;
                }
                people.RemoveAt(i);
            }
        }

        private static bool BoundaryCovered(CityMazeCatalog catalog, List<CityCrowdVisitorSpec> people, float x, float z)
        {
            float reach = CityCrowdVisitorSpec.BodyRadius + CityRun.PlayerRadius - 0.04f;
            foreach (CityCrowdVisitorSpec person in people)
            {
                float dx = person.X - x;
                float dz = person.Z - z;
                if (dx * dx + dz * dz <= reach * reach)
                {
                    return true;
                }
            }
            return InsideMonument(x, z, catalog.FountainX, catalog.FountainZ, catalog.FountainRadius + 0.24f)
                || InsideMonument(x, z, catalog.WestStatueX, catalog.StatueZ, catalog.StatueRadius + 0.24f)
                || InsideMonument(x, z, catalog.EastStatueX, catalog.StatueZ, catalog.StatueRadius + 0.24f);
        }

        private static void ProjectOutsideMonuments(CityMazeCatalog catalog, ref float x, ref float z)
        {
            ProjectCircle(ref x, ref z, catalog.FountainX, catalog.FountainZ, catalog.FountainRadius + 0.35f);
            ProjectCircle(ref x, ref z, catalog.WestStatueX, catalog.StatueZ, catalog.StatueRadius + 0.35f);
            ProjectCircle(ref x, ref z, catalog.EastStatueX, catalog.StatueZ, catalog.StatueRadius + 0.35f);
        }

        private static bool InsideMonument(float x, float z, float cx, float cz, float radius)
        {
            float dx = x - cx;
            float dz = z - cz;
            return dx * dx + dz * dz < radius * radius;
        }

        private static void ProjectCircle(ref float x, ref float z, float cx, float cz, float radius)
        {
            float dx = x - cx;
            float dz = z - cz;
            float distance = (float)Math.Sqrt(dx * dx + dz * dz);
            if (distance > 0.001f && distance < radius)
            {
                x = cx + dx / distance * radius;
                z = cz + dz / distance * radius;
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
