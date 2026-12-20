using NUnit.Framework;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Tests
{
    public sealed class DreamWorldGlidePrecisionTests
    {
        private const float Dt = 1f / 60f;

        private static DreamWorldSimulation EnterGliding()
        {
            var sim = new DreamWorldSimulation(easyMode: false, initialCheckpointIndex: DreamWorldConfig.GlideCheckpointIndex);
            for (int i = 0; i < 60; i++)
            {
                sim.Step(DreamWorldInput.None, Dt);
            }

            for (int i = 0; i < 100; i++)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), Dt);
            }

            sim.Step(new DreamWorldInput(0f, 0f, true), Dt);
            sim.Step(DreamWorldInput.None, 0.5f);
            sim.Step(DreamWorldInput.None, 0.7f);
            Assert.AreEqual(DreamWorldPhase.Gliding, sim.Phase);

            // Balanceamento 2026-12-20: as manobras de medicao comecam logo apos o ultimo par
            // de espinhos, onde nao ha espinho por perto, para isolar o tempo de inversao da
            // geometria do percurso — da entrada do voo, a inversao lenta do teclado cruzaria
            // o plano do par 0. As assercoes de tempo nao mudam.
            float startX = sim.Layout.Thorns[sim.Layout.Thorns.Count - 1].X + 22f;
            typeof(DreamWorldSimulation).GetProperty(nameof(sim.X)).SetValue(sim, startX);
            typeof(DreamWorldSimulation).GetProperty(nameof(sim.Y)).SetValue(sim,
                sim.Layout.CorridorCenterAt(startX) + DreamWorldGlideContactProfile.CenterOffset);
            typeof(DreamWorldSimulation).GetProperty(nameof(sim.VelocityY)).SetValue(sim, 0f);
            return sim;
        }

        private static float SecondsUntil(DreamWorldSimulation sim, DreamWorldInput input, System.Func<DreamWorldSimulation, bool> done, float maxSeconds = 4f)
        {
            float elapsed = 0f;
            while (!done(sim) && elapsed < maxSeconds)
            {
                sim.Step(input, Dt);
                elapsed += Dt;
            }

            return elapsed;
        }

        [Test]
        public void TouchCounterThrustReversesVerticalVelocityFast()
        {
            var sim = EnterGliding();
            var climbTouch = new DreamWorldInput(0f, 1f, false, false, false, touchPrecision: true);
            SecondsUntil(sim, climbTouch, s => s.VelocityY <= -DreamWorldConfig.GlideMaxVertical + 1f);
            Assert.LessOrEqual(sim.VelocityY, -DreamWorldConfig.GlideMaxVertical + 1f);

            var diveTouch = new DreamWorldInput(0f, -1f, false, false, false, touchPrecision: true);
            float reversal = SecondsUntil(sim, diveTouch, s => s.VelocityY >= DreamWorldConfig.GlideMaxVertical - 1f);
            Assert.LessOrEqual(reversal, 0.65f, "inversao touch deve completar em ~0,55s");
        }

        [Test]
        public void KeyboardReversalKeepsOriginalTiming()
        {
            var sim = EnterGliding();
            var climb = new DreamWorldInput(0f, 1f, false);
            SecondsUntil(sim, climb, s => s.VelocityY <= -DreamWorldConfig.GlideMaxVertical + 1f);

            var dive = new DreamWorldInput(0f, -1f, false);
            float reversal = SecondsUntil(sim, dive, s => s.VelocityY >= DreamWorldConfig.GlideMaxVertical - 1f);
            Assert.GreaterOrEqual(reversal, 1.7f, "teclado mantem a inversao original (~1,8-2,0s)");
        }

        [Test]
        public void TouchAccelerationFromRestIsUnchanged()
        {
            var sim = EnterGliding();
            // Neutraliza a velocidade vertical com sink ate perto de zero nao e possivel (sink=35);
            // mede a aceleracao a partir da velocidade de sink ate a subida maxima.
            SecondsUntil(sim, DreamWorldInput.None, s => System.Math.Abs(s.VelocityY - DreamWorldConfig.GlideSink) < 2f);
            var climbTouch = new DreamWorldInput(0f, 1f, false, false, false, touchPrecision: true);
            float toMax = SecondsUntil(sim, climbTouch, s => s.VelocityY <= -DreamWorldConfig.GlideMaxVertical + 1f);
            // De +35 a -400 a 400 u/s2 (sem contra-impulso apos cruzar zero o alvo segue oposto;
            // o trecho com contra-impulso e so ate zerar: 35/1400=0,025s; restante 400/400=1,0s).
            Assert.GreaterOrEqual(toMax, 0.95f);
            Assert.LessOrEqual(toMax, 1.15f);
        }
    }
}
