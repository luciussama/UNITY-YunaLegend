using System;
using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Tests
{
    /// <summary>
    /// Rodada B do refinamento da FlowerHouse — insetinhos cômicos
    /// (desenho aprovado por Sérgio em 2026-12-20): admirar uma flor com
    /// moradores por 2,0 s contínuos libera os insetos, que perseguem a
    /// Yuna a 3,4 m/s; ao chegarem a 1,2 m ela foge correndo (×1,6)
    /// para outro vaso sem retroceder do piso de progresso. Chamado da
    /// fada encerra a perseguição; timeout de 4 s manda o inseto de
    /// volta; recarga de 25 s por flor; no máximo uma perseguição ativa;
    /// no Easy os insetos nunca saem.
    /// </summary>
    [TestFixture]
    public sealed class FlowerHouseInsectTests
    {
        private const float Dt = 0.05f;

        // Yuna nasce sobre a flor A (com insetos). B é o vaso lateral de
        // fuga na mesma faixa; C fica atrás do piso de progresso com
        // |ΔZ| menor que B, para provar que o piso vence a proximidade.
        private static FlowerHouseLayout CreateInsectLayout()
        {
            return new FlowerHouseLayout(
                -14f, 14f, 0f, 24f,
                girlStartX: 0f, girlStartZ: 5f,
                fairyStartX: 0f, fairyStartZ: 7f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 23f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("a-insetos", 0f, 5f, FlowerRarity.Rare, standRadius: 1.30f, hasInsects: true),
                    new FlowerPoiSpec("b-fuga", 6f, 7f, FlowerRarity.Common, standRadius: 1.25f),
                    new FlowerPoiSpec("c-atras", 1f, 3.9f, FlowerRarity.Common, standRadius: 1.25f)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        private static FlowerHouseLayout CreateLongChaseLayout(bool secondHasInsects)
        {
            return new FlowerHouseLayout(
                -14f, 14f, 0f, 24f,
                girlStartX: -11f, girlStartZ: 5f,
                fairyStartX: -11f, fairyStartZ: 7f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 23f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>
                {
                    new FlowerPoiSpec("a-insetos", -11f, 5f, FlowerRarity.Rare, standRadius: 1.30f, hasInsects: true),
                    new FlowerPoiSpec("b-longe", 11f, 5f, FlowerRarity.Rare, standRadius: 1.30f, hasInsects: secondHasInsects)
                },
                obstacles: new List<FlowerHouseObstacleSpec>());
        }

        private static void Advance(FlowerHouseSimulation sim, int ticks, bool call = false)
        {
            for (int i = 0; i < ticks; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: call), Dt);
            }
        }

        private static void AdvanceUntil(FlowerHouseSimulation sim, Func<bool> condition, int maxTicks, string because)
        {
            for (int i = 0; i < maxTicks && !condition(); i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), Dt);
            }

            Assert.That(condition(), Is.True, because);
        }

        [Test]
        public void AdmiringInsectFlowerForTwoSeconds_ReleasesInsects()
        {
            var sim = new FlowerHouseSimulation(CreateInsectLayout());
            int releasedPoi = -1;
            sim.InsectsReleased += poi => releasedPoi = poi;

            Advance(sim, 38); // 1,9 s: ainda admirando, sem insetos
            Assert.That(releasedPoi, Is.EqualTo(-1), "insetos saíram antes dos 2,0 s");
            Assert.That(sim.InsectActive, Is.False);

            AdvanceUntil(sim, () => releasedPoi >= 0, 20, "insetos não saíram após 2,0 s de admiração");
            Assert.That(releasedPoi, Is.EqualTo(0));
            Assert.That(sim.InsectState, Is.EqualTo(InsectState.Chasing));
            Assert.That(sim.InsectHomePoiIndex, Is.EqualTo(0));
        }

        [Test]
        public void InsectCatch_MakesGirlFleeLaterallyAboveProgressFloor()
        {
            var sim = new FlowerHouseSimulation(CreateInsectLayout());
            int fleeFrom = -1;
            int fleeTo = -1;
            float floorAtFlee = float.NaN;
            sim.GirlFleeing += (from, to) =>
            {
                fleeFrom = from;
                fleeTo = to;
                floorAtFlee = sim.ProgressFloorZ;
            };

            AdvanceUntil(sim, () => fleeTo >= 0, 200, "a fuga não começou");
            Assert.That(fleeFrom, Is.EqualTo(0), "fuga deveria partir da flor com insetos");
            Assert.That(fleeTo, Is.EqualTo(1), "fuga deveria ir para B (C está atrás do piso)");
            Assert.That(sim.Layout.FlowerPois[fleeTo].Z, Is.GreaterThanOrEqualTo(floorAtFlee));
            Assert.That(sim.IsFleeing, Is.True);

            AdvanceUntil(sim, () => !sim.IsFleeing && sim.IsAdmiringFlower, 400, "ela não retomou a admiração no vaso de fuga");
            Assert.That(sim.ActivePoiIndex, Is.EqualTo(1));
            Assert.That(sim.InsectState, Is.EqualTo(InsectState.Returning), "chegada ao vaso de fuga deveria encerrar a perseguição");
        }

        [Test]
        public void FairyCallDuringFlee_EndsChaseAndCancelsFlee()
        {
            var sim = new FlowerHouseSimulation(CreateInsectLayout());
            int chaseEndedPoi = -1;
            sim.InsectChaseEnded += poi => chaseEndedPoi = poi;

            AdvanceUntil(sim, () => sim.IsFleeing, 200, "a fuga não começou");
            Advance(sim, 10); // 0,5 s fugindo: o inseto já saiu de perto da flor dele

            sim.ApplyExternalFairyPosition(sim.GirlX + 1.5f, sim.GirlZ);
            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), Dt);

            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));
            Assert.That(sim.IsFleeing, Is.False);
            Assert.That(chaseEndedPoi, Is.EqualTo(0));
            Assert.That(sim.InsectState, Is.EqualTo(InsectState.Returning));
        }

        [Test]
        public void ChaseTimeout_ReturnsInsectWhileGirlStillFlees()
        {
            var sim = new FlowerHouseSimulation(CreateLongChaseLayout(secondHasInsects: false));
            float releasedAt = -1f;
            float endedAt = -1f;
            sim.InsectsReleased += _ => releasedAt = sim.ElapsedSeconds;
            sim.InsectChaseEnded += _ => endedAt = sim.ElapsedSeconds;

            AdvanceUntil(sim, () => endedAt >= 0f, 400, "a perseguição não terminou por timeout");
            Assert.That(endedAt - releasedAt, Is.EqualTo(FlowerHouseSimulation.InsectChaseTimeoutSeconds).Within(0.2f));
            Assert.That(sim.InsectState, Is.EqualTo(InsectState.Returning));
            Assert.That(sim.IsFleeing, Is.True, "a fuga de 22 m deveria durar mais que o timeout de 4 s");
        }

        [Test]
        public void InsectCooldown_BlocksSecondReleaseFor25Seconds()
        {
            var sim = new FlowerHouseSimulation(CreateInsectLayout());
            var releaseTimes = new List<float>();
            sim.InsectsReleased += _ => releaseTimes.Add(sim.ElapsedSeconds);

            AdvanceUntil(sim, () => releaseTimes.Count == 1, 200, "primeira saída não aconteceu");
            float firstRelease = releaseTimes[0];

            // Ela foge para B, o inseto volta, ela pula de volta para A e
            // admira de novo — mas a recarga de 25 s segura a segunda saída.
            AdvanceUntil(sim, () => sim.ElapsedSeconds >= firstRelease + 24f, 1200, "relógio não avançou");
            Assert.That(releaseTimes.Count, Is.EqualTo(1), "segunda saída antes da recarga de 25 s");

            AdvanceUntil(sim, () => releaseTimes.Count == 2, 1200, "segunda saída não aconteceu após a recarga");
            Assert.That(releaseTimes[1] - firstRelease, Is.GreaterThanOrEqualTo(FlowerHouseSimulation.InsectPoiCooldownSeconds));
        }

        [Test]
        public void EasyMode_NeverReleasesInsects()
        {
            var sim = new FlowerHouseSimulation(CreateInsectLayout(), easyMode: true);
            int releases = 0;
            sim.InsectsReleased += _ => releases++;

            Advance(sim, 200); // 10 s: ela vaga entre as flores, inclusive a de insetos
            Assert.That(releases, Is.EqualTo(0));
            Assert.That(sim.InsectActive, Is.False);
            Assert.That(sim.IsFleeing, Is.False);
        }

        [Test]
        public void OnlyOneChaseActive_SecondFlowerWaitsForInsectToReturn()
        {
            var sim = new FlowerHouseSimulation(CreateLongChaseLayout(secondHasInsects: true));
            var releasedPois = new List<int>();
            sim.InsectsReleased += poi => releasedPois.Add(poi);

            AdvanceUntil(sim, () => releasedPois.Count == 1, 200, "primeira saída não aconteceu");
            Assert.That(releasedPois[0], Is.EqualTo(0));

            // Fuga longa até B (também com insetos): enquanto o inseto de
            // A não volta para casa, B não libera os dela.
            AdvanceUntil(sim, () => sim.ActivePoiIndex == 1 && sim.IsAdmiringFlower, 600, "ela não chegou a admirar B");
            Assert.That(releasedPois.Count, Is.EqualTo(1), "B liberou insetos com a perseguição de A ainda ativa");
            Assert.That(sim.InsectActive, Is.True);

            AdvanceUntil(sim, () => releasedPois.Count == 2, 600, "B não liberou os insetos depois que o de A voltou");
            Assert.That(releasedPois[1], Is.EqualTo(1));
        }

        [Test]
        public void FleeSpeed_IsFasterThanDistractedHop()
        {
            var sim = new FlowerHouseSimulation(CreateLongChaseLayout(secondHasInsects: false));
            AdvanceUntil(sim, () => sim.IsFleeing, 200, "a fuga não começou");

            float startX = sim.GirlX;
            float startZ = sim.GirlZ;
            Advance(sim, 20); // 1,0 s de fuga
            float dx = sim.GirlX - startX;
            float dz = sim.GirlZ - startZ;
            float fleeSpeed = (float)Math.Sqrt(dx * dx + dz * dz);

            // Velocidade de distração pura é 2,95 m/s com modulação de
            // pose 0,78–1,20; a fuga ×1,6 deve ficar bem acima dela.
            Assert.That(fleeSpeed, Is.GreaterThan(FlowerHouseSimulation.GirlDistractedSpeed * 1.25f),
                $"velocidade de fuga medida {fleeSpeed:F2} m/s");
            Assert.That(fleeSpeed, Is.LessThan(FlowerHouseSimulation.GirlDistractedSpeed * FlowerHouseSimulation.FleeSpeedMultiplier * 1.25f),
                $"velocidade de fuga medida {fleeSpeed:F2} m/s acima do esperado");
        }
    }
}
