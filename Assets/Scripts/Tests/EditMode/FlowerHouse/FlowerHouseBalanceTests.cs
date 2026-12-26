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
            // Foco cheio: a 12 m a fada esta dentro do raio Easy (13,0),
            // entao o foco nao queima (contrato de 2026-12-21).
            Assert.That(easy.FocusRemaining, Is.GreaterThan(7.8f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Follow_PersistsWhileFairyWithinRadius_AndGivesUpOnlyWhenFairyLeavesRadius(bool easyMode)
        {
            // Contrato novo (decisao de Sergio, 2026-12-21, playtest do
            // jardim9): a janela de foco NAO interrompe a perseguicao
            // enquanto a fada estiver dentro do raio do chamado — a
            // janela antiga (4,6 s queimando 2,15x com a fada longe)
            // criava o vai-e-volta na praca da fonte. Ela so desiste
            // quando a fada sai do raio e a abandona.
            // Layout aberto e deterministico: menina em (0,2), fada em
            // (0,6) — 4 m, dentro dos dois raios — e uma unica flor
            // longe ao norte so para a selecao pos-desistencia ter alvo.
            var layout = new FlowerHouseLayout(
                -12f, 12f, 0f, 40f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 6f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 38f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("longe", 0f, 30f, FlowerRarity.Common, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());

            var sim = new FlowerHouseSimulation(layout, easyMode: easyMode);
            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));
            float focusAtStart = sim.FocusRemaining;

            // Fada voando para o norte a meia entrada (2,7 m/s contra
            // 2,25 m/s dela): ela acompanha sem alcancar e sem perder
            // a fada do raio por 5 s inteiros.
            for (int i = 0; i < 100; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0.5f, 0f, callPressed: false), 0.05f);
            }

            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                $"Com a fada dentro do raio, ela continua seguindo apos 5 s (easyMode={easyMode}).");
            Assert.That(sim.FocusRemaining, Is.EqualTo(focusAtStart).Within(0.001f),
                "O foco nao queima enquanto a fada esta dentro do raio do chamado.");

            // Fada foge a toda velocidade (5,4 m/s) para o canto
            // noroeste — longe da saida, para no Easy ela nao completar
            // a fase sem querer no meio da fuga —, sai do raio e a
            // abandona: ai sim ela desiste e volta ao Distracted.
            bool gaveUp = false;
            for (int i = 0; i < 240 && !gaveUp; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(-1f, 1f, 0f, callPressed: false), 0.05f);
                gaveUp = sim.GirlState == GirlHerdingState.Distracted;
            }

            Assert.That(gaveUp, Is.True,
                $"Ela so desiste quando a fada sai do raio e a abandona (easyMode={easyMode}).");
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

        private static FlowerHouseLayout CreatePassByLayout(FlowerRarity rarity)
        {
            // Menina em (0,2), fada em (0,8) e a flor a 0,8 m da rota
            // reta dela (0, 5): ela passa colada na flor seguindo a fada.
            return new FlowerHouseLayout(
                -10f, 10f, 0f, 24f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 8f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 22f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("flor-do-caminho", 0.8f, 5f, rarity, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CommonFlower_DoesNotDistractWhileFollowing_InEitherMode(bool easyMode)
        {
            // Contrato novo (2026-12-21): flor nenhuma distrai no meio
            // da perseguicao — a distracao no caminho era metade do
            // vai-e-volta do jardim9. A fada foge a meia entrada
            // (2,7 m/s > 2,25 m/s dela): ela nunca alcanca, nunca sai
            // do raio, e passa colada na flor comum sem desviar.
            var sim = new FlowerHouseSimulation(CreatePassByLayout(FlowerRarity.Common), easyMode: easyMode);
            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            for (int i = 0; i < 60; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0.5f, 0f, callPressed: false), 0.05f);
            }

            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                $"Flor comum no caminho nao distrai durante a perseguicao (easyMode={easyMode}).");
            Assert.That(sim.GirlZ, Is.GreaterThan(5f),
                "Ela atravessou a altura da flor seguindo a fada, sem parar nela.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RareFlower_DoesNotDistractWhileFollowing_InEitherMode(bool easyMode)
        {
            // Nem a flor rara quebra a perseguicao (2026-12-21): o
            // magnetismo das raras vive na selecao do estado Distracted,
            // nao no meio do seguimento.
            var sim = new FlowerHouseSimulation(CreatePassByLayout(FlowerRarity.Rare), easyMode: easyMode);
            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            for (int i = 0; i < 60; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0.5f, 0f, callPressed: false), 0.05f);
            }

            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                $"Flor rara no caminho nao distrai durante a perseguicao (easyMode={easyMode}).");
            Assert.That(sim.GirlZ, Is.GreaterThan(5f),
                "Ela atravessou a altura da flor seguindo a fada, sem parar nela.");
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
        public void FollowGiveUp_WhenFairyFliesOutOfRadius_NeverGoesBackToTheSouthernFlower()
        {
            // Yuna comeca em Z 0,2 (piso inicial -0,8): o POI inicial e a
            // flor do sul (0,0.5). Ela segue a fada, que foge a toda
            // velocidade, sai do raio e a abandona. Ao desistir, a
            // selecao resolve PARA CIMA — nunca a flor do sul, que ficou
            // para tras, e nunca pelo pulo lateral da mesma faixa (regra
            // de Sergio, 2026-12-21: se tiver que voltar, e para cima).
            // A saida fica no canto oposto (10,21), longe do ponto de
            // abandono: desde a porta que sempre sai (2026-12-22), a
            // fada estacionada junto a porta faria a Yuna SAIR em vez
            // de desistir — este teste mede a desistencia, nao a porta
            // (a porta tem os testes ExitGate_*/ExitDoor_*).
            var layout = new FlowerHouseLayout(
                -12f, 12f, 0f, 22f,
                girlStartX: 0f, girlStartZ: 0.2f,
                fairyStartX: 0f, fairyStartZ: 2.2f, fairyStartY: 1.6f,
                exitX: 10f, exitZ: 21f, exitRadius: 1.5f,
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

            bool gaveUp = false;
            for (int i = 0; i < 200; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 1f, 0f, callPressed: false), 0.05f);
                if (sim.GirlState == GirlHerdingState.Distracted)
                {
                    gaveUp = true;
                    break;
                }
            }

            Assert.That(gaveUp, Is.True, "Ela desiste quando a fada foge para fora do raio e a abandona.");
            Assert.That(sim.ActivePoiIndex, Is.Not.EqualTo(0),
                "Ao desistir, ela nunca volta para a flor do sul, que ficou para tras.");
            Assert.That(sim.ActivePoiIndex, Is.EqualTo(2),
                "A perseguicao longa ate o fundo do jardim eleva o piso (maior Z dela - 1) acima de todas as flores; a selecao escolhe a mais ao norte disponivel (longe), nunca a do sul.");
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

            Assert.That(stage.IsComplete, Is.True,
                $"Com a rua diagonal curva de pedra reaberta ao sul dos bancos, o piloto deve completar a fase (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, estado={sim.GirlState}, despertadas={sim.AwakenedFlowerCount}/{sim.TotalFlowerCount}).");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
            Assert.That(sim.AwakenedFlowerCount, Is.GreaterThanOrEqualTo(sim.RequiredAwakenedForExit),
                "A conta do portao (14) deve ser satisfeita antes da travessia do portao norte.");
        }
    }
}
