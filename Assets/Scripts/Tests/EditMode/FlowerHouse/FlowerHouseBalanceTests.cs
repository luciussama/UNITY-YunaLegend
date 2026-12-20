using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.FlowerHouse.Core;
using YunaLegend.Shared.Core;

namespace YunaLegend.FlowerHouse.Tests
{
    /// <summary>
    /// Balanceamento da Casa de Flores (auditoria de dificuldade de
    /// 2026-12-20, item 10): Normal com foco de 4,6 s; Easy (toggle global)
    /// com foco de 8,0 s e raio do chamado de 9,0 m. Sem fail state: o foco
    /// expirado apenas devolve a Yuna ao estado Distracted.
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
    }
}
