using NUnit.Framework;
using YunaLegend.ToyRoom.Core;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.ToyRoom.Tests
{
    public class ToyRoomBeatPlayerTests
    {
        [Test]
        public void BeatPlayerAdvancesThroughInvestigationAndSignalsSwordReveal()
        {
            var player = new ToyRoomBeatPlayer();
            bool swordRevealed = false;
            bool completed = false;

            player.OnBeatEntered += beat =>
            {
                if (beat.RevealsSword)
                {
                    swordRevealed = true;
                }
            };
            player.OnSequenceCompleted += () => completed = true;

            player.Play(ToyRoomNarrativeScript.InvestigationBeats);
            Assert.IsTrue(player.IsPlaying);

            for (int i = 0; i < 180; i++)
            {
                player.Tick(1.0f);
            }

            Assert.IsTrue(swordRevealed);
            Assert.IsTrue(completed);
            Assert.IsFalse(player.IsPlaying);
        }

        [Test]
        public void SkipAllCompletesActiveSequenceImmediately()
        {
            var player = new ToyRoomBeatPlayer();
            bool completed = false;
            player.OnSequenceCompleted += () => completed = true;

            player.Play(ToyRoomNarrativeScript.IntroBeats);
            Assert.IsTrue(player.IsPlaying);

            player.SkipAll();
            Assert.IsFalse(player.IsPlaying);
            Assert.IsTrue(completed);
        }

        [Test]
        public void AdvanceCurrentBeatMovesExactlyOneBeatAndCompletesAtEnd()
        {
            var player = new ToyRoomBeatPlayer();
            int enteredCount = 0;
            bool completed = false;
            player.OnBeatEntered += _ => enteredCount++;
            player.OnSequenceCompleted += () => completed = true;

            player.Play(ToyRoomNarrativeScript.StrangeDialogueBeats);
            Assert.AreEqual(1, enteredCount);
            Assert.IsTrue(player.IsPlaying);

            player.Tick(DialogueCommandContract.MinimumAdvanceSeconds);
            player.AdvanceCurrentBeat();
            Assert.AreEqual(2, enteredCount);
            Assert.IsTrue(player.IsPlaying);
            Assert.IsFalse(completed);

            player.Tick(DialogueCommandContract.MinimumAdvanceSeconds);
            player.AdvanceCurrentBeat();
            Assert.IsFalse(player.IsPlaying);
            Assert.IsTrue(completed);
        }
        [Test]
        public void ReadingUsesSharedContractAndNeverBurstsAcrossSeveralBeats()
        {
            var player = new ToyRoomBeatPlayer();
            player.Play(ToyRoomNarrativeScript.StrangeDialogueBeats);
            float duration = DialogueCommandContract.ReadingSeconds(player.CurrentBeat.Text);
            player.Tick(duration - 0.01f);
            Assert.That(player.CurrentBeatIndex, Is.EqualTo(0));
            player.Tick(0.02f);
            Assert.That(player.CurrentBeatIndex, Is.EqualTo(1));
            Assert.That(player.ElapsedInBeat, Is.EqualTo(0f));
            player.Play(ToyRoomNarrativeScript.StrangeDialogueBeats);
            player.Tick(100f);
            Assert.That(player.CurrentBeatIndex, Is.EqualTo(1), "One tick cannot hide several unrendered lines.");
        }

        [Test]
        public void FreshBeatRejectsStaleAdvanceAndSilentActionKeepsAuthoredDuration()
        {
            var player = new ToyRoomBeatPlayer();
            player.Play(ToyRoomNarrativeScript.StrangeDialogueBeats);
            player.AdvanceCurrentBeat();
            Assert.That(player.CurrentBeatIndex, Is.EqualTo(0));
            var silent = new ToyRoomNarrativeBeat(ToyRoomBeatKind.Pause, DialogueVoice.Narrator, string.Empty, 1f);
            player.Play(new[] { silent });
            player.Tick(0.3f, true);
            Assert.That(player.IsPlaying, Is.True);
            player.Tick(0.7f);
            Assert.That(player.IsPlaying, Is.False);
        }

    }
}
