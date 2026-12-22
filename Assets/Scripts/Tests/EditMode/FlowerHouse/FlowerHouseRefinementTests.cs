using System;
using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Tests
{
    /// <summary>
    /// Rodada A do refinamento da FlowerHouse (aprovada por Sérgio em
    /// 2026-12-20): relaxamento do chamado de 9 s com bônus rítmico da
    /// fada regente (−1,5 s ao acertar até 0,4 s após a expiração), piso
    /// de progresso (Yuna pula lateralmente entre flores sem retroceder),
    /// comentários poéticos ao chegar numa nova flor, florescimento em
    /// 3 estágios e portão de saída (2/3 das flores despertadas no
    /// Normal; livre no Easy). Seguir a fada no Normal é ×0,85.
    /// </summary>
    [TestFixture]
    public sealed class FlowerHouseRefinementTests
    {
        private const float Dt = 0.05f;

        // Fada fixada a leste da Yuna a cada tick: chamado sempre acerta e
        // ela segue para leste sem distrações (a única flor fica longe).
        private static FlowerHouseLayout CreateRhythmLayout()
        {
            return new FlowerHouseLayout(
                -12f, 12f, 0f, 24f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 4f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 23f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("longe", -8f, 19f, FlowerRarity.Common)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        private static void PinFairyEast(FlowerHouseSimulation sim, float offset)
        {
            sim.ApplyExternalFairyPosition(sim.GirlX + offset, sim.GirlZ);
        }

        private static void AdvancePinned(FlowerHouseSimulation sim, int ticks, bool call)
        {
            for (int i = 0; i < ticks; i++)
            {
                PinFairyEast(sim, 2f);
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: call), Dt);
            }
        }

        private static void AdvanceUntilCooldownExpires(FlowerHouseSimulation sim)
        {
            for (int i = 0; i < 400 && sim.CallCooldownRemaining > 0f; i++)
            {
                PinFairyEast(sim, 2f);
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
            }

            Assert.That(sim.CallCooldownRemaining, Is.EqualTo(0f).Within(0.001f),
                "O relaxamento deve expirar dentro do orcamento de ticks.");
        }

        [Test]
        public void RhythmBonus_HitWithinBeatWindow_ShortensNextCooldownToSevenPointFive()
        {
            var sim = new FlowerHouseSimulation(CreateRhythmLayout());

            AdvancePinned(sim, 1, call: true);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));
            Assert.That(sim.CallCooldownRemaining, Is.EqualTo(9f).Within(0.001f));
            Assert.That(sim.CallBeatWindowActive, Is.False,
                "Durante o relaxamento a janela do bonus nao esta ativa.");

            AdvanceUntilCooldownExpires(sim);
            Assert.That(sim.CallBeatWindowActive, Is.True,
                "A janela de 0,4 s abre no tick em que o relaxamento longo expira.");

            // Acerto dentro da janela: proximo relaxamento cai para 7,5 s.
            AdvancePinned(sim, 1, call: true);
            Assert.That(sim.CallCooldownRemaining, Is.EqualTo(7.5f).Within(0.001f),
                "Acerto ate 0,4 s apos a expiracao reduz o proximo relaxamento para 7,5 s.");

            // O bonus encadeia: a expiracao do relaxamento reduzido tambem
            // abre a janela.
            AdvanceUntilCooldownExpires(sim);
            Assert.That(sim.CallBeatWindowActive, Is.True);
            AdvancePinned(sim, 1, call: true);
            Assert.That(sim.CallCooldownRemaining, Is.EqualTo(7.5f).Within(0.001f),
                "Acertos consecutivos no pulso mantem o relaxamento em 7,5 s.");
        }

        [Test]
        public void RhythmBonus_LateHit_KeepsNineSecondCooldown()
        {
            var sim = new FlowerHouseSimulation(CreateRhythmLayout());

            AdvancePinned(sim, 1, call: true);
            Assert.That(sim.CallCooldownRemaining, Is.EqualTo(9f).Within(0.001f));

            AdvanceUntilCooldownExpires(sim);
            Assert.That(sim.CallBeatWindowActive, Is.True);

            // Espera a janela fechar (0,4 s) e um pouco mais.
            AdvancePinned(sim, 12, call: false);
            Assert.That(sim.CallBeatWindowActive, Is.False,
                "Passados 0,4 s da expiracao, a janela do bonus fecha.");

            AdvancePinned(sim, 1, call: true);
            Assert.That(sim.CallCooldownRemaining, Is.EqualTo(9f).Within(0.001f),
                "Acerto tardio (fora da janela) consome o relaxamento cheio de 9 s.");
        }

        [Test]
        public void RhythmBonus_MissWithinBeatWindow_ConsumesShortCooldownOnly()
        {
            var sim = new FlowerHouseSimulation(CreateRhythmLayout());

            AdvancePinned(sim, 1, call: true);
            AdvanceUntilCooldownExpires(sim);
            Assert.That(sim.CallBeatWindowActive, Is.True);

            // Fada longe a oeste: chamado no vazio dentro da janela.
            // 12 m > raio Normal atual (10,5); eram 10 m contra o raio
            // antigo de 7,2 — a distância subiu junto com o raio
            // (decisão de Sérgio de 2026-12-21).
            sim.ApplyExternalFairyPosition(sim.GirlX - 12f, sim.GirlZ);
            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), Dt);

            Assert.That(sim.CallCooldownRemaining, Is.EqualTo(0.55f).Within(0.001f),
                "Erro dentro da janela consome so o cooldown curto; o bonus e do acerto.");
        }

        // Pastoreio de teste: fada voa a frente da Yuna em direcao ao
        // objetivo e chama com acerto garantido quando o cooldown zera.
        private static void HerdToward(
            FlowerHouseSimulation sim,
            float goalX,
            float goalZ,
            int maxTicks,
            Func<FlowerHouseSimulation, bool> stopWhen)
        {
            for (int i = 0; i < maxTicks; i++)
            {
                if (stopWhen != null && stopWhen(sim))
                {
                    return;
                }

                float tx = goalX - sim.GirlX;
                float tz = goalZ - sim.GirlZ;
                float tLen = (float)Math.Sqrt(tx * tx + tz * tz);
                float dirX = tLen > 0.001f ? tx / tLen : 0f;
                float dirZ = tLen > 0.001f ? tz / tLen : 1f;
                float leash = Math.Min(sim.GirlState == GirlHerdingState.FollowingFairy ? 3.2f : 2.6f, tLen);
                float desiredX = sim.GirlX + dirX * leash;
                float desiredZ = sim.GirlZ + dirZ * leash;

                float dx = desiredX - sim.FairyX;
                float dz = desiredZ - sim.FairyZ;
                float len = (float)Math.Sqrt(dx * dx + dz * dz);
                float moveX = len > 0.22f ? dx / len : 0f;
                float moveZ = len > 0.22f ? dz / len : 0f;

                bool call = (sim.GirlState == GirlHerdingState.Distracted || sim.FocusRemaining < 0.35f)
                    && sim.DistanceBetweenFairyAndGirl() <= sim.EffectiveCallRadius * 0.85f
                    && sim.CallCooldownRemaining <= 0f;

                sim.Advance(new FlowerHouseInputFrame(moveX, moveZ, 0f, call), Dt);
                if (sim.IsComplete)
                {
                    return;
                }
            }
        }

        private static FlowerHouseLayout CreateFloorLayout()
        {
            // Flor rara "tras" em (0,11.5) com raio de distracao 2,65:
            // depois que a Yuna avanca ate Z 12,6 o piso (11,6) a exclui,
            // embora ela continue ao alcance fisico da distracao. A Yuna
            // comeca a leste (3,9) para a fase 1 ser curta e sobrar foco
            // para a travessia da fase 2; a flor do norte fica longe o
            // bastante (Z 14,6) para nao distrair durante a travessia.
            return new FlowerHouseLayout(
                -12f, 12f, 0f, 24f,
                girlStartX: 3f, girlStartZ: 9f,
                fairyStartX: 3f, fairyStartZ: 11f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 23f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("tras", 0f, 11.5f, FlowerRarity.Rare, standRadius: 0.9f, distractionRadius: 2.65f),
                    new FlowerPoiSpec("norte", 0f, 14.6f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("sul", 0f, 2f, FlowerRarity.Common, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        [Test]
        public void ProgressFloor_ExpiryAndDistraction_NeverChooseFlowerBelowFloor()
        {
            FlowerHouseLayout layout = CreateFloorLayout();
            var sim = new FlowerHouseSimulation(layout);

            // Fase 1: conduz ate Z >= 12,6 (piso >= 11,6, acima da flor
            // "tras" em Z 11,5) desviando dela pelo leste. O objetivo fica
            // bem ao norte para a fada nao estacionar no alvo e a Yuna nao
            // parar a 0,85 m dela antes de cruzar Z 12,6.
            HerdToward(sim, 4f, 16f, 600, s => s.GirlZ >= 12.6f);
            Assert.That(sim.GirlZ, Is.GreaterThanOrEqualTo(12.6f),
                $"O pastoreio deve alcancar Z 12,6 (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}).");
            Assert.That(sim.ProgressFloorZ, Is.GreaterThan(11.5f),
                "Pre-condicao: o piso de progresso ja passou da flor de tras (Z 11,5).");
            Assert.That(sim.GetFlowerBloomStage(0), Is.EqualTo(0),
                "A flor de tras nao foi admirada no caminho (desvio pelo leste).");

            // Fase 2: cruza para oeste na altura Z ~12,7, passando dentro
            // do raio de distracao da flor de tras enquanto segue a fada.
            // O piso deve impedir a distracao para tras; ao expirar o
            // foco, a selecao lateral escolhe a flor do norte.
            bool distractedToBack = false;
            bool crossedBackRadiusWhileFollowing = false;
            bool selectedNorth = false;
            for (int i = 0; i < 400; i++)
            {
                HerdToward(sim, -5f, 12.8f, 1, null);

                float dxBack = layout.FlowerPois[0].X - sim.GirlX;
                float dzBack = layout.FlowerPois[0].Z - sim.GirlZ;
                float distBack = (float)Math.Sqrt(dxBack * dxBack + dzBack * dzBack);
                if (sim.GirlState == GirlHerdingState.FollowingFairy && distBack <= layout.FlowerPois[0].DistractionRadius)
                {
                    crossedBackRadiusWhileFollowing = true;
                }

                if (sim.GirlState == GirlHerdingState.Distracted && sim.ActivePoiIndex == 0)
                {
                    distractedToBack = true;
                    break;
                }

                if (sim.GirlState == GirlHerdingState.Distracted && sim.ActivePoiIndex == 1)
                {
                    selectedNorth = true;
                    break;
                }
            }

            Assert.That(crossedBackRadiusWhileFollowing, Is.True,
                "Pre-condicao: ela cruzou o raio de distracao da flor de tras seguindo a fada.");
            Assert.That(distractedToBack, Is.False,
                "Flor atras do piso nao distrai: ela nao desfaz o progresso.");
            Assert.That(selectedNorth, Is.True,
                "Ao expirar o foco, a selecao lateral escolhe a flor do norte (acima do piso).");
            Assert.That(layout.FlowerPois[sim.ActivePoiIndex].Z, Is.GreaterThanOrEqualTo(sim.ProgressFloorZ),
                "A flor selecionada respeita o piso de progresso.");
        }

        private static FlowerHouseLayout CreateHopLayout()
        {
            // Tres flores na mesma faixa: A (0,3.2), B (3,3.6), C (-3,3.4).
            // De A, o pulo lateral minimiza |dZ|: C (0,2) vence B (0,4).
            return new FlowerHouseLayout(
                -10f, 10f, 0f, 20f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 19f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 19.5f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("flor-a", 0f, 3.2f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("flor-b", 3f, 3.6f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("flor-c", -3f, 3.4f, FlowerRarity.Common, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        [Test]
        public void PostAdmireHop_MovesLaterally_AndCommentsOnArrival()
        {
            var sim = new FlowerHouseSimulation(CreateHopLayout());
            var awakenedEvents = new List<(int Poi, int Count)>();
            var commentedPois = new List<int>();
            sim.FlowerAwakened += (poi, count) => awakenedEvents.Add((poi, count));
            sim.GirlCommented += poi => commentedPois.Add(poi);

            Assert.That(sim.ActivePoiIndex, Is.EqualTo(0), "POI inicial: flor A (a mais proxima).");

            int firstHopTarget = -1;
            float minGirlZ = sim.GirlZ;
            for (int i = 0; i < 600 && !commentedPois.Contains(2); i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
                if (firstHopTarget < 0 && sim.ActivePoiIndex != 0)
                {
                    firstHopTarget = sim.ActivePoiIndex;
                }

                if (sim.GirlZ < minGirlZ)
                {
                    minGirlZ = sim.GirlZ;
                }
            }

            Assert.That(firstHopTarget, Is.EqualTo(2),
                "Apos admirar A, o pulo lateral escolhe C (menor |dZ|), nao B.");
            Assert.That(commentedPois, Does.Contain(2),
                "Ao chegar na nova flor apos o pulo, ela comenta (GirlCommented).");
            Assert.That(awakenedEvents.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(awakenedEvents[0], Is.EqualTo((0, 1)), "Primeiro despertar: flor A, contagem 1.");
            Assert.That(awakenedEvents[1], Is.EqualTo((2, 2)), "Segundo despertar: flor C, contagem 2.");
            Assert.That(minGirlZ, Is.GreaterThanOrEqualTo(2f),
                "Ela nunca retrocede abaixo do Z inicial durante os pulos.");
        }

        private static FlowerHouseLayout CreateGateLayout()
        {
            // 6 flores -> portao exige ceil(2/3 * 6) = 4 despertadas.
            // B/C ficam atras do piso apos o avanco; E/F flanqueiam a
            // saida para a segunda fase do teste.
            return new FlowerHouseLayout(
                -10f, 10f, 0f, 24f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 4f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 22f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("flor-a", 0f, 3.2f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("flor-b", 6f, 5f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("flor-c", -6f, 5f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("flor-d", 0f, 16f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("flor-e", 3f, 21f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("flor-f", -3f, 21f, FlowerRarity.Common, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        [Test]
        public void ExitGate_BelowOldRequirement_ExitsAnyway()
        {
            // Porta sempre sai (decisão de Sérgio, 2026-12-22, playtest
            // do jardim11): não existe número X ou Y de flores para a
            // porta abrir. RequiredAwakenedForExit (4 neste layout)
            // sobrevive só como referência interna da válvula
            // anti-soft-lock — a porta em si não tranca nunca.
            var sim = new FlowerHouseSimulation(CreateGateLayout());

            Assert.That(sim.TotalFlowerCount, Is.EqualTo(6));
            Assert.That(sim.RequiredAwakenedForExit, Is.EqualTo(4),
                "Referência interna: ceil(2/3 * 6) = 4 (não é mais exigência da porta).");

            // Fase 0: ela desperta a flor A sozinha.
            for (int i = 0; i < 200 && sim.AwakenedFlowerCount < 1; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
            }

            Assert.That(sim.AwakenedFlowerCount, Is.EqualTo(1));

            // Fase 1: pastoreio direto à saída com apenas 1/6
            // despertada — pela regra antiga a porta trancaria; pela
            // regra do Sérgio, pisou na entrada, saiu.
            HerdToward(sim, 0f, 22f, 2000, s => s.IsComplete);

            Assert.That(sim.IsComplete, Is.True,
                $"A porta abre sem exigência de flores (despertadas={sim.AwakenedFlowerCount}, z={sim.GirlZ:F1}).");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
            Assert.That(sim.AwakenedFlowerCount, Is.LessThan(4),
                "A conclusão não esperou a conta antiga de flores.");
        }

        [Test]
        public void ExitGate_EasyRequiresNoFlowers()
        {
            var sim = new FlowerHouseSimulation(CreateGateLayout(), easyMode: true);

            Assert.That(sim.RequiredAwakenedForExit, Is.EqualTo(0),
                "No Easy o portao nao exige flores despertadas.");

            HerdToward(sim, 0f, 22f, 2000, s => s.IsComplete);

            Assert.That(sim.IsComplete, Is.True,
                "No Easy ela completa sem precisar despertar flores.");
            Assert.That(sim.AwakenedFlowerCount, Is.LessThan(4),
                "A conclusao no Easy nao dependeu do portao (despertou menos que o minimo Normal).");
        }

        [Test]
        public void ExitGate_FairyParkedShortOfGate_EasyExitsInsteadOfTurningBack()
        {
            // Regressão do playtest do jardim10 (Sérgio, 2026-12-22):
            // a fada para um pouco ANTES do portão (0,19 contra a
            // saída em (0,22) — posição natural de quem guia) e a Yuna
            // "chegava" nela (raio de chegada 1,15) antes de entrar no
            // raio da saída (1,5): virava Distracted, a seleção de
            // flores apontava para o sul e ela voltava, presa na sala.
            // Com a corrida de saída, fada na zona do portão => o
            // destino é a saída e ela sai.
            var sim = new FlowerHouseSimulation(CreateGateLayout(), easyMode: true);

            HerdToward(sim, 0f, 19f, 3000, s => s.IsComplete);

            Assert.That(sim.IsComplete, Is.True,
                $"Com a fada parada antes do portão ela deve sair, não voltar (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, estado={sim.GirlState}).");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
        }

        [Test]
        public void ExitGate_FairyParkedShortOfGate_NormalExitsEvenBelowOldRequirement()
        {
            // Mesmo cenário no Normal, sem a conta antiga de flores:
            // pela regra do Sérgio (2026-12-22) a porta não tranca —
            // com a fada parada antes do portão, a corrida de saída a
            // leva até a entrada e ela sai, em vez de bloquear no
            // portão ou voltar para o sul.
            var sim = new FlowerHouseSimulation(CreateGateLayout());

            HerdToward(sim, 0f, 19f, 3000, s => s.IsComplete);

            Assert.That(sim.IsComplete, Is.True,
                $"Com a fada parada antes do portão ela deve sair também no Normal (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, estado={sim.GirlState}, despertadas={sim.AwakenedFlowerCount}).");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
            Assert.That(sim.AwakenedFlowerCount, Is.LessThan(4),
                "A saída não esperou a conta antiga de flores.");
        }

        [Test]
        public void ExitRun_FairyAtGate_GirlBeyondOldRing_ExitsInsteadOfTurningBack()
        {
            // Regressão do playtest do jardim13 (Sérgio, 2026-12-22):
            // "ela trava na saída da porta". No padrão natural de jogo
            // a fada chega à zona do portão e espera ENQUANTO a Yuna
            // ainda está a mais de 6 m da saída: pela regra antiga a
            // corrida de saída não engatava fora daquele anel, o
            // destino do seguimento era a fada, ela "chegava" nela e
            // virava Distracted a poucos metros da porta — loop na
            // saída, sem nunca pisar na zona. Pela regra nº 1 do
            // Sérgio (encostou na porta, sai), fada na zona do portão
            // + dentro do raio de chamado => o destino é a PORTA,
            // de qualquer distância do seguimento.
            var sim = new FlowerHouseSimulation(CreateGateLayout());

            // Fase 1: pastoreia até o meio do jardim (Z ~10).
            HerdToward(sim, 0f, 10f, 1500, s => s.GirlZ >= 9.5f);
            Assert.That(sim.GirlZ, Is.GreaterThanOrEqualTo(9.5f), "Setup: ela deve estar no meio do jardim.");

            // Fase 2: a fada voa sozinha até a zona do portão e para
            // em (0, 17.6) — a 4,4 m da saída (0,22): dentro da zona
            // nova (5,5), fora da antiga (4,0).
            for (int i = 0; i < 300 && sim.FairyZ < 17.6f; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 1f, 0f, callPressed: false), Dt);
            }
            Assert.That(sim.FairyZ, Is.GreaterThanOrEqualTo(17.6f), "Setup: a fada deve alcançar a zona do portão.");

            // Fase 3: chama (com reencontro se ela tiver vagado para
            // fora do raio) e espera a saída com a fada parada.
            for (int i = 0; i < 3000 && !sim.IsComplete; i++)
            {
                float dx = sim.FairyX - sim.GirlX;
                float dz = sim.FairyZ - sim.GirlZ;
                float dist = (float)Math.Sqrt(dx * dx + dz * dz);
                bool call = sim.GirlState != GirlHerdingState.FollowingFairy
                    && sim.CallCooldownRemaining <= 0f
                    && dist <= sim.EffectiveCallRadius;
                float moveX = 0f, moveZ = 0f;
                if (sim.GirlState != GirlHerdingState.FollowingFairy && dist > sim.EffectiveCallRadius)
                {
                    moveX = dx / dist;
                    moveZ = dz / dist;
                }
                else if (sim.GirlState == GirlHerdingState.FollowingFairy && sim.FairyZ < 17.6f)
                {
                    moveZ = 1f; // devolve a fada à zona do portão após o reencontro
                }

                sim.Advance(new FlowerHouseInputFrame(moveX, moveZ, 0f, call), Dt);
            }

            Assert.That(sim.IsComplete, Is.True,
                $"Com a fada parada na zona do portão ela deve sair, não voltar (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, estado={sim.GirlState}).");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
        }

        [Test]
        public void Call_FairyAlreadyOnTopOfHer_FollowDoesNotDieOnTheSameTick()
        {
            // Sonda do playtest do jardim13 (2026-12-22): chamado com
            // a fada a 0,06 m dela — o seguimento nascia e morria no
            // mesmo tick ("chegada" com deslocamento zero) e ainda
            // consumia o cooldown longo de 9 s. Chegada exige viagem
            // de verdade (>= 1,0 m desde o início do seguimento).
            var layout = new FlowerHouseLayout(
                -10f, 10f, 0f, 24f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 2.6f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 22f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("flor-a", 0f, 3.2f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("flor-b", 3f, 10f, FlowerRarity.Common, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
            var sim = new FlowerHouseSimulation(layout);

            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), Dt);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                "O chamado a 0,6 m deve iniciar o seguimento.");

            for (int i = 0; i < 40; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
            }
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                "Com a fada parada em cima dela e deslocamento zero, o seguimento não pode morrer por 'chegada'.");

            float zBefore = sim.GirlZ;
            for (int i = 0; i < 120; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 1f, 0f, callPressed: false), Dt);
            }
            Assert.That(sim.GirlZ, Is.GreaterThan(zBefore + 2f),
                "Quando a fada voa, ela segue de verdade (o seguimento está vivo).");
        }

        private static FlowerHouseLayout CreateFollowBreakLayout()
        {
            return new FlowerHouseLayout(
                -12f, 12f, 0f, 80f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 6f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 78f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("perto", 0.8f, 22f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("longe", -6f, 40f, FlowerRarity.Common, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        // Fada mantida 4 m à frente dela a cada tick: dentro do raio do
        // chamado, fora do raio de chegada — o seguimento só pode acabar
        // pela quebra por distração (regra 36).
        private static int AdvancePinnedUntilDistracted(FlowerHouseSimulation sim, int maxTicks)
        {
            for (int i = 0; i < maxTicks; i++)
            {
                sim.ApplyExternalFairyPosition(sim.GirlX, sim.GirlZ + 4f);
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
                if (sim.GirlState == GirlHerdingState.Distracted)
                {
                    return i + 1;
                }
            }

            return -1;
        }

        [Test]
        public void FollowBreak_Normal_DistractionInterruptsFollow_ToNearestFlower()
        {
            // Regra 36 (Sérgio, playtest do jardim15, 2026-12-22):
            // seguir a fada o tempo todo matou a impressão de TDAH.
            // Chamado nº 1: atraso determinístico = 3,2 + 0,618×3,4
            // ≈ 5,3 s de seguimento antes de a distração vencer.
            var sim = new FlowerHouseSimulation(CreateFollowBreakLayout());
            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), Dt);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            for (int i = 0; i < 80; i++) // 4,0 s: cedo demais para quebrar
            {
                sim.ApplyExternalFairyPosition(sim.GirlX, sim.GirlZ + 4f);
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
            }
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                "Ela segue por algum tempo de verdade antes de se distrair.");

            int ticks = AdvancePinnedUntilDistracted(sim, 80); // até +4,0 s
            Assert.That(ticks, Is.GreaterThan(0), "A distração deve interromper o seguimento.");
            float breakSeconds = 4.0f + ticks * Dt;
            Assert.That(breakSeconds, Is.InRange(4.8f, 6.0f),
                $"A quebra do chamado nº 1 no Normal deve cair perto de 5,3 s (foi {breakSeconds:F2} s).");
            Assert.That(sim.GirlTargetX, Is.EqualTo(0.8f).Within(0.01f),
                "Ao quebrar, ela vai admirar a flor MAIS PRÓXIMA.");
            Assert.That(sim.GirlTargetZ, Is.EqualTo(22f).Within(0.01f));
        }

        [Test]
        public void FollowBreak_Easy_FollowsMuchLongerBeforeDistraction()
        {
            // No Easy a quebra é bem mais rara (palavras dele: o problema
            // é "ainda mais quando não está no easy"). Chamado nº 1:
            // 6,5 + 0,618×5,0 ≈ 9,6 s de seguimento.
            var sim = new FlowerHouseSimulation(CreateFollowBreakLayout(), easyMode: true);
            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), Dt);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            for (int i = 0; i < 160; i++) // 8,0 s seguindo no Easy: nada de quebrar ainda
            {
                sim.ApplyExternalFairyPosition(sim.GirlX, sim.GirlZ + 4f);
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
            }
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                "No Easy ela segue por bem mais tempo antes de se distrair.");

            int ticks = AdvancePinnedUntilDistracted(sim, 80);
            Assert.That(ticks, Is.GreaterThan(0), "Mesmo no Easy, a distração chega — só demora mais.");
        }

        [Test]
        public void FollowBreak_NeverInterruptsTheExitRun()
        {
            // Na corrida de saída manda a regra 33 (a porta é absoluta):
            // a quebra por distração NÃO se aplica com a fada no portão.
            var layout = new FlowerHouseLayout(
                -10f, 10f, 0f, 24f,
                girlStartX: 0f, girlStartZ: 14f,
                fairyStartX: 0f, fairyStartZ: 19f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 22f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("flor", -5f, 6f, FlowerRarity.Common, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
            var sim = new FlowerHouseSimulation(layout);

            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), Dt);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                "Setup: fada na zona do portão + chamado = corrida de saída.");

            bool sawDistracted = false;
            for (int i = 0; i < 240 && !sim.IsComplete; i++) // até 12 s: além de qualquer atraso de quebra
            {
                sim.ApplyExternalFairyPosition(0f, 19f);
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
                sawDistracted |= sim.GirlState == GirlHerdingState.Distracted;
            }

            Assert.That(sawDistracted, Is.False,
                "Na corrida de saída ela não pode se distrair no meio do caminho.");
            Assert.That(sim.IsComplete, Is.True, "Ela deve sair pela porta.");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
        }

        [Test]
        public void ExitDoor_SteppingInWhileDistracted_ExitsWithoutAnyCall()
        {
            // O coração da regra do Sérgio (2026-12-22): "se a menina
            // pisou na entrada da porta, já faz a transição". Sem
            // chamado nenhum (ela nunca entra em FollowingFairy), a
            // curiosidade dela a leva de flor em flor até a flor que
            // fica NA porta — ao pisar na zona da saída a caminho do
            // stand dela, distraída mesmo, a fase completa (antes de
            // admirar a flor da porta: a pisada basta).
            var layout = new FlowerHouseLayout(
                -10f, 10f, 0f, 24f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 4f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 22f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("flor-a", 0f, 3.2f, FlowerRarity.Common, standRadius: 0.9f),
                    new FlowerPoiSpec("flor-porta", 0f, 22f, FlowerRarity.Common, standRadius: 0.9f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
            var sim = new FlowerHouseSimulation(layout);

            bool wasFollowing = false;
            for (int i = 0; i < 4000 && !sim.IsComplete; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
                wasFollowing |= sim.GirlState == GirlHerdingState.FollowingFairy;
            }

            Assert.That(wasFollowing, Is.False,
                "Sem chamados, ela nunca segue a fada — a saída é pela pisada na porta.");
            Assert.That(sim.IsComplete, Is.True,
                $"Distraída, ao pisar na entrada da porta ela sai (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, estado={sim.GirlState}).");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
            Assert.That(sim.AwakenedFlowerCount, Is.EqualTo(1),
                "Ela sai ao pisar na entrada, antes mesmo de admirar a flor da porta (só a flor A despertou).");
        }

        [Test]
        public void BloomStages_RiseZeroToTwo_AndAwakenedCountTracksStageOne()
        {
            var sim = new FlowerHouseSimulation(CreateHopLayout());
            var awakenedEvents = new List<(int Poi, int Count)>();
            sim.FlowerAwakened += (poi, count) => awakenedEvents.Add((poi, count));

            Assert.That(sim.TotalFlowerCount, Is.EqualTo(3));
            Assert.That(sim.RequiredAwakenedForExit, Is.EqualTo(2),
                "ceil(2/3 * 3) = 2.");
            Assert.That(sim.AwakenedFlowerCount, Is.EqualTo(0));
            for (int i = 0; i < 3; i++)
            {
                Assert.That(sim.GetFlowerBloomStage(i), Is.EqualTo(0), $"Flor {i} comeca em botao (estagio 0).");
            }

            for (int i = 0; i < 400 && sim.AwakenedFlowerCount < 1; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
            }

            Assert.That(sim.GetFlowerBloomStage(0), Is.EqualTo(1), "Admirar A: botao -> aberta.");
            Assert.That(sim.GetFlowerBloomStage(1), Is.EqualTo(0));
            Assert.That(sim.GetFlowerBloomStage(2), Is.EqualTo(0));
            Assert.That(awakenedEvents, Does.Contain((0, 1)));

            for (int i = 0; i < 400 && sim.AwakenedFlowerCount < 2; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
            }

            Assert.That(sim.GetFlowerBloomStage(2), Is.EqualTo(1), "O pulo lateral desperta C.");
            Assert.That(awakenedEvents, Does.Contain((2, 2)));

            // Readmirar A sobe para o estagio 2 (luminosa) sem contar de
            // novo. Sem chamados: ao terminar de admirar C ela pula para
            // A sozinha (menor |dZ|) e a readmira — um chamado no meio do
            // caminho a faria seguir a fada e o pulo seguinte excluiria A.
            for (int i = 0; i < 600 && sim.GetFlowerBloomStage(0) < 2; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
            }
            Assert.That(sim.GetFlowerBloomStage(0), Is.EqualTo(2),
                "Readmirar A: aberta -> luminosa.");
            Assert.That(sim.AwakenedFlowerCount, Is.EqualTo(2),
                "Estagio 2 nao incrementa a contagem de despertadas.");
            Assert.That(awakenedEvents.FindAll(e => e.Poi == 0).Count, Is.EqualTo(1),
                "FlowerAwakened dispara so na transicao 0 -> 1.");
        }

        [Test]
        public void FollowSpeed_NormalIsEightyFivePercentOfEasy()
        {
            float MeasureFollowDisplacement(bool easyMode)
            {
                var sim = new FlowerHouseSimulation(CreateRhythmLayout(), easyMode: easyMode);
                AdvancePinned(sim, 1, call: true);
                Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

                float startX = sim.GirlX;
                AdvancePinned(sim, 60, call: false);
                Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy),
                    "Ela deve seguir seguindo durante a janela de medicao (3 s).");
                return sim.GirlX - startX;
            }

            float normalDisplacement = MeasureFollowDisplacement(easyMode: false);
            float easyDisplacement = MeasureFollowDisplacement(easyMode: true);

            Assert.That(normalDisplacement, Is.GreaterThan(3f),
                "Pre-condicao: houve deslocamento real de follow no Normal.");
            Assert.That(normalDisplacement, Is.LessThan(easyDisplacement),
                "No Normal ela segue a fada com menos impeto que no Easy.");
            float ratio = normalDisplacement / easyDisplacement;
            // Tolerancia larga: o multiplicador de pose do skip oscila
            // (0,78-1,20) ao longo do ciclo, entao a razao medida carrega
            // um residuo de fase; o centro continua sendo x0,85.
            Assert.That(ratio, Is.EqualTo(0.85f).Within(0.10f),
                $"Velocidade de follow Normal deve ser x0,85 da do Easy (razao medida {ratio:F3}).");
        }
    }
}
