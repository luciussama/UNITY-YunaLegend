using System;
using YunaLegend.Dialogue.Core;
using YunaLegend.Cinematics.Core;

namespace YunaLegend.Illustrated25D.Environment
{
    /// <summary>
    /// Máquina de estados pura (C# sem dependência de MonoBehaviour/UI) para o fluxo
    /// de abertura, gameplay, cutscene de descanso, checkpoint e conclusão.
    /// </summary>
    public sealed class StageFlowStateMachine
    {
        public const int CastleCheckpoint = 1;
        public const int FalseDoorCheckpoint = 2;

        public enum FlowPhase
        {
            OpeningNandaWake1,
            OpeningPoeticIntro,
            OpeningNandaWake2,
            PreJumpCue,
            Stage1Gameplay,
            CastleCutsceneStep0,
            CastleCutsceneStep1,
            Stage2Gameplay,
            Stage2Completed,
            FalseDoorFalling,
            FalseDoorCutsceneStep0,
            FalseDoorCutsceneStep1,
            Stage3Gameplay,
            TruePortalVictory
        }

        private Func<FlowPhase, int, string> narrativeContent;
        private bool openingVideoEnabled;

        public void ConfigureOpeningVideo(bool enabled)
        {
            openingVideoEnabled = enabled;
        }

        public bool CompleteOpeningVideo()
        {
            if (!openingVideoEnabled || Phase != FlowPhase.OpeningNandaWake1)
            {
                return false;
            }
            SetPhase(FlowPhase.Stage1Gameplay);
            return true;
        }

        public int DialogueBeat { get; private set; }
        public float DialogueAge { get; private set; }
        public string CurrentDialogueText => narrativeContent != null ? narrativeContent(Phase, DialogueBeat) : string.Empty;

        public void ConfigureNarrativeContent(Func<FlowPhase, int, string> content)
        {
            narrativeContent = content;
        }

        private bool ShouldAdvanceDialogue(bool requested, bool available)
        {
            // Unconfigured legacy test fixtures can still drive explicit state transitions.
            // Runtime binds the canonical text resolver and always uses the shared reading controller.
            if (narrativeContent == null)
            {
                return available && requested && DialogueAge >= DialogueCommandContract.MinimumAdvanceSeconds;
            }
            return CinematicCommandController.ShouldAdvanceDialogue(CurrentDialogueText, DialogueAge, requested, available);
        }

        private bool AdvanceOpeningBeat(bool requested, bool available)
        {
            if (!ShouldAdvanceDialogue(requested, available))
            {
                return false;
            }
            if (DialogueBeat == 0)
            {
                DialogueBeat = 1;
                DialogueAge = 0f;
                return false;
            }
            return true;
        }

        public FlowPhase Phase { get; private set; } = FlowPhase.OpeningNandaWake1;
        public float StepTimer { get; private set; }
        public bool Stage2CheckpointReached { get; private set; }
        public bool Stage3CheckpointReached { get; private set; }
        public int CurrentCheckpoint => Stage3CheckpointReached ? FalseDoorCheckpoint :
            Stage2CheckpointReached ? CastleCheckpoint : 0;
        public bool CastleCutsceneTriggered { get; private set; }
        public bool FalseDoorTriggered { get; private set; }
        public bool ShowIdlePose =>
            Phase != FlowPhase.Stage1Gameplay
            && Phase != FlowPhase.Stage2Gameplay
            && Phase != FlowPhase.Stage3Gameplay
            && Phase != FlowPhase.FalseDoorFalling;

        public event Action<FlowPhase> OnPhaseChanged;

        public void Reset()
        {
            StepTimer = 0f;
            Stage2CheckpointReached = false;
            Stage3CheckpointReached = false;
            CastleCutsceneTriggered = false;
            FalseDoorTriggered = false;
            SetPhase(FlowPhase.OpeningNandaWake1);
        }

