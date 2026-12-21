using System;
using NUnit.Framework;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Tests
{
    /// <summary>
    /// Protótipo dos efeitos pós-auditoria (decisões de Sérgio,
    /// 2026-12-21): (1) camada superior de sorting da Yuna e da
    /// Nanda — nunca atrás dos painéis/objetos, em nenhum Z;
    /// (2) driver puro do efeito de grama (alvo pela fração do disco
    /// sobre a classe VEGETAÇÃO da máscara da auditoria +
    /// amortecimento); (3) a grade de classes de solo em si
    /// (mapeamento mundo->célula e fração de vegetação no disco).
    /// O rendering (shaders/materiais) é Runtime e se prova na
    /// captura do Mac; aqui só a matemática pura.
    /// </summary>
    [TestFixture]
    public sealed class FlowerHouseGrassEffectTests
    {
        // ---- 1. Sorting: camada superior ----

        [Test]
        public void GirlOrder_StaysAboveEverySceneryOrder_ForAllZ()
        {
            // Maiores ordens de cenário da fase: arco 254, brilho do
            // portal -197, passarelas -198, painel do jardim -199,
            // painel da casa -200, sombras-cartoon -120, auras -55.
            const int highestSceneryOrder = 254;
            for (float z = 1.2f; z <= 75.0f; z += 0.1f)
            {
                int order = FlowerHouseSortingPolicy.GirlOrderForZ(z);
                Assert.Greater(order, highestSceneryOrder,
                    $"Yuna atrás de cenário em Z={z:F1} (ordem {order})");
            }
        }

        [Test]
        public void GirlOrder_AtTheOldCrossingZ_IsAboveTheGardenPanel()
        {
            // H1 da auditoria: a fórmula antiga cruzava o painel do
            // jardim (-199) em Z = 52,45. A ordem crua continua a
            // mesma (a política não reescreve a fórmula); o piso é
            // quem resolve.
            Assert.AreEqual(-199, FlowerHouseSortingPolicy.RawOrderForZ(52.45f, 10),
                "sanidade da fórmula crua: em Z=52,45 a ordem antiga empata com o painel do jardim");
            Assert.Greater(FlowerHouseSortingPolicy.GirlOrderForZ(52.45f), -199);
            Assert.Greater(FlowerHouseSortingPolicy.GirlOrderForZ(70f), -199);
            Assert.Greater(FlowerHouseSortingPolicy.GirlOrderForZ(72.5f), -199);
        }

        [Test]
        public void GirlOrder_InTheSouth_KeepsTheRawZOrder()
        {
            // Onde a fórmula já a colocava no topo (sul), nada muda:
            // a ordem continua a crua, preservando a profundidade
            // relativa com insetos/ambiente da metade sul.
            Assert.AreEqual(
                FlowerHouseSortingPolicy.RawOrderForZ(3.4f, FlowerHouseSortingPolicy.GirlLayerOffset),
                FlowerHouseSortingPolicy.GirlOrderForZ(3.4f));
            Assert.AreEqual(
                FlowerHouseSortingPolicy.RawOrderForZ(20f, FlowerHouseSortingPolicy.GirlLayerOffset),
                FlowerHouseSortingPolicy.GirlOrderForZ(20f));
            // O piso engata onde a crua cai abaixo de 300 (Z > 27,5):
            // em Z=28 a crua seria 290 e a política entrega 300.
            Assert.AreEqual(290, FlowerHouseSortingPolicy.RawOrderForZ(28f, FlowerHouseSortingPolicy.GirlLayerOffset));
            Assert.AreEqual(FlowerHouseSortingPolicy.GirlTopLayerMinOrder, FlowerHouseSortingPolicy.GirlOrderForZ(28f));
        }

        [Test]
        public void FairyOrder_StaysAboveGirlAndPanels_ForAllZ()
        {
            for (float z = 1.2f; z <= 75.0f; z += 0.1f)
            {
                int girl = FlowerHouseSortingPolicy.GirlOrderForZ(z);
                int body = FlowerHouseSortingPolicy.FairyOrderForZ(z, 420);
                int ring = FlowerHouseSortingPolicy.FairyOrderForZ(z, 422);
                int trail = FlowerHouseSortingPolicy.FairyOrderForZ(z, 410);
                Assert.Greater(body, -199, $"Nanda atrás do painel em Z={z:F1}");
                Assert.Greater(body, girl, $"Nanda atrás da Yuna em Z={z:F1}");
                Assert.Greater(ring, body, "anel regente deve ficar acima do corpo da fada");
                Assert.Less(trail, body, "rastro deve ficar abaixo do corpo da fada");
            }
        }

        [Test]
        public void FairyOrder_AtGateZ_IsAboveTheGardenPanel()
        {
            // A fórmula antiga jogava a fada para trás do painel do
            // jardim ao norte de Z ~71 (ordem crua -190- em 70, -240
            // em 75): o piso fecha esse buraco no vão do portão.
            Assert.Greater(FlowerHouseSortingPolicy.FairyOrderForZ(72.5f, 420), -199);
            Assert.Greater(FlowerHouseSortingPolicy.FairyOrderForZ(75f, 420), -199);
        }

        // ---- 2. Driver do efeito de grama ----

        [Test]
        public void GrassTarget_DeadZoneIgnoresPaintedTufts()
        {
            // Dúvida D6: tufos decorativos sobre a pedra cobrem uma
            // fração pequena do disco — alvo zero.
            Assert.AreEqual(0f, GirlGrassEffect.TargetIntensityForVegetationFraction(0f), 1e-6f);
            Assert.AreEqual(0f, GirlGrassEffect.TargetIntensityForVegetationFraction(GirlGrassEffect.FractionDeadZone), 1e-6f);
            Assert.AreEqual(0f, GirlGrassEffect.TargetIntensityForVegetationFraction(0.10f), 1e-6f);
        }

        [Test]
        public void GrassTarget_RampsAndSaturates()
        {
            float mid = (GirlGrassEffect.FractionDeadZone + GirlGrassEffect.FractionFull) / 2f;
            Assert.AreEqual(0.5f, GirlGrassEffect.TargetIntensityForVegetationFraction(mid), 1e-4f);
            Assert.AreEqual(1f, GirlGrassEffect.TargetIntensityForVegetationFraction(GirlGrassEffect.FractionFull), 1e-6f);
            Assert.AreEqual(1f, GirlGrassEffect.TargetIntensityForVegetationFraction(1f), 1e-6f);
        }

        [Test]
        public void GrassEffect_RisesAndFallsSmoothlyWithoutOvershoot()
        {
            var effect = new GirlGrassEffect();
            effect.Tick(1f, 0.1f);
            Assert.AreEqual(GirlGrassEffect.EnterRatePerSecond * 0.1f, effect.Intensity, 1e-4f);

            // Sobe até saturar e não passa de 1.
            for (int i = 0; i < 40; i++)
            {
                effect.Tick(1f, 0.1f);
            }

            Assert.AreEqual(1f, effect.Intensity, 1e-6f);
            Assert.AreEqual(GirlGrassEffect.MaxSinkMeters, effect.SinkMeters, 1e-6f);

            // Sair é mais lento que entrar, e para exatamente no alvo.
            effect.Tick(0f, 0.1f);
            Assert.AreEqual(1f - GirlGrassEffect.ExitRatePerSecond * 0.1f, effect.Intensity, 1e-4f);
            for (int i = 0; i < 40; i++)
            {
                effect.Tick(0f, 0.1f);
            }

            Assert.AreEqual(0f, effect.Intensity, 1e-6f);

            // Alvo intermediário: para nele, sem oscilar.
            effect.Tick(0.5f, 10f);
            Assert.AreEqual(0.5f, effect.Intensity, 1e-6f);
            effect.Tick(0.5f, 0.1f);
            Assert.AreEqual(0.5f, effect.Intensity, 1e-6f);

            // dt inválido não move nada.
            effect.Tick(1f, 0f);
            Assert.AreEqual(0.5f, effect.Intensity, 1e-6f);
            effect.Reset();
            Assert.AreEqual(0f, effect.Intensity, 1e-6f);
        }

        // ---- 3. Grade de classes de solo ----

        private static FlowerHouseGroundMask CreateSyntheticMask()
        {
            // Grade 10x10, célula 1 m, origem (0,0): metade oeste
            // vegetação, metade leste chão; uma célula de água em
            // (7, 2) (ix=7, iz=2 — linha 0 é o SUL).
            var cells = new byte[100];
            for (int iz = 0; iz < 10; iz++)
            {
                for (int ix = 0; ix < 10; ix++)
                {
                    cells[iz * 10 + ix] = (byte)(ix < 5
                        ? FlowerHouseGroundClass.Vegetation
                        : FlowerHouseGroundClass.Floor);
                }
            }

            cells[2 * 10 + 7] = (byte)FlowerHouseGroundClass.Water;
            return new FlowerHouseGroundMask(cells, 10, 10, 0f, 0f, 1f);
        }

        [Test]
        public void GroundMask_ClassAt_MapsWorldToCellsWithSouthFirstRow()
        {
            FlowerHouseGroundMask mask = CreateSyntheticMask();
            Assert.AreEqual(FlowerHouseGroundClass.Vegetation, mask.ClassAt(2.5f, 2.5f));
            Assert.AreEqual(FlowerHouseGroundClass.Floor, mask.ClassAt(7.5f, 5.5f));
            Assert.AreEqual(FlowerHouseGroundClass.Water, mask.ClassAt(7.5f, 2.5f));
            Assert.AreEqual(FlowerHouseGroundClass.Unknown, mask.ClassAt(-0.5f, 5f));
            Assert.AreEqual(FlowerHouseGroundClass.Unknown, mask.ClassAt(5f, 10.5f));
            Assert.IsTrue(mask.IsVegetationAt(0.5f, 9.5f));
            Assert.IsFalse(mask.IsVegetationAt(9.5f, 9.5f));
        }

        [Test]
        public void GroundMask_VegetationFraction_MeasuresTheDisc()
        {
            FlowerHouseGroundMask mask = CreateSyntheticMask();
            // Disco inteiro na vegetação / inteiro no chão.
            Assert.AreEqual(1f, mask.VegetationFractionAround(2.5f, 5f, 1.0f), 1e-6f);
            Assert.AreEqual(0f, mask.VegetationFractionAround(7.5f, 5f, 1.0f), 1e-6f);
            // Disco centrado na fronteira x=5: metade de cada lado.
            float half = mask.VegetationFractionAround(5f, 5f, 1.0f);
            Assert.That(half, Is.InRange(0.35f, 0.65f), $"fronteira deveria dar ~0,5, deu {half}");
            // Raio zero cai para a classe do centro.
            Assert.AreEqual(1f, mask.VegetationFractionAround(2.5f, 5f, 0f), 1e-6f);
            Assert.AreEqual(0f, mask.VegetationFractionAround(7.5f, 5f, 0f), 1e-6f);
        }

        [Test]
        public void GroundMask_TryCreateEmbedded_ValidatesTheAssetSize()
        {
            Assert.IsNull(FlowerHouseGroundMask.TryCreateEmbedded(null));
            Assert.IsNull(FlowerHouseGroundMask.TryCreateEmbedded(new byte[10]));
            var cells = new byte[FlowerHouseGroundMask.EmbeddedCellCount];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = (byte)FlowerHouseGroundClass.Floor;
            }

            FlowerHouseGroundMask mask = FlowerHouseGroundMask.TryCreateEmbedded(cells);
            Assert.IsNotNull(mask);
            // Cantos do retângulo dos painéis e o centro da fonte.
            Assert.AreEqual(FlowerHouseGroundClass.Floor, mask.ClassAt(-15.6f + 0.05f, -3.0f + 0.05f));
            Assert.AreEqual(FlowerHouseGroundClass.Floor, mask.ClassAt(0f, 50.6f));
            Assert.AreEqual(FlowerHouseGroundClass.Unknown, mask.ClassAt(0f, 80f));
        }

        [Test]
        public void GroundMask_Constructor_RejectsMismatchedGrid()
        {
            Assert.Throws<ArgumentException>(() => new FlowerHouseGroundMask(new byte[99], 10, 10, 0f, 0f, 1f));
            Assert.Throws<ArgumentNullException>(() => new FlowerHouseGroundMask(null, 10, 10, 0f, 0f, 1f));
        }
    }
}
