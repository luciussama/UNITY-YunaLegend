using System;
using NUnit.Framework;
using YunaLegend.Cinematics.Core;

namespace YunaLegend.Tests
{
    public sealed class CinematicVideoSequenceTests
    {
        [Test]
        public void FirstCompletionOnlyAdvancesToSecondClip()
        {
            var sequence = new CinematicVideoSequence(2);
            Assert.That(sequence.ClipIndex, Is.Zero);
            Assert.That(sequence.TryCompleteClip(0), Is.True);
            Assert.That(sequence.ClipIndex, Is.EqualTo(1));
            Assert.That(sequence.IsFinished, Is.False);
        }

        [Test]
        public void DelayedFirstClipCallbackCannotSkipSecondClip()
        {
            var sequence = new CinematicVideoSequence(2);
            sequence.TryCompleteClip(0);
            Assert.That(sequence.TryCompleteClip(0), Is.False);
            Assert.That(sequence.IsFinished, Is.False);
            Assert.That(sequence.TryCompleteClip(1), Is.True);
            Assert.That(sequence.IsFinished, Is.True);
            Assert.That(sequence.TryCompleteClip(1), Is.False);
        }

        [Test]
        public void PreloadedFutureClipCannotAdvanceTheCurrentBeat()
        {
            var sequence = new CinematicVideoSequence(2);
            Assert.That(sequence.TryCompleteClip(1), Is.False);
            Assert.That(sequence.TryCompleteClip(-1), Is.False);
            Assert.That(sequence.ClipIndex, Is.Zero);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void SequenceFinishesOnlyAfterEveryClip(int count)
        {
            var sequence = new CinematicVideoSequence(count);
            for (int i = 0; i < count; i++)
            {
                Assert.That(sequence.IsFinished, Is.False);
                Assert.That(sequence.TryCompleteClip(i), Is.True);
            }
            Assert.That(sequence.IsFinished, Is.True);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void EmptySequenceIsRejected(int count)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CinematicVideoSequence(count));
        }
    }
}
