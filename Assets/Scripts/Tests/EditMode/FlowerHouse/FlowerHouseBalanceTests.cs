using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.FlowerHouse.Core;
using YunaLegend.Shared.Core;

namespace YunaLegend.FlowerHouse.Tests
{
    /// <summary>
    /// Balanceamento da Casa de Flores (auditoria de dificuldade de
    /// 2026-12-20, item 10 + rodada 2 do playtest + Rodada A do
    /// refinamento): Normal com foco de 4,6 s, relaxamento de 9 s após
    /// chamado que acerta, distração por qualquer flor e Yuna pulando
    /// lateralmente entre flores sem retroceder; Easy (toggle global)
    /// com foco de 8,0 s, raio de 13,0 m, cooldown de 0,55 s, distração só
    /// por raras e vagar livre entre flores. Sem fail state nos dois modos.
    /// Os comportamentos novos da Rodada A (bônus rítmico, piso de
    /// progresso, portão de saída, florescimento) têm testes dedicados em
    /// FlowerHouseRefinementTests.
    /// </summary>
    [TestFixture]
    public sealed class FlowerHouseBalanceTests
    {
        private static FlowerHouseLayout CreateCallRangeLayout()
        {
            // Yuna em (0,2), Nanda em (0,14): distancia de 12,0 m — fora
            // do raio Normal (10,5) e dentro do raio Easy (13,0). (Era
            // 8,0 m contra os raios antigos 7,2/9,0; a geometria subiu
            // junto com os raios da decisão de Sérgio de 2026-12-21.)
            return new FlowerHouseLayout(
                -10f, 10f, 0f, 20f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 14f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 19f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec> { new FlowerPoiSpec("p1", 8f, 2f, FlowerRarity.Common) },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        [Test]
        public void NormalPreset_Focus46_AndCallRadius105()
        {
            var sim = new FlowerHouseSimulation(CreateCallRangeLayout());

            Assert.That(sim.EasyMode, Is.False);
            Assert.That(sim.FocusDuration, Is.EqualTo(4.6f).Within(0.0001f));
            Assert.That(sim.EffectiveCallRadius, Is.EqualTo(10.5f).Within(0.0001f));
            Assert.That(FlowerHouseSimulation.BaseFocusDuration, Is.EqualTo(4.6f).Within(0.0001f));
        }

        [Test]
        public void EasyPreset_Focus80_AndCallRadius130()
        {
            var sim = new FlowerHouseSimulation(CreateCallRangeLayout(), easyMode: true);

            Assert.That(sim.EasyMode, Is.True);
            Assert.That(sim.FocusDuration, Is.EqualTo(8.0f).Within(0.0001f));
            Assert.That(sim.EffectiveCallRadius, Is.EqualTo(13.0f).Within(0.0001f));
        }

        [Test]
        public void CallAtTwelveMeters_WhiffsOnNormal_AndConnectsOnEasy()
        {
            var normal = new FlowerHouseSimulation(CreateCallRangeLayout());
            normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(normal.TotalCallsCount, Is.EqualTo(1));
            Assert.That(normal.GirlState, Is.EqualTo(GirlHerdingState.Distracted),
                "A 12,0 m o chamado Normal (raio 10,5) nao alcanca a Yuna.");

            var easy = new FlowerHouseSimulation(CreateCallRangeLayout(), easyMode: true);
            easy.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(easy.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                "A 12,0 m o chamado Easy (raio 13,0) alcanca a Yuna.");
            // 8,0 s menos o decaimento do primeiro tick (fada a 12 m > FarFairyDistance).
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
        public void QaPilot_OnEasyPreset_DrivesStraightToTheSealedContour()
        {
            // Estado pós-revogação das passarelas (2026-12-21
            // 17:21): no Easy o portão não exige flores (conta 0),
            // então o piloto vai direto pela rota de saída — e para
            // na barreira do contorno (pinch/volta, Z ~54), porque
            // o portão não tem caminho pelo chão de contorno
            // (flood-fill em docs/ia/flowerhouse-remocao-
            // passarelas-2026-12-21/). A fase não completa nem no
            // Easy neste estado, por decisão de design.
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

            Assert.That(stage.IsComplete, Is.False,
                "Sem caminho de contorno ao portão, o Easy também não completa neste estado.");
            Assert.That(sim.GirlState, Is.Not.EqualTo(GirlHerdingState.GoalReached));
            Assert.That(sim.GirlZ, Is.GreaterThan(50f),
                $"O piloto Easy deve levar a Yuna até a barreira do contorno ao norte da fonte (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}).");
        }

        // --- Rodada 2 + Rodada A: relaxamento de 9 s (era 20 s), distração
        // por qualquer flor e Yuna perdida entre flores (somente no Normal) ---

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
        public void CallHit_NormalConsumesNineSecondCooldown_EasyConsumesShortCooldown()
        {
            var normal = new FlowerHouseSimulation(CreateCloseCallLayout(FlowerRarity.Common));
            Assert.That(normal.EffectiveCallCooldownSeconds, Is.EqualTo(9f).Within(0.0001f));
            Assert.That(FlowerHouseSimulation.NormalCallCooldownSeconds, Is.EqualTo(9.0f).Within(0.0001f));
            Assert.That(FlowerHouseSimulation.RhythmBonusWindowSeconds, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(FlowerHouseSimulation.RhythmBonusSeconds, Is.EqualTo(1.5f).Within(0.0001f));
            Assert.That(FlowerHouseSimulation.NormalFollowSpeedMultiplier, Is.EqualTo(0.85f).Within(0.0001f));

            normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(normal.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));
            Assert.That(normal.CallCooldownRemaining, Is.EqualTo(9f).Within(0.001f),
                "Acerto no Normal consome o relaxamento de 9 s (Rodada A; era 20 s).");
            Assert.That(normal.CallBeatWindowActive, Is.False,
                "A janela do bonus ritmico so abre quando o relaxamento expira.");

            // Chamados durante o relaxamento nao registram nem renovam o foco.
            for (int i = 0; i < 20; i++)
            {
                normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            }

            Assert.That(normal.TotalCallsCount, Is.EqualTo(1),
                "Durante os 9 s nenhum novo chamado e aceito.");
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
            // CreateCallRangeLayout: 12,0 m de distancia — fora do raio Normal.
            var normal = new FlowerHouseSimulation(CreateCallRangeLayout());
            normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);

            Assert.That(normal.GirlState, Is.EqualTo(GirlHerdingState.Distracted));
            Assert.That(normal.CallCooldownRemaining, Is.EqualTo(0.55f).Within(0.001f),
                "Chamado no vazio consome so o cooldown curto anti-spam, nao os 9 s.");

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
        public void Admiring_NormalHopsLaterallyToNextFlower_EasyWandersToNext()
        {
            // Rodada A: no Normal ela nao fica estatica — apos admirar a
            // flor A, pula para a flor B (mesma faixa, sem retroceder).
            // Com apenas duas flores, ao terminar B o piso de progresso
            // exclui A e o fallback do Core pode devolve-la a A; por isso
            // o teste afirma a ida a B e o despertar das duas, nao a
            // posicao final.
            var normal = new FlowerHouseSimulation(CreateAdmireLayout());
            Assert.That(normal.ActivePoiIndex, Is.EqualTo(0));

            bool hoppedToB = false;
            float maxGirlZ = normal.GirlZ;
            for (int i = 0; i < 240; i++)
            {
                normal.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), 0.05f);
                if (normal.ActivePoiIndex == 1)
                {
                    hoppedToB = true;
                }

                if (normal.GirlZ > maxGirlZ)
                {
                    maxGirlZ = normal.GirlZ;
                }
            }

            Assert.That(hoppedToB, Is.True,
                "No Normal, apos admirar a flor A ela pula para a flor B em vez de ficar estatica.");
            Assert.That(maxGirlZ, Is.GreaterThan(5.5f),
                "Ela se desloca ate a flor B (Z 6,5) sozinha, sem chamado.");
            Assert.That(normal.GetFlowerBloomStage(0), Is.GreaterThanOrEqualTo(1),
                "Admirar a flor A a desperta (estagio >= 1).");
            Assert.That(normal.GetFlowerBloomStage(1), Is.GreaterThanOrEqualTo(1),
                "Admirar a flor B tambem a desperta.");
            Assert.That(normal.AwakenedFlowerCount, Is.EqualTo(2));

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
        public void FocusExpiry_NormalHopsLaterallyAboveProgressFloor()
        {
            // Yuna comeca em Z 0,2 (piso inicial -0,8): o POI inicial e a
            // flor do sul (0,0.5). Ela segue a fada para o norte; quando o
            // foco expira, o pulo lateral escolhe a flor do meio (3,10) —
            // menor |dZ| entre as flores acima do piso — nunca a do sul,
            // que ficou atras do piso de progresso.
            var layout = new FlowerHouseLayout(
                -12f, 12f, 0f, 22f,
                girlStartX: 0f, girlStartZ: 0.2f,
                fairyStartX: 0f, fairyStartZ: 2.2f, fairyStartY: 1.6f,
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
                "Ao expirar o foco, ela pula para a flor do meio (menor |dZ| acima do piso).");
            Assert.That(layout.FlowerPois[sim.ActivePoiIndex].Z, Is.GreaterThanOrEqualTo(sim.ProgressFloorZ),
                "A flor escolhida nunca fica atras do piso de progresso.");
        }

        [Test]
        public void QaPilot_OnNormalWithNineSecondCooldown_StopsAtTheSealedContour()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());
            IStageSimulation<FlowerHouseInputFrame> stage = sim;
            IStageQaPilot<FlowerHouseSimulation, FlowerHouseInputFrame> pilot = new FlowerHouseQaPilot();
            pilot.Reset();

            float dt = 1f / 60f;
            // Orcamento de 600 s (Rodada B): o piloto desperta
            // flores ao longo do caminho com o relaxamento de 9 s
            // (7,5 s com o bonus ritmico); cada ciclo rende no
            // maximo 4,6 s de follow. Estado pós-revogação das
            // passarelas (2026-12-21 17:21): ele desperta 14 —
            // a conta do portao (14 de 20) é satisfeita — mas o
            // portao de trelica nao tem caminho pelo chao de
            // contorno (flood-fill em docs/ia/flowerhouse-
            // remocao-passarelas-2026-12-21/), entao a fase nao
            // completa: o que falta é o caminho, nao a conta.
            int maxSteps = (int)(600f * 60f);
            for (int i = 0; i < maxSteps && !stage.IsComplete; i++)
            {
                stage.Advance(pilot.Decide(sim, dt), dt);
            }

            Assert.That(stage.IsComplete, Is.False,
                $"Sem caminho de contorno ao portao, a fase nao completa neste estado (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, estado={sim.GirlState}, despertadas={sim.AwakenedFlowerCount}/{sim.TotalFlowerCount}).");
            Assert.That(sim.GirlState, Is.Not.EqualTo(GirlHerdingState.GoalReached));
            Assert.That(sim.AwakenedFlowerCount, Is.EqualTo(14),
                "O piloto desperta deterministicamente 14 flores neste estado (a conta do portao).");
            Assert.That(sim.AwakenedFlowerCount, Is.GreaterThanOrEqualTo(sim.RequiredAwakenedForExit),
                "A conta do portao é satisfeita — o que falta é o caminho.");
        }
    }
}
