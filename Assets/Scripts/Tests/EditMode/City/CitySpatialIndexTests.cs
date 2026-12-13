using System;
using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    public sealed class CitySpatialIndexTests
    {
        [Test]
        public void BoundsQueriesNeverOmitAnIntersectingObstacle()
        {
            var index = new CitySpatialIndex();
            var bounds = new float[200, 4];
            var random = new Random(8351);
            for (int i = 0; i < 200; i++)
            {
                float x = (float)random.NextDouble() * 80f - 40f;
                float z = (float)random.NextDouble() * 80f - 40f;
                float width = (float)random.NextDouble() * 10f;
                float depth = (float)random.NextDouble() * 10f;
                bounds[i, 0] = x;
                bounds[i, 1] = z;
                bounds[i, 2] = x + width;
                bounds[i, 3] = z + depth;
                index.AddBounds(i, x, z, x + width, z + depth);
            }

            for (int query = 0; query < 1000; query++)
            {
                float x = (float)random.NextDouble() * 100f - 50f;
                float z = (float)random.NextDouble() * 100f - 50f;
                float r = (float)random.NextDouble() * 3f;
                var found = new HashSet<int>();
                int previous = -1;
                for (int id = index.Next(x, z, r); id >= 0; id = index.Next(x, z, r, id))
                {
                    Assert.Greater(id, previous, "Candidates must be unique and ordered.");
                    found.Add(id);
                    previous = id;
                }

                for (int i = 0; i < 200; i++)
                {
                    bool overlaps = bounds[i, 0] <= x + r && bounds[i, 2] >= x - r
                        && bounds[i, 1] <= z + r && bounds[i, 3] >= z - r;
                    if (overlaps)
                    {
                        Assert.IsTrue(found.Contains(i), "Broadphase omitted obstacle " + i);
                    }
                }
            }
        }

        [Test]
        public void MovingPointsRemoveOldMembershipAndPreserveAscendingOrder()
        {
            var index = new CitySpatialIndex();
            index.MovePoint(8, -4f, -4f);
            index.MovePoint(2, -4f, -4f);
            Assert.AreEqual(2, index.Next(-4f, -4f, 0f));
            Assert.AreEqual(8, index.Next(-4f, -4f, 0f, 2));
            index.MovePoint(2, 40f, 40f);
            Assert.AreEqual(8, index.Next(-4f, -4f, 0f));
            Assert.AreEqual(-1, index.Next(-4f, -4f, 0f, 8));
            Assert.AreEqual(2, index.Next(40f, 40f, 0f));
            index.MovePoint(2, -4f, -4f);
            index.MovePoint(2, -4f, -4f);
            Assert.AreEqual(8, index.Next(-4f, -4f, 0f, 2));
        }

        [Test]
        public void QueryCanFollowAPushIntoAnotherCellWithoutSkippingLaterIds()
        {
            var index = new CitySpatialIndex(1f);
            index.AddBounds(0, -1f, 0f, 0f, 1f);
            index.AddBounds(1, 1f, 0f, 2f, 1f);
            Assert.AreEqual(0, index.Next(-0.1f, 0.5f, 0.1f));
            Assert.AreEqual(1, index.Next(1.1f, 0.5f, 0.1f, 0));
        }

        [Test]
        public void EmptyRegionRejectsDistantGeometry()
        {
            var index = new CitySpatialIndex();
            index.AddBounds(0, -20f, -20f, -10f, -10f);
            Assert.AreEqual(-1, index.Next(20f, 20f, 0.28f));
        }
    }
}
