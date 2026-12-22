using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    /// <summary>
    /// Arbustos em cachos (Sérgio, 2026-12-22): o ruído que ondula os
    /// lobos é determinístico, vive numa faixa segura e depende só da
    /// direção — a costura da esfera não pode abrir.
    /// </summary>
    [TestFixture]
    public sealed class CityBushShapeTests
    {
        [Test]
        public void RadiusScale_IsDeterministic_AndWithinSafeRange()
        {
            for (int seed = 0; seed < 12; seed++)
            {
                for (int i = 0; i < 40; i++)
                {
                    float a = i * 0.37f;
                    float dx = UnityEngine.Mathf.Cos(a) * (1 + i % 3);
                    float dy = UnityEngine.Mathf.Sin(a * 1.3f);
                    float dz = UnityEngine.Mathf.Sin(a * 0.7f + 1f);
                    float first = CityBushShape.RadiusScale(seed, dx, dy, dz);
                    float second = CityBushShape.RadiusScale(seed, dx, dy, dz);
                    Assert.That(second, Is.EqualTo(first));
                    Assert.That(first, Is.InRange(0.70f, 1.30f),
                        "seed " + seed + " dir " + i);
                }
            }
        }

        [Test]
        public void RadiusScale_DependsOnlyOnDirection_NotMagnitude()
        {
            float unit = CityBushShape.RadiusScale(5, 0.3f, 0.8f, -0.52f);
            float scaled = CityBushShape.RadiusScale(5, 3f, 8f, -5.2f);
            Assert.That(scaled, Is.EqualTo(unit).Within(0.0001f),
                "Vértices duplicados na costura (mesma direção, outra posição) precisam do mesmo deslocamento.");
        }

        [Test]
        public void RadiusScale_ActuallyVaries_TheSurfaceIsNotASphere()
        {
            float min = float.MaxValue;
            float max = float.MinValue;
            for (int i = 0; i < 120; i++)
            {
                float a = i * 0.11f;
                float v = CityBushShape.RadiusScale(3,
                    UnityEngine.Mathf.Cos(a), UnityEngine.Mathf.Sin(a * 1.7f), UnityEngine.Mathf.Sin(a));
                if (v < min) min = v;
                if (v > max) max = v;
            }

            Assert.That(max - min, Is.GreaterThan(0.15f),
                "Sem variação real de raio, o arbusto continua uma bola.");
        }

        [Test]
        public void GetLobe_LayoutStaysInsideTheBush_AndVariesWithSeed()
        {
            for (int lobe = 0; lobe < CityBushShape.LobeCount; lobe++)
            {
                CityBushShape.GetLobe(4, lobe, out float ox, out float oy, out float oz, out float scale);
                float radial = UnityEngine.Mathf.Sqrt(ox * ox + oz * oz);
                Assert.That(radial, Is.LessThanOrEqualTo(0.65f), "lobo " + lobe);
                Assert.That(scale, Is.InRange(0.50f, 0.80f), "lobo " + lobe);
                Assert.That(oy, Is.InRange(-0.10f, 0.20f), "lobo " + lobe);
            }

            CityBushShape.GetLobe(4, 1, out float ax, out _, out float az, out _);
            CityBushShape.GetLobe(9, 1, out float bx, out _, out float bz, out _);
            Assert.That(UnityEngine.Mathf.Abs(ax - bx) + UnityEngine.Mathf.Abs(az - bz),
                Is.GreaterThan(0.05f), "Seeds diferentes devem desenhar cachos diferentes.");
        }
    }
}
