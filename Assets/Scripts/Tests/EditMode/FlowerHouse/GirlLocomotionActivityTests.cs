using System;
using NUnit.Framework;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Tests
{
    /// <summary>
    /// Critério da locomoção por deslocamento real (Sérgio,
    /// 2026-12-21: "se ela parou de se movimentar fisicamente, ela
    /// tem que parar de movimentar os pés"). O bug: o caminho do
    /// NavMesh reportava ao sim a velocidade desejada do steering e
    /// a Yuna trocava o passo parada contra um obstáculo. A correção
    /// faz o GirlAIController reportar só a velocidade que o
    /// GirlLocomotionActivity mede do deslocamento real — estes
    /// testes fixam o medidor (limiar + histerese + suavização), a
    /// obediência do sim à velocidade reportada e a pose final do
    /// rig (parada = Idle, andando = Walk). A prova visual no
    /// runtime (captura dela encostada numa borda, pés quietos) é
    /// feita no Mac, fora daqui.
    /// </summary>
    [TestFixture]
    public sealed class GirlLocomotionActivityTests
    {
        private const float Dt = 1f / 60f;

        private static void FeedConstantSpeed(GirlLocomotionActivity activity, float speedMetersPerSecond, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                activity.Tick(speedMetersPerSecond * Dt, Dt);
            }
        }

        private static void FeedZero(GirlLocomotionActivity activity, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                activity.Tick(0f, Dt);
            }
        }

        [Test]
        public void SustainedZeroDisplacement_NeverMovesAndReportsZero()
        {
            var activity = new GirlLocomotionActivity();

            FeedZero(activity, 180);

            Assert.That(activity.IsMoving, Is.False);
            Assert.That(activity.EffectiveSpeedMetersPerSecond, Is.EqualTo(0f));
            Assert.That(activity.SmoothedSpeedMetersPerSecond, Is.EqualTo(0f));
        }

        [Test]
        public void RealWalking_EntersMovingAndReportsMeasuredSpeed()
        {
            var activity = new GirlLocomotionActivity();

            // Um único tick de marcha real (2,65 m/s) já cruza o
            // limiar de entrada pela suavização rápida.
            activity.Tick(FlowerHouseSimulation.GirlSkipSpeed * Dt, Dt);
            Assert.That(activity.IsMoving, Is.True);

            FeedConstantSpeed(activity, FlowerHouseSimulation.GirlSkipSpeed, 60);
            Assert.That(
                activity.EffectiveSpeedMetersPerSecond,
                Is.EqualTo(FlowerHouseSimulation.GirlSkipSpeed).Within(0.05f));
        }

        [Test]
        public void WalkingThenBlocked_StopsFeetAfterShortSettle_NotInstantly()
        {
            var activity = new GirlLocomotionActivity();
            FeedConstantSpeed(activity, FlowerHouseSimulation.GirlSkipSpeed, 60);
            Assert.That(activity.IsMoving, Is.True);

            // Primeiro tick encostada no obstáculo: a suavização
            // ainda carrega a marcha — nada de desligar num frame só
            // (anti-piscada).
            activity.Tick(0f, Dt);
            Assert.That(activity.IsMoving, Is.True);
            Assert.That(activity.EffectiveSpeedMetersPerSecond, Is.GreaterThan(1.0f));

            // Deslocamento ~zero sustentado por 0,5 s: os pés param.
            FeedZero(activity, 30);
            Assert.That(activity.IsMoving, Is.False);
            Assert.That(activity.EffectiveSpeedMetersPerSecond, Is.EqualTo(0f));
        }

        [Test]
        public void BriefDipWhileWalking_DoesNotFlickerOff()
        {
            var activity = new GirlLocomotionActivity();
            FeedConstantSpeed(activity, FlowerHouseSimulation.GirlSkipSpeed, 60);

            // Três ticks sem deslocamento (raspão/frame perdido) no
            // meio da marcha não desligam a locomoção.
            FeedZero(activity, 3);
            Assert.That(activity.IsMoving, Is.True);

            FeedConstantSpeed(activity, FlowerHouseSimulation.GirlSkipSpeed, 10);
            Assert.That(activity.IsMoving, Is.True);
        }

        [Test]
        public void SlowCreepAboveExitThreshold_OnceMoving_StaysMoving()
        {
            var activity = new GirlLocomotionActivity();
            FeedConstantSpeed(activity, FlowerHouseSimulation.GirlSkipSpeed, 60);

            // Deslize lento sustentado (0,15 m/s — abaixo do limiar
            // de ENTRADA, acima do de SAÍDA): a histerese mantém a
            // locomoção ligada e a velocidade reportada é a medida.
            FeedConstantSpeed(activity, 0.15f, 120);
            Assert.That(activity.IsMoving, Is.True);
            Assert.That(activity.EffectiveSpeedMetersPerSecond, Is.EqualTo(0.15f).Within(0.02f));
        }

        [Test]
        public void SubThresholdCreepFromRest_NeverEntersMoving()
        {
            var activity = new GirlLocomotionActivity();

            // O mesmo 0,15 m/s a partir do repouso nunca cruza o
            // limiar de entrada: sem marcha real, pés parados.
            FeedConstantSpeed(activity, 0.15f, 120);
            Assert.That(activity.IsMoving, Is.False);
            Assert.That(activity.EffectiveSpeedMetersPerSecond, Is.EqualTo(0f));
        }

        [Test]
        public void ClampJitterWhileStill_DoesNotEnterMoving()
        {
            var activity = new GirlLocomotionActivity();

            // Jitter de grampo contra obstáculo: solavancos isolados
            // de 5 mm em ticks alternados, por 2 s.
            for (int i = 0; i < 120; i++)
            {
                activity.Tick(i % 2 == 0 ? 0.005f : 0f, Dt);
            }

            Assert.That(activity.IsMoving, Is.False);
            Assert.That(activity.EffectiveSpeedMetersPerSecond, Is.EqualTo(0f));
        }

        [Test]
        public void NonPositiveDt_IsIgnored()
        {
            var activity = new GirlLocomotionActivity();

            activity.Tick(10f, 0f);
            activity.Tick(10f, -0.5f);

            Assert.That(activity.IsMoving, Is.False);
            Assert.That(activity.SmoothedSpeedMetersPerSecond, Is.EqualTo(0f));
        }

        [Test]
        public void ReportedSpeed_DrivesRigPose_IdleWhenStopped_WalkWhenMoving()
        {
            var activity = new GirlLocomotionActivity();

            FlowerHouseYunaAnimFrame stopped = FlowerHouseYunaRigState.EvaluateFrame(
                FlowerHouseFacingDirection.Up,
                skipCycle: 1.5f,
                normalizedSpeed: activity.EffectiveSpeedMetersPerSecond / FlowerHouseSimulation.GirlSkipSpeed,
                herdingState: GirlHerdingState.FollowingFairy,
                isAdmiring: false,
                elapsedSeconds: 3.0f);
            Assert.That(stopped.Clip, Is.EqualTo(FlowerHouseYunaAnimClip.Idle));

            FeedConstantSpeed(activity, FlowerHouseSimulation.GirlSkipSpeed, 30);
            FlowerHouseYunaAnimFrame walking = FlowerHouseYunaRigState.EvaluateFrame(
                FlowerHouseFacingDirection.Up,
                skipCycle: 1.5f,
                normalizedSpeed: activity.EffectiveSpeedMetersPerSecond / FlowerHouseSimulation.GirlSkipSpeed,
                herdingState: GirlHerdingState.FollowingFairy,
                isAdmiring: false,
                elapsedSeconds: 3.5f);
            Assert.That(walking.Clip, Is.EqualTo(FlowerHouseYunaAnimClip.Walk));
        }

        [Test]
        public void ExternalStep_WithZeroReportedSpeed_KeepsSpeedAndCycleFrozen()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());
            float initialCycle = sim.GirlSkipCycle;

            // É o que o controlador reporta quando o medidor diz
            // "parada": o sim obedece — velocidade zero e ciclo
            // congelado, mesmo com um alvo de steering ativo por trás.
            sim.ApplyExternalGirlStep(sim.GirlX, sim.GirlZ, facingX: 0f, facingZ: 1f, speed: 0f, dt: Dt);

            Assert.That(sim.GirlSpeed, Is.EqualTo(0f));
            Assert.That(sim.GirlSkipCycle, Is.EqualTo(initialCycle));
        }

        [Test]
        public void ExternalStep_WithMeasuredSpeed_AdvancesCycleByMeasuredAmount()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());
            float initialCycle = sim.GirlSkipCycle;

            // Deslocamento real de 0,2 m em 0,1 s = velocidade
            // medida de 2,0 m/s — é esse o valor que o controlador
            // passa a reportar (não mais a intenção de 2,5+ do
            // steering).
            sim.ApplyExternalGirlStep(sim.GirlX, sim.GirlZ - 0.2f, facingX: 0f, facingZ: -1f, speed: 2.0f, dt: 0.1f);

            Assert.That(sim.GirlSpeed, Is.EqualTo(2.0f).Within(0.001f));
            Assert.That(sim.GirlSkipCycle, Is.EqualTo(initialCycle + 2.0f * 0.1f * 3.15f).Within(0.01f));
        }
    }
}
