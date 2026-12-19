using NUnit.Framework;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Tests
{
    public sealed class DreamWorldCockroachLegMathTests
    {
        [Test]
        public void BodyCenterDoesNotMove()
        {
            DreamWorldCockroachLegMath.Displace(0.5f, 0.55f, 1.2f, 1f, out float du, out float dv);
            Assert.That(du, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(dv, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void FootMovesMoreThanHip()
        {
            DreamWorldCockroachLegMath.GetLeg(0, out float hipU, out float hipV, out float footU, out float footV, out _);
            DreamWorldCockroachLegMath.Displace(hipU, hipV, 1.5708f, 1f, out float hipDu, out float hipDv);
            DreamWorldCockroachLegMath.Displace(footU, footV, 1.5708f, 1f, out float footDu, out float footDv);

            float hipMag = (hipDu * hipDu) + (hipDv * hipDv);
            float footMag = (footDu * footDu) + (footDv * footDv);
            Assert.That(footMag, Is.GreaterThan(hipMag));
            Assert.That(footMag, Is.GreaterThan(0.0001f), "O pe precisa se deslocar de forma visivel.");
        }

        [Test]
        public void TripodLegsMoveInOpposition()
        {
            // Pernas 0 e 1 pertencem a trios opostos: deslocamentos horizontais em sinais contrarios.
            DreamWorldCockroachLegMath.GetLeg(0, out _, out _, out float foot0U, out float foot0V, out _);
            DreamWorldCockroachLegMath.GetLeg(1, out _, out _, out float foot1U, out float foot1V, out _);
            DreamWorldCockroachLegMath.Displace(foot0U, foot0V, 1.5708f, 1f, out float du0, out _);
            DreamWorldCockroachLegMath.Displace(foot1U, foot1V, 1.5708f, 1f, out float du1, out _);
            Assert.That(du0 * du1, Is.LessThan(0f), "Trios alternados devem balancar em oposicao.");
        }

        [Test]
        public void WalkIsPeriodic()
        {
            DreamWorldCockroachLegMath.Displace(0.205f, 0.03f, 0.7f, 1f, out float duA, out float dvA);
            DreamWorldCockroachLegMath.Displace(0.205f, 0.03f, 0.7f + (2f * 3.14159265f), 1f, out float duB, out float dvB);
            Assert.That(duB, Is.EqualTo(duA).Within(0.0001f));
            Assert.That(dvB, Is.EqualTo(dvA).Within(0.0001f));
        }

        [Test]
        public void ZeroIntensityKeepsPaintingStill()
        {
            DreamWorldCockroachLegMath.Displace(0.205f, 0.03f, 1.5708f, 0f, out float du, out float dv);
            Assert.That(du, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(dv, Is.EqualTo(0f).Within(0.0001f));
        }
    }
}
