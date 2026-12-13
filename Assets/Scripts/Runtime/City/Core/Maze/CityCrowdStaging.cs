using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>One-time spectator staging; ropes remain independent of bodies and route boundaries.</summary>
    public static class CityCrowdStaging
    {
        public const float CordonClearance = 0.60f;
        public const float MinimumCordonClearance = 0.56f;
        private const float RouteClearance = CityRun.PlayerRadius + CityCrowdVisitorSpec.BodyRadius + 0.01f;

        public static IReadOnlyList<CityCrowdVisitorSpec> PlaceInFront(
            IReadOnlyList<CityCrowdVisitorSpec> source, IReadOnlyList<CityCordonSegment> cordons, CityMazeCatalog catalog)
        {
            var people = new List<CityCrowdVisitorSpec>(source.Count);
            foreach (CityCrowdVisitorSpec visitor in source)
            {
                float best = float.MaxValue;
                float bestX = 0f;
                float bestZ = 0f;
                foreach (CityCordonSegment rope in cordons)
                {
                    rope.ClosestPoint(visitor.X, visitor.Z, out float cx, out float cz);
                    float nearX = cx - visitor.X;
                    float nearZ = cz - visitor.Z;
                    if (nearX * nearX + nearZ * nearZ > 64f)
                    {
                        continue;
                    }
                    float dx = rope.BX - rope.AX;
                    float dz = rope.BZ - rope.AZ;
                    float length = (float)Math.Sqrt(dx * dx + dz * dz);
                    if (length < 0.001f)
                    {
                        continue;
                    }
                    for (int step = -12; step <= 12; step++)
                    {
                        rope.ClosestPoint(cx + dx / length * step * 0.35f, cz + dz / length * step * 0.35f,
                            out float rx, out float rz);
                        CityPlazaEnclosure.DistanceToRoute(catalog, rx, rz, out _, out float pathX, out float pathZ);
                        float nx = pathX - rx;
                        float nz = pathZ - rz;
                        float distance = (float)Math.Sqrt(nx * nx + nz * nz);
                        if (distance < 0.001f)
                        {
                            continue;
                        }
                        float x = rx + nx / distance * (CordonClearance + 0.02f);
                        float z = rz + nz / distance * (CordonClearance + 0.02f);
                        float score = (x - visitor.X) * (x - visitor.X) + (z - visitor.Z) * (z - visitor.Z);
                        if (score >= best || !HasClearance(x, z, cordons) || !ClearOfPeople(x, z, people))
                        {
                            continue;
                        }
                        if (CityPlazaEnclosure.DistanceToRoute(catalog, x, z, out _, out _, out _) < RouteClearance
                            || !ClearOfMonuments(x, z, catalog) || !ClearOfQueueOpenings(x, z, catalog))
                        {
                            continue;
                        }
                        best = score;
                        bestX = x;
                        bestZ = z;
                    }
                }
                if (best == float.MaxValue)
                {
                    throw new InvalidOperationException($"No safe front-of-cordon position for visitor {visitor.X},{visitor.Z}.");
                }
                people.Add(visitor.WithPosition(bestX, bestZ));
            }
            return people.AsReadOnly();
        }

        public static IReadOnlyList<CityStreetBlocker> StageQueues(CityMazeCatalog catalog)
        {
            var blockers = new List<CityStreetBlocker>(catalog.StreetBlockers.Count);
            foreach (CityStreetBlocker queue in catalog.StreetBlockers)
            {
                if (queue.Kind != CityBlockerKind.CrowdQueue)
                {
                    blockers.Add(queue);
                    continue;
                }
                float split = CrossSection(catalog, queue, 0f, out float approach);
                float front = queue.ClearsWithEarmuffs ? approach : FrontOfPlaza(queue);
                var people = new List<CityCrowdVisitorSpec>();
                for (int i = 0; i < queue.WaitingPeople.Count; i++)
                {
                    CityCrowdVisitorSpec visitor = queue.WaitingPeople[i];
                    if (queue.ClearsWithEarmuffs)
                    {
                        float z = front * (CordonClearance + 0.06f + (i / 2) * 0.92f);
                        float center = CrossSection(catalog, queue, z, out _);
                        float side = i % 2 == 0 ? -1f : 1f;
                        people.Add(visitor.WithQueuePosition(center + side * 0.44f, z, side));
                        continue;
                    }
                    float best = float.MaxValue;
                    CityCrowdVisitorSpec placed = visitor;
                    for (int depth = 0; depth <= 36; depth++)
                    {
                        float z = front * (CordonClearance + 0.06f + depth * 0.16f);
                        for (int step = -20; step <= 20; step++)
                        {
                            float x = visitor.X + step * 0.25f;
                            float extent = Math.Max(queue.HalfWidth, queue.HalfDepth) - 0.25f;
                            if (Math.Abs(x) > extent)
                            {
                                continue;
                            }
                            ToWorld(queue, x, z, out float wx, out float wz);
                            float score = step * step * 0.0625f + depth * depth * 0.0256f;
                            if (score >= best || !HasClearance(wx, wz, catalog.PlazaCordons, MinimumCordonClearance))
                            {
                                continue;
                            }
                            if (!ClearOfPeople(x, z, people) || !ClearOfPeople(wx, wz, catalog.PlazaEnclosure))
                            {
                                continue;
                            }
                            if (!ClearOfFullRoute(wx, wz, catalog) || !ClearOfQueueOpenings(wx, wz, catalog, queue.Id, true))
                            {
                                continue;
                            }
                            best = score;
                            placed = visitor.WithPosition(x, z);
                        }
                    }
                    if (best == float.MaxValue)
                    {
                        throw new InvalidOperationException("No safe fixed queue position: " + queue.Id);
                    }
                    people.Add(placed);
                }
                blockers.Add(queue.WithQueueStaging(people.AsReadOnly(), queue.ClearsWithEarmuffs ? split : 0f));
            }
            return blockers.AsReadOnly();
        }

        private static float FrontOfPlaza(CityStreetBlocker queue)
        {
            bool acrossX = queue.HalfWidth >= queue.HalfDepth;
            return acrossX ? (queue.CenterZ < 40.5f ? 1f : -1f) : (queue.CenterX < 0f ? 1f : -1f);
        }

        private static float CrossSection(CityMazeCatalog catalog, CityStreetBlocker queue, float normal,
            out float approach)
        {
            bool acrossX = queue.HalfWidth >= queue.HalfDepth;
            float plane = (acrossX ? queue.CenterZ : queue.CenterX) + normal;
            float best = float.MaxValue;
            float center = 0f;
            approach = FrontOfPlaza(queue);
            for (int i = 25; i + 1 < catalog.GoldenPath.Count; i++)
            {
                var a = catalog.GoldenPath[i];
                var b = catalog.GoldenPath[i + 1];
                float an = acrossX ? a.Z : a.X;
                float bn = acrossX ? b.Z : b.X;
                if (Math.Abs(bn - an) < 0.001f)
                {
                    continue;
                }
                float t = (plane - an) / (bn - an);
                if (t < 0f || t > 1f)
                {
                    continue;
                }
                float local = acrossX ? a.X + (b.X - a.X) * t - queue.CenterX
                    : -(a.Z + (b.Z - a.Z) * t - queue.CenterZ);
                if (Math.Abs(local) >= best)
                {
                    continue;
                }
                best = Math.Abs(local);
                center = local;
                approach = bn > an ? -1f : 1f;
            }
            return center;
        }

        private static void ToWorld(CityStreetBlocker queue, float x, float z, out float wx, out float wz)
        {
            bool acrossX = queue.HalfWidth >= queue.HalfDepth;
            wx = queue.CenterX + (acrossX ? x : z);
            wz = queue.CenterZ + (acrossX ? z : -x);
        }

        public static bool HasClearance(float x, float z, IReadOnlyList<CityCordonSegment> cordons, float clearance = CordonClearance)
        {
            foreach (CityCordonSegment rope in cordons)
            {
                rope.ClosestPoint(x, z, out float cx, out float cz);
                float dx = x - cx;
                float dz = z - cz;
                if (dx * dx + dz * dz < clearance * clearance)
                {
                    return false;
                }
            }
            return true;
        }

        private static bool ClearOfQueueOpenings(float x, float z, CityMazeCatalog catalog, string ignoreId = null, bool movingOnly = false)
        {
            foreach (CityStreetBlocker queue in catalog.StreetBlockers)
            {
                if (queue.Id == ignoreId || (movingOnly && !queue.ClearsWithEarmuffs))
                {
                    continue;
                }
                if (queue.Kind != CityBlockerKind.CrowdQueue || !queue.IsPresentInStage(CityStoryStage.GoingToTheater))
                {
                    continue;
                }
                float span = Math.Max(queue.HalfWidth, queue.HalfDepth) + CityBlockerGeometry.CrowdPartingDistance;
                bool acrossX = queue.HalfWidth >= queue.HalfDepth;
                float localX = acrossX ? x - queue.CenterX : -(z - queue.CenterZ);
                float localZ = acrossX ? z - queue.CenterZ : x - queue.CenterX;
                float front = queue.ClearsWithEarmuffs ? 0f : FrontOfPlaza(queue);
                float depth = CordonClearance + 0.06f;
                if (queue.ClearsWithEarmuffs)
                {
                    float crossing = CrossSection(catalog, queue, 0f, out front);
                    depth += Math.Max(0, (queue.WaitingPeople.Count - 1) / 2) * 0.92f;
                    if (Math.Abs(localX - crossing) < 1.5f && localZ * front > -0.9f && localZ * front < depth + 0.82f)
                    {
                        return false;
                    }
                }
                else if (Math.Abs(localX) < span && localZ * front > depth - 0.82f && localZ * front < depth + 0.82f)
                {
                    return false;
                }
                var sweep = new CityCordonSegment(queue.CenterX - (acrossX ? span : 0f),
                    queue.CenterZ - (acrossX ? 0f : span), queue.CenterX + (acrossX ? span : 0f),
                    queue.CenterZ + (acrossX ? 0f : span));
                sweep.ClosestPoint(x, z, out float cx, out float cz);
                float dx = x - cx;
                float dz = z - cz;
                if (dx * dx + dz * dz < 1f)
                {
                    return false;
                }
            }
            return true;
        }

        private static bool ClearOfFullRoute(float x, float z, CityMazeCatalog catalog)
        {
            for (int i = 0; i + 1 < catalog.GoldenPath.Count; i++)
            {
                var a = catalog.GoldenPath[i];
                var b = catalog.GoldenPath[i + 1];
                new CityCordonSegment(a.X, a.Z, b.X, b.Z).ClosestPoint(x, z, out float cx, out float cz);
                float dx = x - cx;
                float dz = z - cz;
                if (dx * dx + dz * dz < 0.9f * 0.9f)
                {
                    return false;
                }
            }
            return true;
        }

        private static bool ClearOfPeople(float x, float z, IReadOnlyList<CityCrowdVisitorSpec> people)
        {
            foreach (CityCrowdVisitorSpec other in people)
            {
                float dx = x - other.X;
                float dz = z - other.Z;
                if (dx * dx + dz * dz < 0.82f * 0.82f)
                {
                    return false;
                }
            }
            return true;
        }

        private static bool ClearOfMonuments(float x, float z, CityMazeCatalog catalog)
        {
            return Outside(x, z, catalog.FountainX, catalog.FountainZ, catalog.FountainRadius + 0.42f)
                && Outside(x, z, catalog.WestStatueX, catalog.StatueZ, catalog.StatueRadius + 0.42f)
                && Outside(x, z, catalog.EastStatueX, catalog.StatueZ, catalog.StatueRadius + 0.42f);
        }

        private static bool Outside(float x, float z, float cx, float cz, float radius)
        {
            float dx = x - cx;
            float dz = z - cz;
            return dx * dx + dz * dz >= radius * radius;
        }
    }
}
