using System;
using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    [TestFixture]
    public sealed class CityEarmuffPassageTests
    {
        private const float Dt = 1f / 60f;

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void SuccessfulCrossing_ClosesBehindAndRechargesForOnePointFiveSeconds(int hz)
        {
            CityRun run = EnterFirstGate();
            int activations = run.EarmuffActivationsCount;
            float dt = 1f / hz;
            for (int i = 0; i < hz && run.PassedBarrierCount == 0; i++)
            {
                run.Step(new CityInputFrame(1f, 0f, true, false), dt);
            }

            // Balanceamento 2026-12-20: sem reset gratuito; a travessia
            // bem-sucedida entra em recarga de 1,5 s.
            Assert.AreEqual(1, run.PassedBarrierCount);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);
            Assert.AreEqual(CityRun.EarmuffPostSuccessRechargeDuration, run.EarmuffTimer, 0.00001f);
            Assert.AreEqual(0f, run.EarmuffNormalizedCharge);
            Assert.AreEqual(activations, run.EarmuffActivationsCount);
            AssertAllGatesClosed(run);

            run.Step(default, dt);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);
            AssertAllGatesClosed(run);
            run.Step(new CityInputFrame(0f, 0f, true, false), dt);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState,
                "Nao pode reativar durante a recarga pos-sucesso.");
            Assert.AreEqual(activations, run.EarmuffActivationsCount);

            run.Step(default, CityRun.EarmuffPostSuccessRechargeDuration);
            Assert.AreEqual(CityEarmuffState.Ready, run.EarmuffState);
            run.Step(new CityInputFrame(0f, 0f, true, false), dt);
            Assert.AreEqual(CityEarmuffState.Active, run.EarmuffState, "Apos a recarga, uma nova acao ativa.");
            Assert.AreEqual(activations + 1, run.EarmuffActivationsCount);
        }

        [Test]
        public void UnusedPulse_ExpiresAfterOnePointEightSeconds_AndRequiresThreeSecondRecharge()
        {
            CityRun run = StartRun();
            run.Step(new CityInputFrame(0f, 0f, true, false), Dt);
            run.Step(default, CityRun.EarmuffActiveDuration);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);
            Assert.AreEqual(CityRun.EarmuffRechargeDuration, run.EarmuffTimer, 0.00001f);
            AssertAllGatesClosed(run);
            run.Step(default, 2.99f);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);
            run.Step(default, 0.02f);
            Assert.AreEqual(CityEarmuffState.Ready, run.EarmuffState);
            Assert.AreEqual(0, run.PassedBarrierCount);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void ExpirationInsideGate_AllowsSafeExit_ButDoesNotRefundRecharge(int hz)
        {
            CityRun run = EnterFirstGate();
            run.Step(default, run.EarmuffTimer);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);
            Assert.AreEqual(0, run.PassedBarrierCount);
            float chargeTimer = run.EarmuffTimer;
            for (int i = 0; i < hz && run.PassedBarrierCount == 0; i++)
            {
                run.Step(new CityInputFrame(1f, 0f, false, false), 1f / hz);
                Assert.IsFalse(run.IsPenetratingSolidObstacle(run.PlayerX, run.PlayerZ, CityRun.PlayerRadius - 0.01f));
            }

            Assert.AreEqual(1, run.PassedBarrierCount);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);
            Assert.Greater(run.EarmuffTimer, 0f);
            Assert.Less(run.EarmuffTimer, chargeTimer);
            AssertAllGatesClosed(run);
        }

        [Test]
        public void CrossingAtDeadline_Wins_ButMovingBeyondDeadlineInOneStepDoesNot()
        {
            CityRun onTime = EnterFirstGate();
            float crossingTime = TimeToClearFirstGate(onTime);
            onTime.Step(default, onTime.EarmuffTimer - crossingTime - 0.0001f);
            onTime.Step(new CityInputFrame(1f, 0f, false, false), onTime.EarmuffTimer);
            Assert.AreEqual(1, onTime.PassedBarrierCount);
            Assert.AreEqual(CityEarmuffState.Recharging, onTime.EarmuffState,
                "Cruzar no prazo e sucesso: recarga curta pos-sucesso, sem reset gratuito.");
            Assert.AreEqual(CityRun.EarmuffPostSuccessRechargeDuration, onTime.EarmuffTimer, 0.00001f);

            CityRun late = EnterFirstGate();
            crossingTime = TimeToClearFirstGate(late);
            late.Step(default, late.EarmuffTimer - crossingTime + 0.02f);
            late.Step(new CityInputFrame(1f, 0f, false, false), crossingTime + 0.05f);
            Assert.AreEqual(1, late.PassedBarrierCount, "An occupied gate must remain safe to exit.");
            Assert.AreEqual(CityEarmuffState.Recharging, late.EarmuffState, "Crossing after the actual deadline is not a timely success.");
            Assert.Greater(late.EarmuffTimer, CityRun.EarmuffPostSuccessRechargeDuration,
                "Quem cruza apos o prazo mantem a recarga longa de expiracao, nao a curta pos-sucesso.");
        }

        [Test]
        public void ReversingInsideGate_DoesNotCountAsSuccess_AndResetRestoresFirstPassage()
        {
            CityRun run = EnterFirstGate();
            for (int i = 0; i < 30; i++)
            {
                run.Step(new CityInputFrame(-1f, 0f, false, false), Dt);
            }

            Assert.AreEqual(0, run.PassedBarrierCount);
            run.Step(default, run.EarmuffTimer);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);
            run.Reset();
            Assert.AreEqual(CityEarmuffState.Ready, run.EarmuffState);
            Assert.AreEqual(0, run.PassedBarrierCount);
            Assert.AreEqual("blk_portal_home_east", run.NextBarrierId);
            AssertAllGatesClosed(run);
        }

        private static CityRun StartRun()
        {
            var run = new CityRun();
            var pilot = new CityQaPilot();
            for (int i = 0; i < 1000 && run.Phase == CityPhase.Opening; i++)
            {
                run.Step(pilot.Decide(run, Dt), Dt);
            }

            Assert.AreEqual(CityPhase.Exploring, run.Phase);
            return run;
        }

        private static CityRun EnterFirstGate()
        {
            CityRun run = StartRun();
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
            Assert.That(run.PlayerX, Is.InRange(-10.7f, -10.5f));
            return run;
        }

        private static float TimeToClearFirstGate(CityRun run)
        {
            return (-10.6f + 0.48f + CityRun.PlayerRadius + 0.06f - run.PlayerX)
                / (CityRun.BaseMoveSpeed * 1.06f);
        }

        private static void AssertAllGatesClosed(CityRun run)
        {
            for (int i = 0; i < run.Catalog.StreetBlockers.Count; i++)
            {
                Assert.AreEqual(0f, run.GetBlockerOpenFactor(i));
            }
        }
    }
}
