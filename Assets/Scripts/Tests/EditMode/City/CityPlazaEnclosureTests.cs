using System;
using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    public sealed class CityPlazaEnclosureTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void EnclosedRoute_CompletesAll24Passages_WithPhysicalPeopleBoundaries(int hz)
        {
            var run = new CityRun();
            var pilot = new CityQaPilot(true);
            float dt = 1f / hz;
            for (int i = 0; i < 300 * hz && run.Phase != CityPhase.Complete && pilot.AuditFailure.Length == 0; i++)
            {
                run.Step(pilot.Decide(run, dt), dt);
                if (run.StoryStage == CityStoryStage.GoingToTheater && run.PlayerZ > 32.8f)
                {
                    Assert.Less(CityPlazaEnclosure.DistanceToRoute(run.Catalog, run.PlayerX, run.PlayerZ,
                        out _, out _, out _), 1.85f, "Player escaped the visible route enclosure.");
                }
            }
            Assert.IsEmpty(pilot.AuditFailure);
            Assert.AreEqual(CityPhase.Complete, run.Phase,
                $"Stopped at {run.PlayerX},{run.PlayerZ}, wp={pilot.CurrentWaypointIndex}, {run.LastMovementBlockerId}");
            Assert.AreEqual(24, run.PassedBarrierCount);
        }

        [Test]
        public void OpenAreaAroundWestStatue_IsInaccessible_AndThePocketCannotBeSkipped()
        {
            CityRun run = ReachTheaterAct();
            Assert.IsFalse(CanReach(run, -17.6f, 42.6f, -20.0f, 44.0f),
                "The large empty western plaza area from the user's capture must not be reachable.");
            Assert.IsFalse(CanReach(run, -17.4f, 36.2f, -17.4f, 38.4f),
                "Adjacent return legs must not allow skipping the pocket and its cart.");
        }

        [Test]
        public void EveryReachablePlazaComponent_StaysInsideTheIntendedPaths()
        {
            CityRun run = ReachTheaterAct();
            var audited = new HashSet<int>();
            for (int i = 26; i < run.Catalog.GoldenPath.Count; i++)
            {
                CityWaypoint point = run.Catalog.GoldenPath[i];
                int key = (int)Math.Round((point.Z - 32.3f) / 0.2f) * 211
                    + (int)Math.Round((point.X + 21f) / 0.2f);
                if (audited.Contains(key) || run.IsPenetratingSolidObstacle(point.X, point.Z, CityRun.PlayerRadius))
                {
                    continue;
                }
                foreach (int cell in ReachableCells(run, point.X, point.Z))
                {
                    audited.Add(cell);
                    float x = -21f + cell % 211 * 0.2f;
                    float z = 32.3f + cell / 211 * 0.2f;
                    float distance = CityPlazaEnclosure.DistanceToRoute(run.Catalog, x, z, out _, out _, out _);
                    Assert.LessOrEqual(distance, 1.85f, $"Unconfined plaza cell at {x},{z}.");
                }
            }
            Assert.Greater(audited.Count, 500, "Audit must cover the route, not just a small start pocket.");
        }

        [Test]
        public void OrganicQueue_HasMoreSpaceDifferentHeadingsAndIndependentPhases()
        {
            var people = CityOrganicCrowdLayout.CreateQueue(12f, 2.4f, 741);
            var repeated = CityOrganicCrowdLayout.CreateQueue(12f, 2.4f, 741);
            Assert.Less(people.Count, 40, "Avoid the previous dense grid of clones.");
            var headings = new HashSet<int>();
            var phases = new HashSet<int>();
            var scales = new HashSet<int>();
            float minDistance = float.MaxValue;
            for (int i = 0; i < people.Count; i++)
            {
                Assert.AreEqual(people[i].X, repeated[i].X);
                Assert.AreEqual(people[i].Yaw, repeated[i].Yaw);
                headings.Add((int)people[i].Yaw);
                phases.Add((int)(people[i].Phase * 100f));
                scales.Add((int)(people[i].Scale * 1000f));
                for (int j = 0; j < i; j++)
                {
                    float dx = people[i].X - people[j].X;
                    float dz = people[i].Z - people[j].Z;
                    minDistance = Math.Min(minDistance, (float)Math.Sqrt(dx * dx + dz * dz));
                }
            }
            Assert.Greater(minDistance, 0.65f);
            Assert.Greater(headings.Count, 10);
            Assert.Greater(phases.Count, 10);
            Assert.Greater(scales.Count, 10);
        }

        private static CityRun ReachTheaterAct()
        {
            var run = new CityRun();
            var pilot = new CityQaPilot();
            for (int i = 0; i < 10000 && run.StoryStage != CityStoryStage.GoingToTheater; i++)
            {
                run.Step(pilot.Decide(run, 0.05f), 0.05f);
            }
            Assert.AreEqual(CityStoryStage.GoingToTheater, run.StoryStage);
            return run;
        }

        private static bool CanReach(CityRun run, float startX, float startZ, float goalX, float goalZ)
        {
            int gx = (int)Math.Round((goalX + 21f) / 0.2f);
            int gz = (int)Math.Round((goalZ - 32.3f) / 0.2f);
            foreach (int cell in ReachableCells(run, startX, startZ))
            {
                if (Math.Abs(cell % 211 - gx) <= 1 && Math.Abs(cell / 211 - gz) <= 1)
                {
                    return true;
                }
            }
            return false;
        }

        private static HashSet<int> ReachableCells(CityRun run, float startX, float startZ)
        {
            const float step = 0.2f;
            const int width = 211;
            const int height = 102;
            var visited = new HashSet<int>();
            var queue = new Queue<int>();
            int sx = (int)Math.Round((startX + 21f) / step);
            int sz = (int)Math.Round((startZ - 32.3f) / step);
            queue.Enqueue(sz * width + sx);
            visited.Add(sz * width + sx);
            while (queue.Count > 0)
            {
                int key = queue.Dequeue();
                int x = key % width;
                int z = key / width;
                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        int nz = z + dz;
                        if (nx < 0 || nx >= width || nz < 0 || nz >= height)
                        {
                            continue;
                        }
                        int next = nz * width + nx;
                        if (visited.Contains(next))
                        {
                            continue;
                        }
                        if (!run.IsPenetratingSolidObstacle(-21f + nx * step, 32.3f + nz * step, CityRun.PlayerRadius, 0.005f))
                        {
                            visited.Add(next);
                            queue.Enqueue(next);
                        }
                    }
                }
            }
            return visited;
        }
    }
}
