using System;
using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    [TestFixture]
    public sealed class CityBarrierProgressionTests
    {
        [Test]
        public void RemotePulse_OnlyOpensTheNextBarrier_NotAllEligibleStreets()
        {
            var run = new CityRun();
            var pilot = new CityQaPilot();
            while (run.Phase == CityPhase.Opening)
            {
                run.Step(pilot.Decide(run, 0.05f), 0.05f);
            }

            run.Step(new CityInputFrame(0f, 0f, true, false), 0.05f);
            for (int i = 0; i < 6; i++)
            {
                run.Step(default, 0.05f);
            }

            Assert.AreEqual("blk_portal_home_east", run.NextBarrierId);
            int openCount = 0;
            for (int i = 0; i < run.Catalog.StreetBlockers.Count; i++)
            {
                if (run.GetBlockerOpenFactor(i) <= 0f)
                {
                    continue;
                }

                openCount++;
                Assert.AreEqual(run.NextBarrierId, run.Catalog.StreetBlockers[i].Id);
            }

            Assert.AreEqual(1, openCount);
            Assert.AreEqual(0, run.PassedBarrierCount, "A pulse from far away cannot count as a crossing.");
        }

        [Test]
        public void ProgressionRequiresFullCrossingInTheForwardDirection()
        {
            var progression = new CityBarrierProgression(CityMazeCatalog.CreateDefault());
            Assert.AreEqual("blk_portal_home_east", progression.NextBarrierId);
            Assert.IsFalse(progression.TryAdvance(-12f, 12.6f, -10.4f, 12.6f, CityStoryStage.GoingToCasa1),
                "Center crossing is not enough; feet/body must clear the far edge.");
            Assert.IsFalse(progression.TryAdvance(-12f, 20f, -9f, 20f, CityStoryStage.GoingToCasa1),
                "Crossing an unrelated street must not advance the next barrier.");
            Assert.IsFalse(progression.TryAdvance(-9f, 12.6f, -12f, 12.6f, CityStoryStage.GoingToCasa1));
            Assert.IsTrue(progression.TryAdvance(-12f, 12.6f, -9f, 12.6f, CityStoryStage.GoingToCasa1));
            Assert.AreEqual("blk_route_01_car", progression.NextBarrierId);
            Assert.AreEqual(1, progression.PassedCount);
            progression.Reset();
            Assert.AreEqual(0, progression.PassedCount);
            Assert.AreEqual("blk_portal_home_east", progression.NextBarrierId);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void CompleteRun_AdvancesAll24PassagesInOrder_AndConsumesEachPulse(int hz)
        {
            var run = new CityRun();
            var pilot = new CityQaPilot(auditGates: true);
            int previousPassed = 0;
            float dt = 1f / hz;
            for (int step = 0; step < 300 * hz && run.Phase != CityPhase.Complete; step++)
            {
                run.Step(pilot.Decide(run, dt), dt);
                Assert.LessOrEqual(run.PassedBarrierCount - previousPassed, 1);
                Assert.GreaterOrEqual(run.PassedBarrierCount, previousPassed);
                if (run.PassedBarrierCount > previousPassed)
                {
                    Assert.IsFalse(run.IsEarmuffActive, "A completed passage must consume its pulse.");
                    for (int gate = 0; gate < run.Catalog.StreetBlockers.Count; gate++)
                    {
                        Assert.AreEqual(0f, run.GetBlockerOpenFactor(gate), "The next gate needs a new activation.");
                    }
                }
                previousPassed = run.PassedBarrierCount;
                int openCount = 0;
                for (int i = 0; i < run.Catalog.StreetBlockers.Count; i++)
                {
                    if (run.GetBlockerOpenFactor(i) > 0f)
                    {
                        openCount++;
                        Assert.AreEqual(run.NextBarrierId, run.Catalog.StreetBlockers[i].Id);
                    }
                }

                Assert.LessOrEqual(openCount, 1, "One pulse must never open the entire maze.");
            }

            Assert.IsEmpty(pilot.AuditFailure);
            Assert.IsTrue(pilot.VerifiedEarmuffTimeout, "Audit must exercise an unused pulse and its recharge before the successful route.");
            Assert.AreEqual(CityPhase.Complete, run.Phase, run.NextBarrierId);
            Assert.AreEqual(24, run.PassedBarrierCount);
            Assert.GreaterOrEqual(run.EarmuffActivationsCount, run.TotalBarrierCount);
            Assert.AreEqual(run.TotalBarrierCount, run.PassedBarrierCount);
            Assert.IsEmpty(run.NextBarrierId);
        }

        [Test]
        public void ApprovedCuts_RemoveOnlyTheThreeRedundantGates_AndKeepTheirSidewalkProps()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            foreach (string removed in new[] { "blk_portal_outer_east_south", "blk_portal_outer_east_north", "blk_portal_outer_west_north" })
            {
                Assert.IsFalse(System.Linq.Enumerable.Any(catalog.StreetBlockers, b => b.Id == removed));
            }

            foreach (string decoration in new[] { "outer_east_south_crates", "outer_east_north_crates", "outer_west_north_crates" })
            {
                CityStreetPropPlacement prop = System.Linq.Enumerable.First(catalog.StreetProps, p => p.Id == decoration);
                Assert.AreEqual(CityStreetPropKind.WoodenCrateCluster, prop.Kind);
                Assert.Greater(Math.Abs(prop.X), 22f, "Removed gates must not obstruct the street as decorative props.");
            }
        }

        [Test]
        public void PlazaBarriers_AreAtLeast90PercentPeopleQueues()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            int plazaCount = 0;
            int peopleCount = 0;
            foreach (CityStreetBlocker barrier in catalog.StreetBlockers)
            {
                if (barrier.CenterZ < 32f && barrier.District != CityDistrict.TownHallPlaza)
                {
                    continue;
                }

                plazaCount++;
                if (barrier.Kind == CityBlockerKind.CrowdQueue || barrier.Kind == CityBlockerKind.CrowdCluster)
                {
                    peopleCount++;
                }
            }

            Assert.Greater(plazaCount, 0);
            Assert.GreaterOrEqual((float)peopleCount / plazaCount, 0.90f);
        }
    }
}
