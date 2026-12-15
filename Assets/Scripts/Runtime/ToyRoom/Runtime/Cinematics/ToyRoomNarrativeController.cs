using System;
using UnityEngine;
using YunaLegend.ToyRoom.Core;
using YunaLegend.Cinematics.Core;
using YunaLegend.Presentation;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.ToyRoom.Runtime
{
    /// <summary>
    /// Adaptador MonoBehaviour que executa sequencias de ToyRoomNarrativeScript via ToyRoomBeatPlayer.
    /// </summary>
    public sealed class ToyRoomNarrativeController : MonoBehaviour
    {
        [SerializeField] private ToyRoomHudController hud;
        [SerializeField] private ToySwordView swordView;

        public const string CommandContext = "toyroom/narrative";

        private readonly ToyRoomBeatPlayer beatPlayer = new();
        private Action onCurrentSequenceComplete;

        public bool IsPlaying => beatPlayer.IsPlaying;
        public int CurrentBeatIndex => beatPlayer.CurrentBeatIndex;
        public float ElapsedInBeat => beatPlayer.ElapsedInBeat;
        public float CurrentBeatProgress => beatPlayer.CurrentBeatProgress;
        public ToyRoomNarrativeBeat CurrentBeat => beatPlayer.CurrentBeat;

        public void Configure(ToyRoomHudController hudController, ToySwordView sword)
        {
            hud = hudController;
            swordView = sword;
        }

        private void Awake()
        {
            beatPlayer.OnBeatEntered += HandleBeatEntered;
            beatPlayer.OnSequenceCompleted += HandleSequenceCompleted;
        }

        private void OnDestroy()
        {
            beatPlayer.OnBeatEntered -= HandleBeatEntered;
            beatPlayer.OnSequenceCompleted -= HandleSequenceCompleted;
        }

        private void Update()
        {
            if (!beatPlayer.IsPlaying || Time.timeScale <= 0f)
            {
                return;
            }
            if (CinematicCommandController.CanSkip(true, NarrativeCommandInput.Skip(CommandContext)))
            {
                beatPlayer.SkipAll();
                return;
            }
            beatPlayer.Tick(Time.deltaTime, NarrativeCommandInput.Advance(CommandContext, WebQaRuntime.Current.AutoPlay));
        }

        public void PlayIntro(Action onComplete)
        {
            onCurrentSequenceComplete = onComplete;
            beatPlayer.Play(ToyRoomNarrativeScript.IntroBeats);
        }

        public void PlayStrangeDialogue()
        {
            onCurrentSequenceComplete = null;
            beatPlayer.Play(ToyRoomNarrativeScript.StrangeDialogueBeats);
        }

        public void PlayInvestigation(Action onComplete)
        {
            onCurrentSequenceComplete = onComplete;
            beatPlayer.Play(ToyRoomNarrativeScript.InvestigationBeats);
        }

        public void PlaySwordPickup(Action onComplete)
        {
            onCurrentSequenceComplete = onComplete;
            beatPlayer.Play(ToyRoomNarrativeScript.SwordPickupBeats);
        }

        public void AdvanceActiveBeat()
        {
            NarrativeCommandInput.RequestAdvance(CommandContext);
        }

        public void SkipActiveSequence()
        {
            if (beatPlayer.IsPlaying)
            {
                NarrativeCommandInput.RequestSkip(CommandContext);
            }
        }

        private void HandleBeatEntered(ToyRoomNarrativeBeat beat)
        {
            if (beat.RevealsSword && swordView != null)
            {
                swordView.Reveal();
            }

            if (hud != null)
            {
                hud.ShowBeat(beat);
            }
        }

        private void HandleSequenceCompleted()
        {
            if (hud != null)
            {
                hud.ClearNarrativeOverlays();
            }

            var callback = onCurrentSequenceComplete;
            onCurrentSequenceComplete = null;
            callback?.Invoke();
        }
    }
}
