using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    public sealed class CityLightingPilotPolicyTests
    {
        [TestCase(false, "http://localhost/?qa_city_lighting=1", false)]
        [TestCase(true, "http://localhost/?qa=1", false)]
        [TestCase(true, "http://localhost/?qa=1&qa_city_lighting=1", true)]
        [TestCase(true, "http://localhost/?qa_city_lighting=0", false)]
        [TestCase(true, "http://localhost/?other=qa_city_lighting=1", false)]
        [TestCase(true, "http://localhost/#qa_city_lighting=1", false)]
        [TestCase(true, "http://localhost/?qa=1#&qa_city_lighting=1", false)]
        public void LightingReviewRequiresExplicitQaOptIn(bool qa, string url, bool expected)
        {
            Assert.AreEqual(expected, CityLightingPilotPolicy.IsRequested(qa, url));
        }

        [Test]
        public void PilotContainsFirstWestBlockAndExcludesTheater()
        {
            Assert.IsTrue(CityLightingPilotPolicy.Contains(-13f, 6f));
            Assert.IsFalse(CityLightingPilotPolicy.Contains(0f, 40.5f));
            Assert.IsTrue(CityLightingPilotPolicy.Contains(CityLightingPilotPolicy.MinX, CityLightingPilotPolicy.MaxZ));
        }
    }
}
