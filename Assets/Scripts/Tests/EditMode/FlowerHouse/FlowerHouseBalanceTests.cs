using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.FlowerHouse.Core;
using YunaLegend.Shared.Core;

namespace YunaLegend.FlowerHouse.Tests
{
    /// <summary>
    /// Balanceamento da Casa de Flores (auditoria de dificuldade de
    /// 2026-12-20, item 10 + rodada 2 do playtest): Normal com foco de
    /// 4,6 s, cooldown de 20 s após chamado que acerta, distração por
    /// qualquer flor e Yuna perdida na flor vizinha; Easy (toggle global)
    /// com foco de 8,0 s, raio de 9,0 m, cooldown de 0,55 s, distração só
    /// por raras e vagar livre entre flores. Sem fail state nos dois modos.
    /// </summary>
    [TestFixture]
    public sealed class FlowerHouseBalanceTests
    {
        private static FlowerHouseLayout CreateCallRangeLayout()
        {
            // Yuna em (0,2), Nanda em (0,10): distancia de 8,0 m — fora do
            // raio Normal (7,2) e dentro do raio Easy (9,0).
            return new FlowerHouseLayout(
                -10f, 10f, 0f, 20f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 10f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 19f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec> { new FlowerPoiSpec("p1", 8f, 2f, FlowerRarity.Common) },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        [Test]
        public void NormalPreset_Focus46_AndCallRadius72()
        {
            var sim = new FlowerHouseSimulation(CreateCallRangeLayout());

            Assert.That(sim.EasyMode, Is.False);
            Assert.That(sim.FocusDuration, Is.EqualTo(4.6f).Within(0.0001f));
            Assert.That(sim.EffectiveCallRadius, Is.EqualTo(7.2f).Within(0.0001f));
            Assert.That(FlowerHouseSimulation.BaseFocusDuration, Is.EqualTo(4.6f).Within(0.0001f));
        }

        [Test]
        public void EasyPreset_Focus80_AndCallRadius90()
        {
            var sim = new FlowerHouseSimulation(CreateCallRangeLayout(), easyMode: true);

            Assert.That(sim.EasyMode, Is.True);
            Assert.That(sim.FocusDuration, Is.EqualTo(8.0f).Within(0.0001f));
            Assert.That(sim.EffectiveCallRadius, Is.EqualTo(9.0f).Within(0.0001f));
        }

        [Test]
        public void CallAtEightMeters_WhiffsOnNormal_AndConnectsOnEasy()
        {
            var normal = new FlowerHouseSimulation(CreateCallRangeLayout());
            normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(normal.TotalCallsCount, Is.EqualTo(1));
            Assert.That(normal.GirlState, Is.EqualTo(GirlHerdingState.Distracted),
                "A 8,0 m o chamado Normal (raio 7,2) nao alcanca a Yuna.");

            var easy = new FlowerHouseSimulation(CreateCallRangeLayout(), easyMode: true);
            easy.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(easy.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                "A 8,0 m o chamado Easy (raio 9,0) alcanca a Yuna.");
            // 8,0 s menos o decaimento do primeiro tick (fada a 8 m > FarFairyDistance).
            Assert.That(easy.FocusRemaining, Is.GreaterThan(7.8f));
        }

        [Test]
        public void FocusExpiry_NormalReturnsToDistractedBeforeFiveSeconds_EasyKeepsFollowing()
        {
            var normal = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());
            normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(normal.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            for (int i = 0; i < 100; i++)
            {
                normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), 0.05f);
            }

            Assert.That(normal.GirlState, Is.EqualTo(GirlHerdingState.Distracted),
                "Foco Normal de 4,6 s expira antes de 5 s sem novo chamado (sem fail state).");

            var easy = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault(), easyMode: true);
            easy.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(easy.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            for (int i = 0; i < 100; i++)
            {
                easy.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), 0.05f);
            }

