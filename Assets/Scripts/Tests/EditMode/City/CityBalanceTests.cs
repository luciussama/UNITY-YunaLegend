using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    /// <summary>
    /// Balanceamento aprovado em 2026-12-20 (auditoria, item 8):
    /// Normal com janela do abafador de 1,8 s e recarga de 1,5 s apos sucesso;
    /// Easy (toggle global) com ativo de 3,2 s, recarga de 1,5 s, enchimento
    /// de overload de 0,60/s e pausa de sobrecarga de 0,8 s.
    /// </summary>
    [TestFixture]
    public sealed class CityBalanceTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void NormalMode_ExposesBalancedDurations()
        {
            var run = new CityRun();

            Assert.IsFalse(run.EasyMode);
            Assert.AreEqual(1.8f, run.ActiveDurationSeconds, 0.0001f);
            Assert.AreEqual(3.0f, run.ExpiryRechargeSeconds, 0.0001f);
            Assert.AreEqual(1.5f, run.PostSuccessRechargeSeconds, 0.0001f);
            Assert.AreEqual(0.85f, run.OverloadFillRate, 0.0001f);
            Assert.AreEqual(1.6f, run.OverwhelmedPauseSeconds, 0.0001f);
            Assert.AreEqual(0.85f, run.PassageOpenThreshold, 0.0001f);
            Assert.AreEqual(1.8f, CityRun.EarmuffActiveDuration, 0.0001f);
            Assert.AreEqual(1.5f, CityRun.EarmuffPostSuccessRechargeDuration, 0.0001f);
        }

        [Test]
        public void EasyMode_ExposesEasyPresetDurations()
        {
            var run = new CityRun(easyMode: true);

            Assert.IsTrue(run.EasyMode);
            Assert.AreEqual(3.2f, run.ActiveDurationSeconds, 0.0001f);
            Assert.AreEqual(1.5f, run.ExpiryRechargeSeconds, 0.0001f);
            Assert.AreEqual(0f, run.PostSuccessRechargeSeconds, 0.0001f,
                "No Easy o reset gratuito apos a travessia volta (recarga pos-sucesso 0 s).");
            Assert.AreEqual(0.60f, run.OverloadFillRate, 0.0001f);
            Assert.AreEqual(0.8f, run.OverwhelmedPauseSeconds, 0.0001f);
            Assert.AreEqual(0.60f, run.PassageOpenThreshold, 0.0001f);
            Assert.AreEqual(0.60f, CityRun.EasyBlockerPassageOpenThreshold, 0.0001f);
        }

        [Test]
        public void EasyUnusedPulse_StaysActivePastNormalWindow_AndRechargesInOnePointFiveSeconds()
        {
            CityRun run = StartRun(easyMode: true);
            run.Step(new CityInputFrame(0f, 0f, true, false), Dt);
            Assert.AreEqual(CityEarmuffState.Active, run.EarmuffState);

            StepSeconds(run, 2.0f);
            Assert.AreEqual(CityEarmuffState.Active, run.EarmuffState,
                "No Easy o pulso continua ativo depois da janela de 1,8 s do Normal.");

            StepSeconds(run, 1.3f);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);
            Assert.That(run.EarmuffTimer, Is.InRange(1.3f, 1.5f));

            StepSeconds(run, 1.6f);
            Assert.AreEqual(CityEarmuffState.Ready, run.EarmuffState);
        }

        [Test]
        public void EasySuccessfulCrossing_ResetsImmediatelyWithoutRecharge()
        {
            CityRun run = EnterFirstGate(easyMode: true);
            for (int i = 0; i < 120 && run.PassedBarrierCount == 0; i++)
            {
                run.Step(new CityInputFrame(1f, 0f, true, false), Dt);
            }

            Assert.AreEqual(1, run.PassedBarrierCount);
            Assert.AreEqual(CityEarmuffState.Ready, run.EarmuffState,
                "No Easy, a travessia bem-sucedida volta a resetar o abafador sem recarga.");
            Assert.AreEqual(0f, run.EarmuffTimer, 0.00001f);
            Assert.AreEqual(1f, run.EarmuffNormalizedCharge, 0.00001f);
        }

        [Test]
        public void NormalSuccessfulCrossing_RechargesForOnePointFiveSeconds()
        {
            CityRun run = EnterFirstGate(easyMode: false);
            for (int i = 0; i < 120 && run.PassedBarrierCount == 0; i++)
            {
                run.Step(new CityInputFrame(1f, 0f, true, false), Dt);
            }

            Assert.AreEqual(1, run.PassedBarrierCount);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState,
                "No Normal, o sucesso nao reseta gratis: recarga de 1,5 s.");
            Assert.AreEqual(1.5f, run.EarmuffTimer, 0.00001f);

            run.Step(default, 1.5f);
            Assert.AreEqual(CityEarmuffState.Ready, run.EarmuffState);
        }

        [Test]
        public void EasyOverload_FillsSlowerAndPauseEndsSoonerThanNormal()
        {
            CityRun normal = StartRun(easyMode: false);
            int normalSteps = StepsUntilOverwhelmed(normal);
            Assert.AreEqual(CityPhase.OverwhelmedPause, normal.Phase);

            CityRun easy = StartRun(easyMode: true);
            int easySteps = StepsUntilOverwhelmed(easy);
            Assert.AreEqual(CityPhase.OverwhelmedPause, easy.Phase);

            Assert.Greater(easySteps, normalSteps,
                "Com enchimento de 0,60/s, o Easy deve demorar mais para sobrecarregar que o Normal (0,85/s).");

            StepSeconds(easy, 0.9f);
            Assert.AreEqual(CityPhase.Exploring, easy.Phase, "A pausa do Easy dura 0,8 s.");

            StepSeconds(normal, 0.9f);
            Assert.AreEqual(CityPhase.OverwhelmedPause, normal.Phase, "A pausa do Normal dura 1,6 s.");
            StepSeconds(normal, 0.8f);
            Assert.AreEqual(CityPhase.Exploring, normal.Phase);
        }

        private static int StepsUntilOverwhelmed(CityRun run)
        {
            CityPedestrianState ped = run.Pedestrians[0];
            int steps = 0;
            while (run.Phase == CityPhase.Exploring && steps < 600)
            {
                ped.X = run.PlayerX + 0.9f;
                ped.Z = run.PlayerZ;
                run.Step(new CityInputFrame(0f, 0f, false, false), 0.05f);
                steps++;
            }

            return steps;
        }

        private static void StepSeconds(CityRun run, float totalSeconds)
        {
            const float dt = 0.05f;
            int steps = (int)System.Math.Ceiling(totalSeconds / dt);
            for (int i = 0; i < steps; i++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, false), dt);
            }
        }

        private static CityRun StartRun(bool easyMode)
        {
            var run = new CityRun(easyMode: easyMode);
            var pilot = new CityQaPilot();
            for (int i = 0; i < 1000 && run.Phase == CityPhase.Opening; i++)
            {
                run.Step(pilot.Decide(run, Dt), Dt);
            }

            Assert.AreEqual(CityPhase.Exploring, run.Phase);
            return run;
        }

        private static CityRun EnterFirstGate(bool easyMode)
        {
            CityRun run = StartRun(easyMode);
            for (int i = 0; i < 120; i++)
            {
                run.Step(new CityInputFrame(1f, 0f, false, false), Dt);
            }

            run.Step(new CityInputFrame(0f, 0f, true, false), Dt);
            run.Step(default, 0.2f);
            for (int i = 0; i < 120 && run.PlayerX < -10.65f; i++)
            {
                run.Step(new CityInputFrame(1f, 0f, false, false), Dt);
            }

            Assert.IsTrue(run.IsEarmuffActive);
            Assert.AreEqual(0, run.PassedBarrierCount);
            return run;
        }
    }
}
