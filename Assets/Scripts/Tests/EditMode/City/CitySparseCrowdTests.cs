using System;
using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    public sealed class CitySparseCrowdTests
    {
        [Test]
        public void EveryVisibleVisitorClearsEveryVisibleCordonIncludingOtherQueues()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            for (int step = 0; step <= 4; step++)
            {
                var ropes = new List<CityCordonSegment>(catalog.PlazaCordons);
                var people = new List<CityCrowdVisitorSpec>(catalog.PlazaEnclosure);
                foreach (var queue in catalog.StreetBlockers)
                {
                    if (queue.Kind != CityBlockerKind.CrowdQueue || !queue.IsPresentInStage(CityStoryStage.GoingToTheater))
                    {
                        continue;
                    }
                    float open = queue.CanOpenInStage(CityStoryStage.GoingToTheater) ? step * 0.25f : 0f;
                    bool acrossX = queue.HalfWidth >= queue.HalfDepth;
                    for (int half = 0; half < 2; half++)
                    {
                        var rope = CityBlockerGeometry.GetQueueCordonLocal(queue, open, half);
                        ropes.Add(new CityCordonSegment(queue.CenterX + (acrossX ? rope.AX : rope.AZ),
                            queue.CenterZ + (acrossX ? rope.AZ : -rope.AX),
                            queue.CenterX + (acrossX ? rope.BX : rope.BZ),
                            queue.CenterZ + (acrossX ? rope.BZ : -rope.BX)));
                    }
                    for (int body = 0; body < queue.WaitingPeople.Count; body++)
                    {
                        CityBlockerGeometry.GetBody(queue, 1f, open, body, out float x, out float z, out _, out _);
                        people.Add(queue.WaitingPeople[body].WithPosition(x, z));
                    }
                }
                foreach (var person in people)
                {
                    Assert.IsTrue(CityCrowdStaging.HasClearance(person.X, person.Z, ropes,
                        CityCrowdStaging.MinimumCordonClearance), $"open{step}: {person.X},{person.Z}");
                }
            }
        }

        [Test]
        public void QueueVisitorsClearFixedCordonsThroughTheWholeOpeningMotion()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            foreach (var spec in catalog.StreetBlockers)
            {
                if (spec.Kind != CityBlockerKind.CrowdQueue || !spec.IsPresentInStage(CityStoryStage.GoingToTheater))
                {
                    continue;
                }
                for (int step = 0; step <= (spec.ClearsWithEarmuffs ? 4 : 0); step++)
                {
                    for (int body = 0; body < spec.WaitingPeople.Count; body++)
                    {
                        CityBlockerGeometry.GetBody(spec, 1f, step * 0.25f, body,
                            out float x, out float z, out _, out _);
                        Assert.IsTrue(CityCrowdStaging.HasClearance(x, z, catalog.PlazaCordons, CityCrowdStaging.MinimumCordonClearance),
                            $"{spec.Id} person{body} open{step}: {x},{z}");
                    }
                }
            }
        }

        [Test]
        public void VisitorsAreSeparatedFromCordonsWithoutLosingTheirIdentityOrPopulation()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            Assert.AreEqual(116, catalog.PlazaEnclosure.Count);
            foreach (var person in catalog.PlazaEnclosure)
            {
                Assert.IsTrue(CityCrowdStaging.HasClearance(person.X, person.Z, catalog.PlazaCordons),
                    $"Spectator at {person.X},{person.Z} intersects a rope.");
            }
            foreach (var blocker in catalog.StreetBlockers)
            {
                foreach (var person in blocker.WaitingPeople)
                {
                    Assert.GreaterOrEqual(Math.Abs(person.Z), CityCrowdStaging.CordonClearance);
                    var moved = person.WithPosition(person.X + 1f, person.Z);
                    Assert.AreEqual(person.Yaw, moved.Yaw);
                    Assert.AreEqual(person.Scale, moved.Scale);
                    Assert.AreEqual(person.Variation, moved.Variation);
                }
            }
        }

        [Test]
        public void CordonsSimplifyGridStairsWithoutJoiningSeparateRuns()
        {
            var source = new List<CityCordonSegment>();
            for (int i = 0; i < 5; i++)
            {
                float a = i * 0.35f;
                source.Add(new CityCordonSegment(a, a, a + 0.35f, a));
                source.Add(new CityCordonSegment(a + 0.35f, a, a + 0.35f, a + 0.35f));
            }
            source.Add(new CityCordonSegment(10f, 10f, 11f, 10f));
            var result = CityCordonLayout.Simplify(source, 0.26f);
            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(0f, result[0].AX);
            Assert.AreEqual(1.75f, result[0].BX, 0.0001f);
            Assert.AreEqual(10f, result[1].AX);
        }

        [Test]
        public void CordonClosestPointUsesActualSegmentAndClampsAtBothEnds()
        {
            var rope = new CityCordonSegment(2f, 3f, 6f, 3f);
            rope.ClosestPoint(4f, 5f, out float x, out float z);
            Assert.AreEqual(4f, x);
            Assert.AreEqual(3f, z);
            rope.ClosestPoint(0f, 3f, out x, out z);
            Assert.AreEqual(2f, x);
            rope.ClosestPoint(9f, 3f, out x, out z);
            Assert.AreEqual(6f, x);
        }

        [Test]
        public void QueueCordonsMeetWhenClosedAndLeaveTheIntendedPassageWhenOpen()
        {
            foreach (var spec in CityMazeCatalog.CreateDefault().StreetBlockers)
            {
                if (spec.Kind != CityBlockerKind.CrowdQueue)
                {
                    continue;
                }
                var left = CityBlockerGeometry.GetQueueCordonLocal(spec, 0f, 0);
                var right = CityBlockerGeometry.GetQueueCordonLocal(spec, 0f, 1);
                Assert.AreEqual(left.BX, right.AX);
                left = CityBlockerGeometry.GetQueueCordonLocal(spec, 1f, 0);
                right = CityBlockerGeometry.GetQueueCordonLocal(spec, 1f, 1);
                Assert.AreEqual(2f * CityBlockerGeometry.CrowdPartingDistance, right.AX - left.BX, 0.0001f);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(7)]
        [TestCase(40)]
        public void DistributedSelectionKeepsTheBudgetAndOriginalVisitors(int count)
        {
            var source = new List<CityCrowdVisitorSpec>();
            for (int i = 0; i < count; i++)
            {
                source.Add(new CityCrowdVisitorSpec(i, i % 3, i * 17f, i));
            }
            int target = (count + 1) / 2;
            var selected = CityOrganicCrowdLayout.SelectDistributed(source, target);
            var repeated = CityOrganicCrowdLayout.SelectDistributed(source, target);
            Assert.AreEqual(target, selected.Count);
            var positions = new HashSet<float>();
            for (int i = 0; i < selected.Count; i++)
            {
                Assert.AreEqual(selected[i].X, repeated[i].X);
                Assert.IsTrue(positions.Add(selected[i].X));
                Assert.AreEqual(source[(int)selected[i].X].Yaw, selected[i].Yaw);
            }
            if (count > 2)
            {
                Assert.IsTrue(positions.Contains(0f));
                Assert.IsTrue(positions.Contains(count - 1f));
            }
        }

        [Test]
        public void PlazaUsesFewerPeopleAndPreservesDifferentWaitingPoses()
        {
            var people = CityMazeCatalog.CreateDefault().PlazaEnclosure;
            Assert.AreEqual(116, people.Count, "Half of the previous231 enclosure visitors, rounded up.");
            var catalog = CityMazeCatalog.CreateDefault();
            int queueCount = 0;
            foreach (var blocker in catalog.StreetBlockers)
            {
                queueCount += blocker.WaitingPeople.Count;
            }
            Assert.AreEqual(35, queueCount);
            Assert.AreEqual(151, people.Count + queueCount);
            Assert.Greater(catalog.PlazaCordons.Count, 20);
            Assert.Greater(people.Count, 50, "The waiting audience must not disappear.");
            var variations = new HashSet<int>();
            foreach (var person in people)
            {
                variations.Add(person.Variation % 8);
            }
            Assert.GreaterOrEqual(variations.Count, 6);
        }

        [Test]
        public void QueueCollisionBodiesFollowTheSameSingleRowAsTheVisiblePeople()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            foreach (var spec in catalog.StreetBlockers)
            {
                if (spec.Kind != CityBlockerKind.CrowdQueue)
                {
                    continue;
                }
                bool acrossX = spec.HalfWidth >= spec.HalfDepth;
                float span = 2f * Math.Max(spec.HalfWidth, spec.HalfDepth);
                float depth = 2f * Math.Min(spec.HalfWidth, spec.HalfDepth);
                var people = spec.WaitingPeople;
                Assert.AreEqual(people.Count + 2, CityBlockerGeometry.GetBodyCount(spec));
                for (int i = 0; i < people.Count; i++)
                {
                    CityBlockerGeometry.GetBody(spec, 1f, 0f, i, out float x, out float z, out float hw, out float hd);
                    Assert.AreEqual(spec.CenterX + (acrossX ? people[i].X : people[i].Z), x, 0.0001f);
                    Assert.AreEqual(spec.CenterZ + (acrossX ? people[i].Z : -people[i].X), z, 0.0001f);
                    Assert.AreEqual(CityCrowdVisitorSpec.BodyRadius, hw);
                    Assert.AreEqual(CityCrowdVisitorSpec.BodyRadius, hd);
                }
            }
        }
    }
}
