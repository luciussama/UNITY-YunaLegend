using NUnit.Framework;
using YunaLegend.Brinquedao.Core;

namespace YunaLegend.Brinquedao.Tests
{
    public sealed class PlaygroundTrampolineTests
    {
        [Test]
        public void OnlyThePaintedMembraneDeforms()
        {
            Assert.That(PlaygroundTrampolineSurface.MembraneWeight(400f, 94f), Is.GreaterThan(0.95f));
            foreach (float y in new[] { 0f, 30f, 150f, 190f, 290f, 320f })
                Assert.That(PlaygroundTrampolineSurface.MembraneWeight(400f, y), Is.Zero);
            Assert.That(PlaygroundTrampolineSurface.MembraneWeight(35f, 90f), Is.Zero);
            Assert.That(PlaygroundTrampolineSurface.MembraneWeight(760f, 90f), Is.Zero);
        }

        [Test]
        public void ContactCompressesThenRecoversWithoutMovingTheFrame()
        {
            Assert.That(PlaygroundTrampolineSurface.Compression(-1f), Is.Zero);
            Assert.That(PlaygroundTrampolineSurface.Compression(0f), Is.Zero);
            Assert.That(PlaygroundTrampolineSurface.Compression(0.12f), Is.EqualTo(0.20f).Within(0.0001f));
            Assert.That(PlaygroundTrampolineSurface.Compression(0.24f), Is.Zero);
            Assert.That(PlaygroundTrampolineSurface.Compression(1f), Is.Zero);
            var run = new PlaygroundRun(2);
            float contact = run.Y;
            for (int tick = 0; tick < 8; tick++) run.Tick(1f, false);
            Assert.That(run.X, Is.EqualTo(PlaygroundCourse.Launch));
            Assert.That(run.Y, Is.LessThan(contact));
            for (int tick = 0; tick < 30; tick++) run.Tick(1f, false);
            Assert.That(run.Grounded, Is.False);
            Assert.That(run.Y, Is.GreaterThan(contact));
            run.Retry();
            Assert.That(run.Y, Is.EqualTo(contact));
        }
    }
}