            Assert.That(easy.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                "Foco Easy de 8,0 s mantem a Yuna seguindo apos 5 s.");
            Assert.That(easy.FocusRemaining, Is.GreaterThan(0f));
        }

        [Test]
        public void QaPilot_CompletesHerdingOnEasyPreset()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault(), easyMode: true);
            IStageSimulation<FlowerHouseInputFrame> stage = sim;
            IStageQaPilot<FlowerHouseSimulation, FlowerHouseInputFrame> pilot = new FlowerHouseQaPilot();
            pilot.Reset();

            float dt = 1f / 60f;
            int maxSteps = (int)(55f * 60f);
            for (int i = 0; i < maxSteps && !stage.IsComplete; i++)
            {
                stage.Advance(pilot.Decide(sim, dt), dt);
            }

            Assert.That(stage.IsComplete, Is.True, "QA pilot deve completar o pastoreio tambem no preset Easy.");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
        }

        // --- Rodada 2: relaxamento de 20 s, distração por qualquer flor e
        // Yuna perdida entre flores (somente no Normal) ---

        private static FlowerHouseLayout CreateCloseCallLayout(FlowerRarity flowerRarity)
        {
            // Yuna em (0,2), Nanda em (0,4): distancia de 2,0 m (acerto nos
            // dois modos). Flor-alvo em (0,5.5), no caminho da Yuna ao seguir
            // a fada para o norte; flor distante apenas para o POI inicial.
            float distractionRadius = flowerRarity == FlowerRarity.Rare ? 2.2f : 1.35f;
            return new FlowerHouseLayout(
                -10f, 10f, 0f, 20f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 4f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 19f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("alvo", 0f, 5.5f, flowerRarity, standRadius: 0.9f, distractionRadius: distractionRadius),
                    new FlowerPoiSpec("longe", 8f, 18f, FlowerRarity.Common)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        [Test]
        public void CallHit_NormalConsumesTwentySecondCooldown_EasyConsumesShortCooldown()
        {
            var normal = new FlowerHouseSimulation(CreateCloseCallLayout(FlowerRarity.Common));
            Assert.That(normal.EffectiveCallCooldownSeconds, Is.EqualTo(20f).Within(0.0001f));

            normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(normal.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));
            Assert.That(normal.CallCooldownRemaining, Is.EqualTo(20f).Within(0.001f),
                "Acerto no Normal consome o relaxamento de 20 s.");

            // Chamados durante o relaxamento nao registram nem renovam o foco.
            for (int i = 0; i < 20; i++)
            {
                normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            }

            Assert.That(normal.TotalCallsCount, Is.EqualTo(1),
                "Durante os 20 s nenhum novo chamado e aceito.");
            Assert.That(normal.FocusRemaining, Is.LessThan(4.0f),
                "O foco decai sem renovacao durante o relaxamento.");

            var easy = new FlowerHouseSimulation(CreateCloseCallLayout(FlowerRarity.Common), easyMode: true);
            Assert.That(easy.EffectiveCallCooldownSeconds, Is.EqualTo(0.55f).Within(0.0001f));

            easy.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(easy.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));
            Assert.That(easy.CallCooldownRemaining, Is.EqualTo(0.55f).Within(0.001f),
                "No Easy o acerto continua consumindo so 0,55 s.");

            for (int i = 0; i < 12; i++)
            {
                easy.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), 0.05f);
            }

            Assert.That(easy.CallCooldownRemaining, Is.EqualTo(0f).Within(0.001f));
            easy.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(easy.TotalCallsCount, Is.EqualTo(2),
                "Passados os 0,55 s o Easy aceita novo chamado.");
        }

        [Test]
        public void CallMiss_NormalConsumesOnlyShortCooldown()
        {
            // CreateCallRangeLayout: 8,0 m de distancia — fora do raio Normal.
            var normal = new FlowerHouseSimulation(CreateCallRangeLayout());
            normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);

            Assert.That(normal.GirlState, Is.EqualTo(GirlHerdingState.Distracted));
            Assert.That(normal.CallCooldownRemaining, Is.EqualTo(0.55f).Within(0.001f),
                "Chamado no vazio consome so o cooldown curto anti-spam, nao os 20 s.");

            for (int i = 0; i < 12; i++)
            {
                normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), 0.05f);
            }

            Assert.That(normal.CallCooldownRemaining, Is.EqualTo(0f).Within(0.001f));
            normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(normal.TotalCallsCount, Is.EqualTo(2),
                "Apos 0,55 s ja da para tentar de novo.");
            Assert.That(normal.CallCooldownRemaining, Is.EqualTo(0.55f).Within(0.001f));
        }

        [Test]
        public void CommonFlower_DistractsOnNormal_ButNotOnEasy()
        {
            var normal = new FlowerHouseSimulation(CreateCloseCallLayout(FlowerRarity.Common));
            normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(normal.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            bool distracted = false;
            for (int i = 0; i < 80; i++)
            {
                normal.Advance(new FlowerHouseInputFrame(0f, 0.35f, 0f, callPressed: false), 0.05f);
                if (normal.GirlState == GirlHerdingState.Distracted && normal.ActivePoiIndex == 0)
                {
                    distracted = true;
                    break;
                }
            }

            Assert.That(distracted, Is.True,
                "No Normal, passar perto de uma flor comum distrai a Yuna apos a imunidade inicial.");

            var easy = new FlowerHouseSimulation(CreateCloseCallLayout(FlowerRarity.Common), easyMode: true);
            easy.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(easy.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            for (int i = 0; i < 60; i++)
            {
                easy.Advance(new FlowerHouseInputFrame(0f, 0.35f, 0f, callPressed: false), 0.05f);
            }

            Assert.That(easy.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                "No Easy, flor comum nao distrai: ela continua seguindo apos 3 s.");
            Assert.That(easy.FocusRemaining, Is.GreaterThan(0f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RareFlower_DistractsInBothModes(bool easyMode)
        {
            var sim = new FlowerHouseSimulation(CreateCloseCallLayout(FlowerRarity.Rare), easyMode: easyMode);
            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            bool distracted = false;
            for (int i = 0; i < 80; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0.35f, 0f, callPressed: false), 0.05f);
                if (sim.GirlState == GirlHerdingState.Distracted && sim.ActivePoiIndex == 0)
                {
                    distracted = true;
                    break;
                }
            }

            Assert.That(distracted, Is.True,
                $"Flor rara distrai nos dois modos (easyMode={easyMode}).");
        }

        private static FlowerHouseLayout CreateAdmireLayout()
        {
            // Sem chamados: Yuna em (0,2) perto da flor A (0,3.2); flor B em (0,6.5).
            return new FlowerHouseLayout(
                -10f, 10f, 0f, 20f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 19f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 19.5f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("flor-a", 0f, 3.2f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("flor-b", 0f, 6.5f, FlowerRarity.Common, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        [Test]
        public void Admiring_NormalStaysOnSameFlower_EasyWandersToNext()
        {
            var normal = new FlowerHouseSimulation(CreateAdmireLayout());
            Assert.That(normal.ActivePoiIndex, Is.EqualTo(0));

            for (int i = 0; i < 240; i++)
            {
                normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), 0.05f);
            }

            Assert.That(normal.ActivePoiIndex, Is.EqualTo(0),
                "No Normal ela fica perdida na mesma flor apos admirar (12 s sem trocar).");
            Assert.That(normal.LastVisitedPoiIndex, Is.EqualTo(0));
            Assert.That(normal.IsAdmiringFlower, Is.True);
            Assert.That(normal.GirlZ, Is.LessThan(4.2f),
                "Ela nao se desloca para a flor B sozinha.");

            var easy = new FlowerHouseSimulation(CreateAdmireLayout(), easyMode: true);
            bool wanderedToB = false;
            for (int i = 0; i < 240; i++)
            {
                easy.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), 0.05f);
                if (easy.ActivePoiIndex == 1)
                {
                    wanderedToB = true;
                }
            }

            Assert.That(wanderedToB, Is.True,
                "No Easy ela termina de admirar a flor A e vaga para a flor B.");
        }

        [Test]
        public void FocusExpiry_NormalGetsLostAtNearestFlower()
        {
            // POI inicial e a flor do sul (0,0.5), atras da Yuna. Ela segue a
            // fada para o norte em velocidade maxima; quando o foco expira,
            // a flor vizinha e a do meio (3,10) — nao a do sul nem a distante.
            var layout = new FlowerHouseLayout(
                -12f, 12f, 0f, 22f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 4f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 21f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("sul", 0f, 0.5f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("meio", 3f, 10f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("longe", -8f, 17f, FlowerRarity.Common, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());

            var sim = new FlowerHouseSimulation(layout);
            Assert.That(sim.ActivePoiIndex, Is.EqualTo(0), "POI inicial: flor do sul.");

            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            bool expired = false;
            for (int i = 0; i < 200; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 1f, 0f, callPressed: false), 0.05f);
                if (sim.GirlState == GirlHerdingState.Distracted)
                {
                    expired = true;
                    break;
                }
            }

            Assert.That(expired, Is.True, "O foco deve expirar com a fada voando para longe.");
            Assert.That(sim.ActivePoiIndex, Is.EqualTo(1),
                "Ao expirar o foco, ela se perde na flor mais proxima (a do meio).");
        }

        [Test]
        public void QaPilot_CompletesHerdingOnNormalWithTwentySecondCooldown()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());
            IStageSimulation<FlowerHouseInputFrame> stage = sim;
            IStageQaPilot<FlowerHouseSimulation, FlowerHouseInputFrame> pilot = new FlowerHouseQaPilot();
            pilot.Reset();

            float dt = 1f / 60f;
            // Orcamento de 240 s: cada ciclo de chamado rende no maximo
            // 4,6 s de follow e custa 20 s de cooldown no Normal.
            int maxSteps = (int)(240f * 60f);
            for (int i = 0; i < maxSteps && !stage.IsComplete; i++)
            {
                stage.Advance(pilot.Decide(sim, dt), dt);
            }

            Assert.That(stage.IsComplete, Is.True,
                $"QA pilot deve completar o pastoreio no Normal com cooldown de 20 s (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, estado={sim.GirlState}).");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
        }
    }
}
