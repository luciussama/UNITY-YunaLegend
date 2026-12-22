using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    /// <summary>
    /// Piloto A (Sérgio, 2026-12-22): obstáculos com colisão móvel de
    /// verdade — pedestres em patrulha no flanco da rota 04 e um carro
    /// atravessando o canto oeste da entrada da praça, no lugar das
    /// barricadas de caixas/barris.
    /// </summary>
    [TestFixture]
    public sealed class CityPatrolBlockerTests
    {
        private static CityStreetBlocker PatrolSpec(float amplitudeX, float period)
        {
            return new CityStreetBlocker(
                "blk_test_patrol", CityBlockerKind.VintageCar,
                10f, 20f, 1.90f, 0.76f, 90f, false, 0f, 0f,
                CityDistrict.HumbleAlley,
                patrolAmplitudeX: amplitudeX, patrolPeriodSeconds: period);
        }

        [Test]
        public void PatrolOffset_TriangleWave_HitsBothExtremesAndReturns()
        {
            CityStreetBlocker spec = PatrolSpec(2f, 10f);

            CityBlockerGeometry.GetPatrolOffset(spec, 0f, out float at0, out _);
            CityBlockerGeometry.GetPatrolOffset(spec, 2.5f, out float atQuarter, out _);
            CityBlockerGeometry.GetPatrolOffset(spec, 5f, out float atHalf, out _);
            CityBlockerGeometry.GetPatrolOffset(spec, 7.5f, out float atThreeQuarters, out _);
            CityBlockerGeometry.GetPatrolOffset(spec, 10f, out float atFull, out _);

            Assert.That(at0, Is.EqualTo(-2f).Within(0.001f));
            Assert.That(atQuarter, Is.EqualTo(0f).Within(0.001f));
            Assert.That(atHalf, Is.EqualTo(2f).Within(0.001f));
            Assert.That(atThreeQuarters, Is.EqualTo(0f).Within(0.001f));
            Assert.That(atFull, Is.EqualTo(-2f).Within(0.001f));
        }

        [Test]
        public void PatrolOffset_StaticSpec_StaysZero()
        {
            var spec = new CityStreetBlocker(
                "blk_test_static", CityBlockerKind.StreetCrates,
                0f, 0f, 0.5f, 0.5f, 0f, false, 0f, 0f, CityDistrict.HumbleAlley);

            CityBlockerGeometry.GetPatrolOffset(spec, 3.7f, out float ox, out float oz);
            Assert.That(ox, Is.EqualTo(0f));
            Assert.That(oz, Is.EqualTo(0f));
            Assert.That(spec.HasPatrol, Is.False);
        }

        [Test]
        public void GetBody_WithTime_MovesBodyByPatrolOffset_OldOverloadStaysStatic()
        {
            CityStreetBlocker spec = PatrolSpec(3f, 12f);

            CityBlockerGeometry.GetBody(spec, 1f, 0f, 0, 0f,
                out float xStart, out _, out _, out _);
            CityBlockerGeometry.GetBody(spec, 1f, 0f, 0, 6f,
                out float xHalf, out _, out _, out _);
            CityBlockerGeometry.GetBody(spec, 1f, 0f, 0,
                out float xLegacy, out _, out _, out _);

            Assert.That(xStart, Is.EqualTo(7f).Within(0.001f));
            Assert.That(xHalf, Is.EqualTo(13f).Within(0.001f));
            // A sobrecarga antiga (sem tempo) equivale ao instante 0 —
            // para specs sem patrulha (todo o conteúdo pré-piloto) o
            // resultado é idêntico ao de antes.
            Assert.That(xLegacy, Is.EqualTo(xStart).Within(0.001f));
        }

        [Test]
        public void Catalog_PilotSites_AreMovingObstacles_AndOffRouteBarrelsStay()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            CityStreetBlocker flank = Find(catalog, "blk_route_04_south_flank");
            CityStreetBlocker car = Find(catalog, "blk_plaza_entry_west_car");
            CityStreetBlocker decoyCrates = Find(catalog, "blk_decoy_01_crates");
            CityStreetBlocker decoyEast = Find(catalog, "blk_decoy_16_plaza_e");

            Assert.That(flank, Is.Not.Null);
            Assert.That(flank.Kind, Is.EqualTo(CityBlockerKind.CrowdCluster));
            Assert.That(flank.HasPatrol, Is.True);

            Assert.That(car, Is.Not.Null);
            Assert.That(car.Kind, Is.EqualTo(CityBlockerKind.VintageCar));
            Assert.That(car.HasPatrol, Is.True);

            Assert.That(Find(catalog, "blk_decoy_15_plaza_w"), Is.Null);
            Assert.That(decoyCrates.Kind, Is.EqualTo(CityBlockerKind.StreetCrates));
            // A barricada leste da praça virou a banca da florista por
            // decisão do Sérgio (2026-12-22) — os barris fora de rota que
            // ficam são os dos outros decoys.
            Assert.That(decoyEast.Kind, Is.EqualTo(CityBlockerKind.FloristStall));
        }

        [Test]
        public void PlazaEntryCar_BlocksTheCrossingSometimes_AndLeavesTimedGapsOnBothSides()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            CityStreetBlocker car = Find(catalog, "blk_plaza_entry_west_car");
            Assert.That(car, Is.Not.Null);

            bool centerBlockedSometime = false;
            bool westFreeSometime = false;
            bool eastFreeSometime = false;
            for (float t = 0f; t < 12f; t += 0.25f)
            {
                CityBlockerGeometry.GetBody(car, 1f, 0f, 0, t,
                    out float cx, out _, out float hw, out _);
                bool Blocks(float px) => px > cx - hw - 0.35f && px < cx + hw + 0.35f;
                centerBlockedSometime |= Blocks(-14.2f);
                westFreeSometime |= !Blocks(-19.5f);
                eastFreeSometime |= !Blocks(-8.9f);
            }

            Assert.That(centerBlockedSometime, Is.True, "O carro precisa bloquear a travessia em parte do ciclo.");
            Assert.That(westFreeSometime, Is.True, "Precisa existir vão temporizado a oeste.");
            Assert.That(eastFreeSometime, Is.True, "Precisa existir vão temporizado a leste.");
        }

        private static CityStreetBlocker Find(CityMazeCatalog catalog, string id)
        {
            for (int i = 0; i < catalog.StreetBlockers.Count; i++)
            {
                if (catalog.StreetBlockers[i].Id == id)
                {
                    return catalog.StreetBlockers[i];
                }
            }

            return null;
        }
    }
}
