using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneMachineTests
    {
        [Test]
        public void Machine_StartsInEntering()
        {
            var machine = new TheatreActOneMachine();

            Assert.That(machine.State, Is.EqualTo(TheatreActOneState.Entering));
        }

        [Test]
        public void Machine_FollowsHappyPathInOrder()
        {
            var machine = new TheatreActOneMachine();
            var seen = new List<(TheatreActOneState, TheatreActOneState)>();
            machine.StateChanged += (from, to) => seen.Add((from, to));

            Assert.That(machine.TryStartMusic(), Is.True);
            Assert.That(machine.State, Is.EqualTo(TheatreActOneState.MusicStarts));
            Assert.That(machine.TryBeginTraversal(), Is.True);
            Assert.That(machine.State, Is.EqualTo(TheatreActOneState.Traversal));
            Assert.That(machine.TryComplete(), Is.True);
            Assert.That(machine.State, Is.EqualTo(TheatreActOneState.ActComplete));

            Assert.That(seen.Count, Is.EqualTo(3));
            Assert.That(seen[0], Is.EqualTo((TheatreActOneState.Entering, TheatreActOneState.MusicStarts)));
            Assert.That(seen[2], Is.EqualTo((TheatreActOneState.Traversal, TheatreActOneState.ActComplete)));
        }

        [Test]
        public void Machine_RejectsSkipsAndRepeatsWithoutChangingState()
        {
            var machine = new TheatreActOneMachine();

            Assert.That(machine.TryBeginTraversal(), Is.False);
            Assert.That(machine.TryComplete(), Is.False);
            Assert.That(machine.State, Is.EqualTo(TheatreActOneState.Entering));

            Assert.That(machine.TryStartMusic(), Is.True);
            Assert.That(machine.TryStartMusic(), Is.False);
            Assert.That(machine.TryComplete(), Is.False);
            Assert.That(machine.State, Is.EqualTo(TheatreActOneState.MusicStarts));

            Assert.That(machine.TryBeginTraversal(), Is.True);
            Assert.That(machine.TryBeginTraversal(), Is.False);
            Assert.That(machine.TryStartMusic(), Is.False);
            Assert.That(machine.State, Is.EqualTo(TheatreActOneState.Traversal));
        }

        [Test]
        public void Machine_ActCompleteIsTerminal()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            machine.TryComplete();

            Assert.That(machine.TryStartMusic(), Is.False);
            Assert.That(machine.TryBeginTraversal(), Is.False);
            Assert.That(machine.TryComplete(), Is.False);
            Assert.That(machine.TryReset(), Is.False);
            Assert.That(machine.State, Is.EqualTo(TheatreActOneState.ActComplete));
        }

        [Test]
        public void Machine_ResetReturnsToEnteringOnlyMidAct()
        {
            var machine = new TheatreActOneMachine();

            Assert.That(machine.TryReset(), Is.False);
            machine.TryStartMusic();
            Assert.That(machine.TryReset(), Is.True);
            Assert.That(machine.State, Is.EqualTo(TheatreActOneState.Entering));

            machine.TryStartMusic();
            machine.TryBeginTraversal();
            Assert.That(machine.TryReset(), Is.True);
            Assert.That(machine.State, Is.EqualTo(TheatreActOneState.Entering));
            Assert.That(machine.TryStartMusic(), Is.True);
        }

        [Test]
        public void CanTransition_MatchesGuardTable()
        {
            Assert.That(TheatreActOneMachine.CanTransition(TheatreActOneState.Entering, TheatreActOneState.MusicStarts), Is.True);
            Assert.That(TheatreActOneMachine.CanTransition(TheatreActOneState.MusicStarts, TheatreActOneState.Traversal), Is.True);
            Assert.That(TheatreActOneMachine.CanTransition(TheatreActOneState.Traversal, TheatreActOneState.ActComplete), Is.True);
            Assert.That(TheatreActOneMachine.CanTransition(TheatreActOneState.Entering, TheatreActOneState.Traversal), Is.False);
            Assert.That(TheatreActOneMachine.CanTransition(TheatreActOneState.Entering, TheatreActOneState.ActComplete), Is.False);
            Assert.That(TheatreActOneMachine.CanTransition(TheatreActOneState.ActComplete, TheatreActOneState.Entering), Is.False);
            Assert.That(TheatreActOneMachine.CanTransition(TheatreActOneState.Traversal, TheatreActOneState.Traversal), Is.False);
        }

        [Test]
        public void Checkpoints_AreOrderedUniqueAndAnchored()
        {
            IReadOnlyList<ActOneCheckpoint> checkpoints = TheatreActOneCheckpoints.InOrder;

            Assert.That(checkpoints.Count, Is.EqualTo(3));
            Assert.That(checkpoints.Select(c => c.Order), Is.Ordered);
            Assert.That(checkpoints.Select(c => c.Order), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(checkpoints.Select(c => c.Id).Distinct().Count(), Is.EqualTo(3));
            Assert.That(checkpoints.Select(c => c.BarIndex), Is.Ordered);

            Assert.That(TheatreActOneCheckpoints.Start.Id, Is.EqualTo("ato1-inicio"));
            Assert.That(TheatreActOneCheckpoints.Start.State, Is.EqualTo(TheatreActOneState.Entering));
            Assert.That(TheatreActOneCheckpoints.MusicStart.Id, Is.EqualTo("ato1-musica"));
            Assert.That(TheatreActOneCheckpoints.MusicStart.State, Is.EqualTo(TheatreActOneState.MusicStarts));
            Assert.That(TheatreActOneCheckpoints.MusicStart.BarIndex, Is.EqualTo(0));
            Assert.That(TheatreActOneCheckpoints.End.Id, Is.EqualTo("ato1-fim"));
            Assert.That(TheatreActOneCheckpoints.End.State, Is.EqualTo(TheatreActOneState.ActComplete));
            Assert.That(TheatreActOneCheckpoints.End.BarIndex, Is.EqualTo(TheatreActOneCheckpoints.TraversalBars));
        }
    }
}
