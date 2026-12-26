using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    /// <summary>
    /// Piloto estético da praça (Sérgio, 2026-12-22): o cordão do enclosure não
    /// pode duplicar a corda das filas — era a "barra em cima de barra" do
    /// playtest da Cidade Noturna.
    /// </summary>
    public class CityCordonLayoutTests
    {
        private static CityStreetBlocker Queue(float x, float z, float halfWidth, float halfDepth)
        {
            return new CityStreetBlocker("q", CityBlockerKind.CrowdQueue, x, z, halfWidth, halfDepth,
                0f, false, 0f, 0f, CityDistrict.TownHallPlaza);
        }

        [Test]
        public void RemoveQueueOverlaps_DropsSegmentsRunningThroughAQueue_KeepsOthers()
        {
            var blockers = new List<CityStreetBlocker> { Queue(0f, 40f, 3f, 0.5f) };
            var segments = new List<CityCordonSegment>
            {
                new CityCordonSegment(-4f, 40f, 4f, 40f),   // sobre a linha da corda da fila: cai
                new CityCordonSegment(-4f, 20f, 4f, 20f),   // longe da fila: fica
                new CityCordonSegment(4.4f, 38f, 4.4f, 42f) // beira externa: fica
            };

            var kept = CityCordonLayout.RemoveQueueOverlaps(segments, blockers);

            Assert.AreEqual(2, kept.Count);
            Assert.AreEqual(20f, kept[0].AZ);
            Assert.AreEqual(4.4f, kept[1].AX);
        }

        [Test]
        public void RemoveQueueOverlaps_KeepsParallelNeighbourSegment_ItSealsAnotherLine()
        {
            // Lição do vazamento na borda sul (teste EveryReachablePlazaComponent):
            // um cordão PARALELO a ~0,9 m da corda da fila não é duplicado —
            // ele sela o corredor; só cai quem corre SOBRE a linha da fila.
            var blockers = new List<CityStreetBlocker> { Queue(0f, 40f, 3f, 0.5f) };
            var segments = new List<CityCordonSegment>
            {
                new CityCordonSegment(-4f, 40.9f, 4f, 40.9f)
            };

            var kept = CityCordonLayout.RemoveQueueOverlaps(segments, blockers);

            Assert.AreEqual(1, kept.Count);
        }

        [Test]
        public void RemoveQueueOverlaps_WithoutQueues_ReturnsSourceUnchanged()
        {
            var blockers = new List<CityStreetBlocker>
            {
                new CityStreetBlocker("c", CityBlockerKind.VintageCar, 0f, 40f, 3f, 0.5f,
                    0f, false, 0f, 0f, CityDistrict.TownHallPlaza)
            };
            var segments = new List<CityCordonSegment> { new CityCordonSegment(-4f, 40f, 4f, 40f) };

            var kept = CityCordonLayout.RemoveQueueOverlaps(segments, blockers);

            Assert.AreEqual(1, kept.Count);
        }

        [Test]
        public void DefaultCatalog_PlazaCordons_AreThinnedAtQueues_AndFilterIsIdempotent()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            var raw = CityPlazaEnclosure.GetCordons(catalog);
            var filtered = catalog.PlazaCordons;

            Assert.Less(filtered.Count, raw.Count,
                "A praça deve perder os cordões duplicados nas filas.");
            UnityEngine.Debug.Log($"CORDON_FILTER raw={raw.Count} filtered={filtered.Count} dropped={raw.Count - filtered.Count}");
            Assert.GreaterOrEqual(raw.Count - filtered.Count, 5,
                "A limpeza deve remover os segmentos sobre as linhas das filas.");
            Assert.Greater(filtered.Count, raw.Count / 2,
                "A limpeza é cirúrgica: a maioria do contorno da praça permanece.");

            var again = CityCordonLayout.RemoveQueueOverlaps(filtered, catalog.StreetBlockers);
            Assert.AreEqual(filtered.Count, again.Count,
                "Aplicar o filtro de novo não pode remover mais nada (sem pilha residual).");
        }
    }
}
