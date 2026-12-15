using NUnit.Framework;
using YunaLegend.Dialogue.Core;
using YunaLegend.Cinematics.Core;
using YunaLegend.Qa.Core;

namespace YunaLegend.NarrativeCommands.Tests
{
    public sealed class NarrativeCommandTests
    {
        [Test]
        public void LongTextGetsMoreReadingTimeAndMarkupIsNotReadAloud()
        {
            Assert.That(DialogueCommandContract.ReadingSeconds("Oi!"), Is.EqualTo(2.5f));
            string text = "Uma fala inteira, com bastante tempo para que a criança acompanhe todas as palavras.";
            Assert.That(DialogueCommandContract.ReadingSeconds(text), Is.GreaterThan(5f));
            Assert.That(DialogueCommandContract.ReadingSeconds("<b>" + text + "</b>"),
                Is.EqualTo(DialogueCommandContract.ReadingSeconds(text)));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void AutoReadingAndEarlyCommandsUseOnePolicyAtEveryTickRate(int hz)
        {
            const string text = "Vamos descobrir o caminho juntas, com calma e atenção.";
            float elapsed = 0f;
            while (!DialogueCommandController.ShouldAdvance(text, elapsed, false))
            {
                elapsed += 1f / hz;
                Assert.That(elapsed, Is.LessThan(20f));
            }
            Assert.That(elapsed, Is.EqualTo(DialogueCommandContract.ReadingSeconds(text)).Within(1.01f / hz));
            Assert.That(DialogueCommandController.ShouldAdvance(text, 0.19f, true), Is.False);
            Assert.That(DialogueCommandController.ShouldAdvance(text, 0.21f, true), Is.True);
            Assert.That(DialogueCommandController.ShouldAdvance(text, 100f, true, false), Is.False);
            Assert.That(DialogueCommandController.ShouldAdvance("", 100f, true), Is.False);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void RenderFramePulsesAreDeliveredOnceToThirtyHertzSimulation(int renderHz)
        {
            var buffer = new NarrativeCommandBuffer();
            float pendingTime = 0f;
            int delivered = 0;
            int[] pulseFrames = { (int)(renderHz * 0.21f), (int)(renderHz * 0.43f),
                (int)(renderHz * 0.65f), (int)(renderHz * 1.07f) };
            for (int frame = 0; frame < renderHz * 2; frame++)
            {
                foreach (int pulse in pulseFrames)
                {
                    if (frame == pulse) buffer.Queue(true);
                }
                pendingTime += 1f / renderHz;
                while (pendingTime >= 1f / 30f)
                {
                    pendingTime -= 1f / 30f;
                    if (buffer.Take().Advance) delivered++;
                }
            }
            Assert.That(delivered, Is.EqualTo(4));
            Assert.That(buffer.Take().Advance, Is.False);
            buffer.Queue(true);
            buffer.Clear();
            Assert.That(buffer.Take().Advance, Is.False, "Context change drops undelivered commands.");
        }

        [Test]
        public void HeldSpaceCannotLeakFromLastDialogueIntoGameplayButAFreshPressCan()
        {
            var gate = new NarrativeHeldInputGate();
            gate.Consumed(true);
            for (int i = 0; i < 120; i++)
            {
                Assert.That(gate.BlocksGameplay(true), Is.True);
            }
            Assert.That(gate.BlocksGameplay(false), Is.False);
            Assert.That(gate.BlocksGameplay(true), Is.False, "Fresh gameplay press is allowed after release.");
            gate.Consumed(false);
            Assert.That(gate.BlocksGameplay(false), Is.False, "Pointer-release already ended the gesture.");
        }

        [Test]
        public void OneGestureCannotDoubleAdvanceThroughRawReleaseAndUiSubmit()
        {
            var gate = new NarrativePulseGate();
            Assert.That(gate.TryConsume(20, 1.0, true), Is.True);
            Assert.That(gate.TryConsume(20, 1.0, true), Is.False);
            Assert.That(gate.TryConsume(21, 1.016, true), Is.False);
            Assert.That(gate.TryConsume(35, 1.25, false), Is.False);
            Assert.That(gate.TryConsume(36, 1.26, true), Is.True);
        }

        [Test]
        public void LongPointerHoldProducesExactlyOneReleaseAndDragNeverAdvances()
        {
            var gesture = new NarrativePointerGesture();
            gesture.Begin(0.5f, 0.5f, false);
            for (int i = 0; i < 120; i++) gesture.Move(0.5f, 0.5f);
            Assert.That(gesture.End(0.5f, 0.5f), Is.True);
            Assert.That(gesture.End(0.5f, 0.5f), Is.False);
            gesture.Begin(0.5f, 0.5f, false);
            gesture.Move(0.9f, 0.5f);
            Assert.That(gesture.End(0.5f, 0.5f), Is.False);
            Assert.That(gesture.LastReleaseWasTap, Is.False);
            gesture.Begin(0.5f, 0.5f, true);
            Assert.That(gesture.End(0.5f, 0.5f), Is.False);
            Assert.That(gesture.LastReleaseWasTap, Is.True, "A normal click on an explicit UI control is still a tap.");
            gesture.Begin(0.5f, 0.5f, false);
            gesture.Cancel();
            Assert.That(gesture.End(0.5f, 0.5f), Is.False);
            Assert.That(gesture.LastReleaseWasTap, Is.False);
        }

        [TestCase(true, false, false, false)]
        [TestCase(true, true, false, true)]
        [TestCase(true, false, true, true)]
        [TestCase(false, false, false, true)]
        public void UiClickCannotReviveCanceledPointerGesture(bool recentRelease, bool tap, bool freshSubmit, bool allowed)
        {
            Assert.That(NarrativePulseGate.IsUiGestureAllowed(recentRelease, tap, freshSubmit), Is.EqualTo(allowed));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void CinematicVisualClockKeepsMovingWhileCaptionWaitsAtAuthoredBoundary(int hz)
        {
            var clock = new CinematicCommandController();
            float authored = 0f;
            const string text = "Uma fala longa precisa continuar visível enquanto as asas e a respiração seguem em movimento.";
            for (int i = 0; i < hz * 2; i++)
            {
                authored = clock.AdvanceTimeline(authored, 1f / hz, "caption1", text, 0.8f, false);
            }
            Assert.That(authored, Is.LessThan(0.8f));
            Assert.That(clock.VisualElapsed, Is.EqualTo(2f).Within(0.01f));
            authored = clock.AdvanceTimeline(authored, 1f / hz, "caption1", text, 0.8f, true);
            Assert.That(authored, Is.GreaterThan(0.8f));
            float next = clock.AdvanceTimeline(1f, 0.1f, "silent", "", 2f, true);
            Assert.That(next, Is.EqualTo(1.1f).Within(0.001f));
        }

        [Test]
        public void NewCaptionDoesNotInheritReadingAgeAndMandatoryActionBlocksCommands()
        {
            var clock = new CinematicCommandController();
            clock.AdvanceTimeline(0f, 5f, "first", "Olá.", 1f, false);
            float authored = clock.AdvanceTimeline(2f, 0.016f, "second", "Outra fala.", 3f, true);
            Assert.That(authored, Is.LessThan(3f));
            Assert.That(clock.ReadingElapsed, Is.LessThan(0.02f));
            Assert.That(CinematicCommandController.ShouldAdvanceDialogue("Grito", 30f, true, false), Is.False);
            Assert.That(CinematicCommandController.CanSkip(true, true, true), Is.False);
            Assert.That(CinematicCommandController.CanSkip(true, true, false), Is.True);
        }

        [Test]
        public void HardwareProbeIsBoundedAndKeepsRetrySeparateFromDialogue()
        {
            var pilot = new NarrativeCommandQaPilot();
            Assert.That(pilot.Observe("Advance", "scene", 0f, false), Is.Null);
            Assert.That(pilot.Observe("Advance", "scene", 0.4f, false), Is.EqualTo("pointer"));
            Assert.That(pilot.Observe("Advance", "scene", 1f, false), Is.Null);
            pilot.Accepted("Advance", "scene", 1f);
            Assert.That(pilot.Observe("Advance", "scene", 1.4f, false), Is.EqualTo("pointer_hold"));
            Assert.That(pilot.Observe("Retry", "gameover", 1.4f, true), Is.Null);
            Assert.That(pilot.Observe("Retry", "gameover", 1.8f, true), Is.EqualTo("touch"));
        }

        [TestCase("https://localhost/?qa_retry=1", false)]
        [TestCase("https://localhost/?qa_autoplay=1&qa_retry=1", false)]
        [TestCase("https://localhost/?qa_autoplay=1&qa_controls=1&qa_retry=1", true)]
        public void RetryAuditRequiresHardwareAuditAndAutoplay(string url, bool expected)
        {
            Assert.That(WebQaOptions.ParseFromUrl(url).NarrativeRetryAudit, Is.EqualTo(expected));
        }

        [TestCase("https://localhost/?qa_controls=1", false)]
        [TestCase("https://localhost/?qa=1&qa_controls=1", false)]
        [TestCase("https://localhost/?qa=1&qa_autoplay=1&qa_controls=1", true)]
        public void HardwareAuditRequiresOptInAutoplay(string url, bool expected)
        {
            Assert.That(WebQaOptions.ParseFromUrl(url).NarrativeInputAudit, Is.EqualTo(expected));
        }
    }
}
