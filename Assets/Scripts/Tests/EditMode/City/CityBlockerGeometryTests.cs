using System;
using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    [TestFixture]
    public sealed class CityBlockerGeometryTests
    {
        [Test]
        public void VintageCarsAndFlowerCarts_NormalizedFootprintsMatchNativeModelAspectRatio()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            int checkedModels = 0;

            for (int i = 0; i < catalog.StreetBlockers.Count; i++)
            {
                CityStreetBlocker spec = catalog.StreetBlockers[i];
                if (spec.Kind != CityBlockerKind.VintageCar && spec.Kind != CityBlockerKind.FlowerCart)
                {
                    continue;
                }

                checkedModels++;
                float scale = CityBlockerGeometry.GetUniformModelScale(spec);
                Assert.That(scale, Is.GreaterThan(0.5f), spec.Id + " scale must be positive.");

                float nativeLength = spec.Kind == CityBlockerKind.VintageCar
                    ? CityBlockerGeometry.CarNativeLength
                    : CityBlockerGeometry.CartNativeLength;
                float nativeWidth = spec.Kind == CityBlockerKind.VintageCar
                    ? CityBlockerGeometry.CarNativeWidth
                    : CityBlockerGeometry.CartNativeWidth;

                float longHalf = Math.Max(spec.HalfWidth, spec.HalfDepth);
                float shortHalf = Math.Min(spec.HalfWidth, spec.HalfDepth);

                Assert.That(longHalf * 2f, Is.EqualTo(scale * nativeLength).Within(0.001f),
                    spec.Id + " long axis must match scaled native mesh length.");
                Assert.That(shortHalf * 2f, Is.EqualTo(scale * nativeWidth).Within(0.001f),
                    spec.Id + " short axis must match scaled native mesh width without squashing.");
            }

            Assert.That(checkedModels, Is.GreaterThan(0));
        }

        [Test]
        public void MovingSingleBodyBlocker_RemainsSolidAtShiftedPoseWhileOpen()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            var run = new CityRun(catalog);
            SkipOpening(run);

            int gateIndex = FindBlockerIndex(catalog, "blk_portal_home_east");
            Assert.That(gateIndex, Is.GreaterThanOrEqualTo(0));
            CityStreetBlocker gate = catalog.StreetBlockers[gateIndex];
            Assert.That(run.CanOpenBlocker(gateIndex), Is.True, "First street gate must be the active next barrier.");

            // Activate earmuffs and advance until the gate finishes sliding aside.
            run.Step(new CityInputFrame(0f, 0f, triggerEarmuffs: true, advanceDialogue: false), 0.05f);
            for (int i = 0; i < 8; i++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, false), 0.05f);
            }

            float openFactor = run.GetBlockerOpenFactor(gateIndex);
            Assert.That(openFactor, Is.GreaterThanOrEqualTo(CityRun.BlockerPassageOpenThreshold));

            CityBlockerGeometry.GetBody(gate, run.GetBlockerArrivalFactor(gateIndex), openFactor, 0,
                out float shiftedX, out float shiftedZ, out float hw, out float hd);

            Assert.That(Math.Abs(shiftedX - gate.CenterX) + Math.Abs(shiftedZ - gate.CenterZ), Is.GreaterThan(1.0f),
                "Open blocker must physically shift away from its closed center.");
            Assert.That(run.IsPenetratingSolidObstacle(shiftedX, shiftedZ, CityRun.PlayerRadius), Is.True,
                "Open blocker must remain solid at its shifted pose.");
            Assert.That(hw, Is.EqualTo(gate.HalfWidth).Within(0.0001f));
            Assert.That(hd, Is.EqualTo(gate.HalfDepth).Within(0.0001f));
        }

        [Test]
        public void PartingCrowdAndQueueBlockers_OpenCenterWhileKeepingBothHalvesSolid()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            int crowdCount = 0;
            int queueCount = 0;

            for (int i = 0; i < catalog.StreetBlockers.Count; i++)
            {
                CityStreetBlocker spec = catalog.StreetBlockers[i];
                if (spec.Kind != CityBlockerKind.CrowdCluster && spec.Kind != CityBlockerKind.CrowdQueue)
                {
                    continue;
                }

                if (spec.Kind == CityBlockerKind.CrowdCluster)
                {
                    crowdCount++;
                }
                else
                {
                    queueCount++;
                }

                int bodies = CityBlockerGeometry.GetBodyCount(spec);
                Assert.That(bodies, Is.GreaterThanOrEqualTo(2), spec.Id);

                int left = spec.Kind == CityBlockerKind.CrowdQueue ? spec.WaitingPeople.Count : 0;
                int right = spec.Kind == CityBlockerKind.CrowdQueue ? left + 1 : bodies - 1;
                CityBlockerGeometry.GetBody(spec, 1f, 0f, left, out float cx0, out float cz0, out float hw0, out float hd0);
                CityBlockerGeometry.GetBody(spec, 1f, 0f, right, out float cx1, out float cz1, out float hw1, out float hd1);
                CityBlockerGeometry.GetBody(spec, 1f, 1f, left, out float ox0, out float oz0, out _, out _);
                CityBlockerGeometry.GetBody(spec, 1f, 1f, right, out float ox1, out float oz1, out _, out _);

                float closedSeparation = Distance(cx0, cz0, cx1, cz1);
                float openSeparation = Distance(ox0, oz0, ox1, oz1);
                Assert.That(openSeparation, Is.GreaterThan(closedSeparation + 1.5f),
                    spec.Id + " halves must move apart when open.");

                // The opening follows the route crossing, which can be offset from the prop center.
                float passageX = spec.CenterX;
                float passageZ = spec.CenterZ;
                if (spec.Kind == CityBlockerKind.CrowdQueue)
                {
                    CityBlockerGeometry.GetQueuePassageCenter(spec, out passageX, out passageZ);
                }
                // Center of passage must be clear of both parted halves when fully open.
                Assert.That(IsCircleOverlappingAabb(passageX, passageZ, CityRun.PlayerRadius, ox0, oz0, hw0, hd0),
                    Is.False, spec.Id + " body 0 must clear center passage when open.");
                Assert.That(IsCircleOverlappingAabb(passageX, passageZ, CityRun.PlayerRadius, ox1, oz1, hw1, hd1),
                    Is.False, spec.Id + " body 1 must clear center passage when open.");
            }

            Assert.That(crowdCount, Is.GreaterThan(0));
            Assert.That(queueCount, Is.GreaterThan(0));
        }

        [TestCase(30f)]
        [TestCase(60f)]
        [TestCase(120f)]
        public void CurbAndBlockerWedge_DiagonalPushCannotBypassClosedBarrier(float hz)
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            var run = new CityRun(catalog);
            SkipOpening(run);

            int gateIndex = FindBlockerIndex(catalog, "blk_portal_home_east");
            CityStreetBlocker gate = catalog.StreetBlockers[gateIndex];
            float dt = 1f / hz;

            // Walk east to the first closed street barrier without activating earmuffs.
            for (int i = 0; i < (int)(4f * hz); i++)
            {
                run.Step(new CityInputFrame(1f, 0f, false, false), dt);
            }

            float westFaceX = gate.CenterX - gate.HalfWidth;
            Assert.That(run.PlayerX, Is.LessThan(westFaceX),
                "Yuna must stop west of the closed gate.");

            // Aggressively push diagonally into both north and south curb+gate wedges.
            float[] verticalDirs = { -1f, 1f, -0.6f, 0.6f };
            for (int d = 0; d < verticalDirs.Length; d++)
            {
                for (int i = 0; i < (int)(2.0f * hz); i++)
                {
                    run.Step(new CityInputFrame(1f, verticalDirs[d], false, false), dt);
                    Assert.That(run.PlayerX, Is.LessThan(westFaceX + 0.01f),
                        "Diagonal wedge push at " + hz + "Hz must never bypass closed barrier.");
                    Assert.That(run.IsPenetratingSolidObstacle(run.PlayerX, run.PlayerZ, CityRun.PlayerRadius, 0.005f),
                        Is.False, "Player must never end a step penetrating a solid obstacle.");
                }
            }
        }

        [Test]
        public void SmoothOpenAndClosedCenter_ClampOutOfRangeInputs()
        {
            Assert.That(CityBlockerGeometry.GetSmoothOpen(-0.5f), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(CityBlockerGeometry.GetSmoothOpen(0f), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(CityBlockerGeometry.GetSmoothOpen(0.5f), Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(CityBlockerGeometry.GetSmoothOpen(1f), Is.EqualTo(1f).Within(1e-6f));
            Assert.That(CityBlockerGeometry.GetSmoothOpen(2f), Is.EqualTo(1f).Within(1e-6f));

            var dynamicSpec = new CityStreetBlocker(
                "test_dyn",
                CityBlockerKind.VintageCar,
                10f,
                20f,
                2f,
                1f,
                0f,
                true,
                3f,
                0f,
                CityDistrict.HumbleAlley,
                isDynamic: true,
                stagingOffsetX: -4f,
                stagingOffsetZ: 2f);

            CityBlockerGeometry.GetClosedCenter(dynamicSpec, -1f, out float sx, out float sz);
            Assert.That(sx, Is.EqualTo(6f).Within(1e-5f));
            Assert.That(sz, Is.EqualTo(22f).Within(1e-5f));

            CityBlockerGeometry.GetClosedCenter(dynamicSpec, 2f, out float cx, out float cz);
            Assert.That(cx, Is.EqualTo(10f).Within(1e-5f));
            Assert.That(cz, Is.EqualTo(20f).Within(1e-5f));
        }

        [Test]
        public void ClosedStreetAndPlazaBarriers_HaveNoFloodFillShortcutWithoutEarmuffs()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            var run = new CityRun(catalog);
            SkipOpening(run);

            // 1) Act 1 detour huddle + divider at Z=11.0 must completely block shortcutting from (6.2, 9.4) to Casa 1 (6.2, 12.6).
            Assert.That(CanFloodFillReach(run, 6.2f, 9.4f, 6.2f, 12.6f), Is.False,
                "Must not bypass Act 1 detour huddle/divider to reach Casa 1 without earmuffs.");

            // 2) First street car (blk_route_01_car) must completely seal West Blvd between (-6.2, 9.5) and (-6.2, 4.0).
            Assert.That(CanFloodFillReach(run, -6.2f, 9.5f, -6.2f, 4.0f), Is.False,
                "Must not bypass blk_route_01_car along West Blvd without earmuffs.");

            // 3) Cross-Ave 2 car (blk_route_04_car) + south flank must seal passage from (-6.2, 22.8) to (0.0, 22.8).
            Assert.That(CanFloodFillReach(run, -6.2f, 22.8f, 0.0f, 22.8f), Is.False,
                "Must not bypass blk_route_04_car on Cross-Ave 2 without earmuffs.");

            // 4) Plaza south edge (blk_festival_south_edge) must seal Outer East (20.2, 29.0) from entering the Plaza (18.0, 34.5).
            Assert.That(CanFloodFillReach(run, 20.2f, 29.0f, 18.0f, 34.5f), Is.False,
                "Must not shortcut into the Grand Plaza around the east end of blk_festival_south_edge.");

            // 5) Act 2 Casa 1 north car (blk_act2_casa1_north_car) must seal East Blvd between (6.2, 16.0) and (6.2, 22.0).
            Assert.That(CanFloodFillReach(run, 6.2f, 16.0f, 6.2f, 22.0f), Is.False,
                "Must not bypass blk_act2_casa1_north_car along East Blvd without earmuffs.");
        }

        private static bool CanFloodFillReach(CityRun run, float startX, float startZ, float goalX, float goalZ)
        {
            const float step = 0.25f;
            const float minX = -22.5f;
            const float maxX = 22.5f;
            const float minZ = -2.5f;
            const float maxZ = 52.0f;

            int cols = (int)Math.Ceiling((maxX - minX) / step) + 1;
            int rows = (int)Math.Ceiling((maxZ - minZ) / step) + 1;
            var visited = new bool[cols * rows];
            var queue = new Queue<int>();

            int sx = Math.Max(0, Math.Min(cols - 1, (int)Math.Round((startX - minX) / step)));
            int sz = Math.Max(0, Math.Min(rows - 1, (int)Math.Round((startZ - minZ) / step)));
            int gx = Math.Max(0, Math.Min(cols - 1, (int)Math.Round((goalX - minX) / step)));
            int gz = Math.Max(0, Math.Min(rows - 1, (int)Math.Round((goalZ - minZ) / step)));

            int startIdx = sz * cols + sx;
            visited[startIdx] = true;
            queue.Enqueue(startIdx);

            int[] dx = { 1, -1, 0, 0 };
            int[] dz = { 0, 0, 1, -1 };

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int cx = cur % cols;
                int cz = cur / cols;
                if (Math.Abs(cx - gx) <= 1 && Math.Abs(cz - gz) <= 1)
                {
                    return true;
                }

                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d];
                    int nz = cz + dz[d];
                    if (nx < 0 || nx >= cols || nz < 0 || nz >= rows)
                    {
                        continue;
                    }

                    int nIdx = nz * cols + nx;
                    if (visited[nIdx])
                    {
                        continue;
                    }

                    float wx = minX + nx * step;
                    float wz = minZ + nz * step;
                    if (IsWalkableForTest(run, wx, wz))
                    {
                        visited[nIdx] = true;
                        queue.Enqueue(nIdx);
                    }
                }
            }

            return false;
        }

        private static bool IsWalkableForTest(CityRun run, float x, float z)
        {
            if (x < run.Catalog.MinX + CityRun.PlayerRadius || x > run.Catalog.MaxX - CityRun.PlayerRadius ||
                z < run.Catalog.MinZ + CityRun.PlayerRadius || z > run.Catalog.MaxZ - CityRun.PlayerRadius)
            {
                return false;
            }

            if (run.IsPenetratingSolidObstacle(x, z, CityRun.PlayerRadius, 0.005f))
            {
                return false;
            }

            if (run.Catalog.IsAllowedSidewalkStepUp(x, z))
            {
                return true;
            }

            for (int i = 0; i < run.Catalog.Sidewalks.Count; i++)
            {
                CitySidewalkSegment sw = run.Catalog.Sidewalks[i];
                if (IsCircleOverlappingAabb(x, z, CityRun.PlayerRadius - 0.005f,
                    sw.CenterX, sw.CenterZ, sw.Width * 0.5f, sw.Depth * 0.5f))
                {
                    return false;
                }
            }

            return true;
        }

        private static void SkipOpening(CityRun run)
        {
            for (int i = 0; i < 80 && run.Phase == CityPhase.Opening; i++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, i % 2 == 0), 0.25f);
            }

            Assert.That(run.Phase, Is.EqualTo(CityPhase.Exploring));
        }

        private static int FindBlockerIndex(CityMazeCatalog catalog, string id)
        {
            for (int i = 0; i < catalog.StreetBlockers.Count; i++)
            {
                if (catalog.StreetBlockers[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        private static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx;
            float dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        private static bool IsCircleOverlappingAabb(
            float x,
            float z,
            float radius,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth)
        {
            float closestX = Math.Max(centerX - halfWidth, Math.Min(centerX + halfWidth, x));
            float closestZ = Math.Max(centerZ - halfDepth, Math.Min(centerZ + halfDepth, z));
            float dx = x - closestX;
            float dz = z - closestZ;
            return (dx * dx + dz * dz) < (radius * radius);
        }
    }
}
