using NUnit.Framework;
using UnityEngine;
using YunaLegend.City.Runtime;

namespace YunaLegend.City.Tests
{
    public sealed class CityLightingPilotDataTests
    {
        [Test]
        public void ExportedPilotHasPersistentLightmapsUvsAndProbes()
        {
            CityLightingPilotData data = Resources.Load<CityLightingPilotData>("CityLightingPilot");
            Assert.IsNotNull(data, "Generate the approved pilot with CityLightingPilotBaker.");
            Assert.IsNotEmpty(data.Surfaces);
            Assert.IsNotEmpty(data.LightPaths);
            Assert.IsNotNull(data.ProbeAsset);
            Assert.Greater(data.ProbeAsset.count, 0);
            foreach (CityLightingPilotData.Surface surface in data.Surfaces)
            {
                Assert.IsNotNull(surface.Mesh, surface.Path);
                Assert.AreEqual(surface.Mesh.vertexCount, surface.Mesh.uv2.Length, surface.Path);
                Assert.That(surface.LightmapIndex, Is.InRange(0, data.Lightmaps.Length - 1), surface.Path);
                Assert.IsNotNull(data.Lightmaps[surface.LightmapIndex], surface.Path);
                Assert.Greater(surface.ScaleOffset.x, 0f, surface.Path);
                Assert.Greater(surface.ScaleOffset.y, 0f, surface.Path);
                Assert.IsFalse(surface.Path.Contains("CityStreetBlockers/"), surface.Path);
            }
        }
    }
}