        public void Tick(float deltaTime, bool confirmPressed, bool jumpOrStartPressed, bool canAdvance = true)
        {
            StepTimer += Math.Max(0f, deltaTime);
            if (canAdvance)
            {
                DialogueAge += Math.Max(0f, deltaTime);
            }

            switch (Phase)
            {
                case FlowPhase.OpeningNandaWake1:
                    if (!openingVideoEnabled && ShouldAdvanceDialogue(confirmPressed, canAdvance))
                    {
                        SetPhase(FlowPhase.OpeningPoeticIntro);
                    }
                    break;

                case FlowPhase.OpeningPoeticIntro:
                    if (AdvanceOpeningBeat(confirmPressed, canAdvance))
                    {
                        SetPhase(FlowPhase.OpeningNandaWake2);
                    }
                    break;

                case FlowPhase.OpeningNandaWake2:
                    if (AdvanceOpeningBeat(confirmPressed, canAdvance))
                    {
                        SetPhase(FlowPhase.PreJumpCue);
                    }
                    break;

                case FlowPhase.PreJumpCue:
                    if (jumpOrStartPressed)
                    {
                        SetPhase(FlowPhase.Stage1Gameplay);
                    }
                    break;

                case FlowPhase.CastleCutsceneStep0:
                    if (ShouldAdvanceDialogue(confirmPressed, canAdvance))
                    {
                        SetPhase(FlowPhase.CastleCutsceneStep1);
                    }
                    break;

                case FlowPhase.CastleCutsceneStep1:
                    if (ShouldAdvanceDialogue(confirmPressed, canAdvance))
                    {
                        Stage2CheckpointReached = true;
                        SetPhase(FlowPhase.Stage2Gameplay);
                    }
                    break;

                case FlowPhase.FalseDoorCutsceneStep0:
                    if (ShouldAdvanceDialogue(confirmPressed, canAdvance))
                    {
                        SetPhase(FlowPhase.FalseDoorCutsceneStep1);
                    }
                    break;

                case FlowPhase.FalseDoorCutsceneStep1:
                    if (ShouldAdvanceDialogue(confirmPressed, canAdvance))
                    {
                        Stage3CheckpointReached = true;
                        SetPhase(FlowPhase.Stage3Gameplay);
                    }
                    break;
            }
        }

        public void AdvanceStep()
        {
            if (openingVideoEnabled && Phase == FlowPhase.OpeningNandaWake1)
            {
                return;
            }

            switch (Phase)
            {
                case FlowPhase.OpeningNandaWake1:
                    SetPhase(FlowPhase.OpeningPoeticIntro);
                    break;
                case FlowPhase.OpeningPoeticIntro:
                    SetPhase(FlowPhase.OpeningNandaWake2);
                    break;
                case FlowPhase.OpeningNandaWake2:
                    SetPhase(FlowPhase.PreJumpCue);
                    break;
                case FlowPhase.PreJumpCue:
                    SetPhase(FlowPhase.Stage1Gameplay);
                    break;
                case FlowPhase.CastleCutsceneStep0:
                    SetPhase(FlowPhase.CastleCutsceneStep1);
                    break;
                case FlowPhase.CastleCutsceneStep1:
                    Stage2CheckpointReached = true;
                    SetPhase(FlowPhase.Stage2Gameplay);
                    break;
                case FlowPhase.FalseDoorCutsceneStep0:
                    SetPhase(FlowPhase.FalseDoorCutsceneStep1);
                    break;
                case FlowPhase.FalseDoorCutsceneStep1:
                    Stage3CheckpointReached = true;
                    SetPhase(FlowPhase.Stage3Gameplay);
                    break;
            }
        }

        public bool TryTriggerCastleCutscene()
        {
            if (CastleCutsceneTriggered || Phase != FlowPhase.Stage1Gameplay)
            {
                return false;
            }

            CastleCutsceneTriggered = true;
            SetPhase(FlowPhase.CastleCutsceneStep0);
            return true;
        }

        public void RespawnAtStage1Checkpoint()
        {
            Stage2CheckpointReached = false;
            Stage3CheckpointReached = false;
            CastleCutsceneTriggered = false;
            FalseDoorTriggered = false;
            // ResetPlayer resumes the runner immediately; presentation must resume with it.
            SetPhase(FlowPhase.Stage1Gameplay);
        }

        public void RespawnAtStage2Checkpoint()
        {
            CastleCutsceneTriggered = true;
            Stage2CheckpointReached = true;
            FalseDoorTriggered = false;
            Stage3CheckpointReached = false;
            SetPhase(FlowPhase.Stage2Gameplay);
        }

        public bool TryCompleteStage2()
        {
            if (Phase != FlowPhase.Stage2Gameplay)
            {
                return false;
            }

            SetPhase(FlowPhase.Stage2Completed);
            return true;
        }

        public bool TryTriggerFalseDoorFall()
        {
            if (FalseDoorTriggered || Phase != FlowPhase.Stage2Gameplay)
            {
                return false;
            }

            FalseDoorTriggered = true;
            SetPhase(FlowPhase.FalseDoorFalling);
            return true;
        }

        public bool NotifyCinematicFallLanded()
        {
            if (Phase != FlowPhase.FalseDoorFalling)
            {
                return false;
            }

            SetPhase(FlowPhase.FalseDoorCutsceneStep0);
            return true;
        }

        public void RespawnAtStage3Checkpoint()
        {
            CastleCutsceneTriggered = true;
            Stage2CheckpointReached = true;
            FalseDoorTriggered = true;
            Stage3CheckpointReached = true;
            SetPhase(FlowPhase.Stage3Gameplay);
        }

        public bool TryCompleteTruePortal()
        {
            if (Phase != FlowPhase.Stage3Gameplay)
            {
                return false;
            }

            SetPhase(FlowPhase.TruePortalVictory);
            return true;
        }

        private void SetPhase(FlowPhase next)
        {
            Phase = next;
            StepTimer = 0f;
            DialogueAge = 0f;
            DialogueBeat = 0;
            OnPhaseChanged?.Invoke(next);
        }
    }
}
