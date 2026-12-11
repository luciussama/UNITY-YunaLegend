using System;
using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    [TestFixture]
    public sealed class CityRouteGuidanceTests
    {
        [Test]
        public void RevisitedStreet_FollowsTheCurrentAct_NotTheNearestPointFromAnotherAct()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            var guide = new CityRouteGuidance(catalog);
            guide.Update(6.2f, 15.6f, CityStoryStage.GoingToCasa2, 11);
            Assert.AreEqual(11, guide.WaypointIndex, "After Casa1, follow the southern leg, not its earlier northern approach.");
            guide.Update(6.2f, 12.6f, CityStoryStage.GoingToCasa2, 11);
            Assert.AreEqual(11, guide.WaypointIndex, "A street near future waypoint15 cannot skip the southeast loop.");
            guide.Update(6.2f, -0.1f, CityStoryStage.GoingToCasa2, 12);
            Assert.AreEqual(12, guide.WaypointIndex);

            guide.Update(-10.2f, 22.8f, CityStoryStage.GoingToTheater, 25);
            Assert.AreEqual(25, guide.WaypointIndex);
            guide.Reset();
            Assert.AreEqual(0, guide.WaypointIndex);
        }

        [Test]
        public void GuidanceCannotRunPastTheCurrentBarrierOrSkipAnUnreachedCorner()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            var guide = new CityRouteGuidance(catalog);
            guide.Update(-15.4f, 12.6f, CityStoryStage.GoingToCasa1, 1);
            guide.Update(-6.2f, 12.6f, CityStoryStage.GoingToCasa1, 1);
            Assert.AreEqual(1, guide.WaypointIndex);
            guide.Update(-6.2f, 12.6f, CityStoryStage.GoingToCasa1, 2);
            Assert.AreEqual(2, guide.WaypointIndex);
            guide.Update(6.2f, 9.4f, CityStoryStage.GoingToCasa1, 5);
            Assert.AreEqual(2, guide.WaypointIndex, "Proximity to a later corner alone never selects it.");
        }

        [TestCase(2, -6.2f, 8.5f, 1280f / 720f)]
        [TestCase(7, -1.8f, 12.6f, 1280f / 720f)]
        [TestCase(26, -20.2f, 31.5f, 1280f / 720f)]
        [TestCase(2, -6.2f, 8.5f, 390f / 844f)]
        [TestCase(7, -1.8f, 12.6f, 390f / 844f)]
        [TestCase(26, -20.2f, 31.5f, 390f / 844f)]
        [TestCase(2, -6.2f, 8.5f, 844f / 390f)]
        [TestCase(7, -1.8f, 12.6f, 844f / 390f)]
        [TestCase(26, -20.2f, 31.5f, 844f / 390f)]
        public void PilotPassages_SelectAVisibleExistingLocalLantern(int waypoint, float x, float z, float aspect)
        {
            var catalog = CityMazeCatalog.CreateDefault();
            int index = CityRouteLightPolicy.FindLantern(catalog, waypoint, x, z, aspect);
            Assert.That(index, Is.InRange(0, catalog.StreetLanterns.Count - 1));
            CityWaypoint lamp = catalog.StreetLanterns[index];
            float dx = lamp.X - x;
            float dz = lamp.Z - z;
            Assert.LessOrEqual(dx * dx + dz * dz, 100f);
            Assert.IsTrue(CityCameraFraming.IsPointVisible(lamp.X,
                catalog.GetGroundElevation(lamp.X, lamp.Z) + 3.62f, lamp.Z,
                CityCameraFraming.Evaluate(x, z, aspect, false, 0f), aspect));
        }

        [TestCase(390f / 844f)]
        [TestCase(1280f / 720f)]
        public void CameraProjection_AcceptsLookTarget_AndRejectsPointsBehindOrFarOutside(float aspect)
        {
            CityCameraPose pose = CityCameraFraming.Evaluate(-6.2f, 8.5f, aspect, false, 0f);
            Assert.IsTrue(CityCameraFraming.IsPointVisible(pose.LookAtX, pose.LookAtY, pose.LookAtZ, pose, aspect));
            Assert.IsFalse(CityCameraFraming.IsPointVisible(pose.CameraX - 6f, pose.CameraY + 8f, pose.CameraZ - 12f, pose, aspect));
            Assert.IsFalse(CityCameraFraming.IsPointVisible(100f, 0f, 8.5f, pose, aspect));
        }

        [Test]
        public void PilotScope_IsLimitedToTheApprovedCarCartAndQueue_WithoutRepeatingTheCartInAct2()
        {
            Assert.IsTrue(CityRouteLightPolicy.IsPilotPassage("blk_route_01_car", CityStoryStage.GoingToCasa1));
            Assert.IsTrue(CityRouteLightPolicy.IsPilotPassage("blk_route_02_cart", CityStoryStage.GoingToCasa1));
            Assert.IsTrue(CityRouteLightPolicy.IsPilotPassage("blk_portal_plaza_entry", CityStoryStage.GoingToTheater));
            Assert.IsFalse(CityRouteLightPolicy.IsPilotPassage("blk_route_02_cart", CityStoryStage.GoingToCasa2));
            Assert.IsFalse(CityRouteLightPolicy.IsPilotPassage("blk_route_06_crowd", CityStoryStage.GoingToTheater));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void CompleteRoute_GuidanceRemainsInsideTheCurrentAct(int hz)
        {
            var run = new CityRun();
            var pilot = new CityQaPilot();
            float dt = 1f / hz;
            for (int i = 0; i < 300 * hz && run.Phase != CityPhase.Complete; i++)
            {
                run.Step(pilot.Decide(run, dt), dt);
                int first = run.StoryStage == CityStoryStage.GoingToCasa1 ? 0
                    : run.StoryStage == CityStoryStage.GoingToCasa2 ? 10 : 24;
                int last = run.StoryStage == CityStoryStage.GoingToCasa1 ? 9
                    : run.StoryStage == CityStoryStage.GoingToCasa2 ? 23 : run.Catalog.GoldenPath.Count - 1;
                Assert.That(run.GuidanceWaypointIndex, Is.InRange(first, last));
            }

            Assert.AreEqual(CityPhase.Complete, run.Phase);
            Assert.AreEqual(run.Catalog.GoldenPath.Count - 1, run.GuidanceWaypointIndex,
                "Guidance must actually reach the destination, not remain stuck at an earlier corner.");
        }
    }
}
