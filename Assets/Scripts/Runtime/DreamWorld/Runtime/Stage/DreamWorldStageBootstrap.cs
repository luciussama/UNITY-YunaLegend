using YunaLegend.Dialogue.Core;
using YunaLegend.Brinquedao.Runtime;
using UnityEngine;
using YunaLegend.DreamWorld.Core;
using YunaLegend.Qa.Runtime;
using YunaLegend.Progress;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Orquestrador runtime da Fase 5 (Jardim dos Sonhos): conecta simulacao pura, entrada,
    /// personagem 2D animada pela Unity, presenter dos assets 3D Hunyuan, camera, HUD e Modo QA opt-in.
    /// </summary>
    public sealed class DreamWorldStageBootstrap : MonoBehaviour
    {
        [SerializeField] private DreamWorldInputAdapter inputAdapter;
        [SerializeField] private DreamWorldPlayerController playerController;
        [SerializeField] private DreamWorldWorldPresenter worldPresenter;
        [SerializeField] private DreamWorldCameraController cameraController;
        [SerializeField] private DreamWorldHudController hudController;
        [SerializeField] private DreamWorldAudioController audioController;
        [SerializeField] private bool startInEasyMode;

        private float qaTimeAccumulator;
        private DreamWorldSimulation simulation;

        public DreamWorldSimulation Simulation => simulation;

        public void Configure(
            DreamWorldInputAdapter input,
            DreamWorldPlayerController player,
            DreamWorldWorldPresenter world,
            DreamWorldCameraController cam,
            DreamWorldHudController hud,
            DreamWorldAudioController audio = null)
        {
            inputAdapter = input;
            playerController = player;
            worldPresenter = world;
            cameraController = cam;
            hudController = hud;
            audioController = audio;
        }

        private readonly NarrativeCommandBuffer qaCommandBuffer = new NarrativeCommandBuffer();
        private readonly DreamWorldNarrativeCommandQaPilot narrativeRetryAudit = new DreamWorldNarrativeCommandQaPilot();
        private bool reportedRetryAuditComplete;
        private DreamWorldObstacleQaPilot obstacleQa;
        private bool reportedObstacleResult;
        private int lastQaCover = -2;
        private int qaObservedShadows;

        private void Start()
        {
            if (audioController == null)
            {
                audioController = GetComponent<DreamWorldAudioController>()
                    ?? gameObject.AddComponent<DreamWorldAudioController>();
            }

            hudController?.BindInput(inputAdapter);

            bool retryAudit = WebQaRuntime.Current.NarrativeRetryAudit;
            if (!string.IsNullOrEmpty(WebQaRuntime.Current.DreamScenario))
            {
                obstacleQa = new DreamWorldObstacleQaPilot(WebQaRuntime.Current.DreamScenario);
            }
            bool easy = !retryAudit && (startInEasyMode || WebQaRuntime.Current.AutoPlay);
            if (obstacleQa != null)
            {
                easy = WebQaRuntime.Current.DreamScenarioEasy;
            }
            int checkpointId = obstacleQa != null ? obstacleQa.InitialCheckpointIndex + 1 : retryAudit ? narrativeRetryAudit.InitialCheckpointIndex + 1
                : CheckpointSave.InitialCheckpoint(gameObject.scene.name);
            InitializeSimulation(easy, skipOpening: retryAudit || obstacleQa != null, initialCheckpointIndex: checkpointId - 1);
            if (obstacleQa != null)
            {
                WebQaRuntime.LogEvent("dream_obstacle_start", $"scenario={obstacleQa.Scenario} easy={easy} checkpoint={checkpointId}");
            }
            if (retryAudit)
            {
                WebQaRuntime.LogEvent("narrative_retry_audit_start", $"checkpoint={checkpointId} easy={easy}");
            }
        }

        private void InitializeSimulation(bool easyMode, bool skipOpening, int initialCheckpointIndex)
        {
            qaTimeAccumulator = 0f;
            qaCommandBuffer.Clear();
            simulation = new DreamWorldSimulation(easyMode, skipOpening, initialCheckpointIndex)
            {
                UsesCameraFallBoundary = cameraController != null && cameraController.HasViewport
            };
            simulation.PhaseChanged += HandlePhaseChanged;
            simulation.CheckpointReached += HandleCheckpointReached;
            simulation.MessageRaised += HandleMessageRaised;

            hudController?.UpdateHud(simulation, 0f);
            worldPresenter?.UpdateWorld(simulation);
            playerController?.UpdatePlayer(simulation, 0f, worldPresenter);
            cameraController?.SnapTo(simulation);
            audioController?.ResetForStage(simulation);
            audioController?.UpdateAudio(simulation, 0f);

            WebQaRuntime.LogEvent(
                "dreamworld_start",
                $"easy={easyMode} x={simulation.X:F1} y={simulation.Y:F1}");
        }

        private void Update()
        {
            if (simulation == null || reportedObstacleResult)
            {
                return;
            }

            if (simulation.Phase == DreamWorldPhase.Finished &&
                Application.CanStreamedLevelBeLoaded("Brinquedao_Gameplay"))
            {
                enabled = false;
                PlaygroundStage.ContinueFromNightmare();
                return;
            }

            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (!WebQaRuntime.Current.AutoPlay)
            {
                ConfigureNarrativeCommands();
                DreamWorldInput input = inputAdapter != null ? inputAdapter.Sample() : DreamWorldInput.None;
                if (HandleEasyModeToggle())
                {
                    return;
                }
                StepFrame(input, dt);
                return;
            }

            ConfigureNarrativeCommands();
            DreamWorldInput requested = ReadQaInput();
            DreamWorldInput sampled = inputAdapter != null
                ? inputAdapter.Sample(requested.AdvancePressed, requested.ConfirmPressed) : DreamWorldInput.None;
            qaCommandBuffer.Queue(sampled.AdvancePressed, sampled.ConfirmPressed);
            if (HandleEasyModeToggle())
            {
                return;
            }
            qaTimeAccumulator += dt;
            while (qaTimeAccumulator >= DreamWorldQaPilot.StepSeconds)
            {
                qaTimeAccumulator -= DreamWorldQaPilot.StepSeconds;
                DreamWorldInput pilot = ReadQaInput();
                if (obstacleQa != null && (obstacleQa.Complete || obstacleQa.Failed))
                {
                    reportedObstacleResult = true;
                    WebQaRuntime.LogEvent(obstacleQa.Failed ? "dream_obstacle_failed" : "dream_obstacle_complete",
                        $"scenario={obstacleQa.Scenario} phase={simulation.Phase} falls={simulation.Falls} strikes={simulation.CockroachStrikeCount} reason={obstacleQa.FailureReason}");
                    break;
                }
                NarrativeCommandFrame command = qaCommandBuffer.Take();
                StepFrame(new DreamWorldInput(pilot.Move, pilot.Vertical, pilot.JumpPressed,
                    command.Advance, command.Confirm), DreamWorldQaPilot.StepSeconds);
                if (WebQaRuntime.Current.NarrativeRetryAudit && narrativeRetryAudit.Complete && !reportedRetryAuditComplete)
                {
                    reportedRetryAuditComplete = true;
                    WebQaRuntime.LogEvent("narrative_retry_audit_complete", $"phase={simulation.Phase} x={simulation.X:F1} strikes={simulation.CockroachStrikeCount}");
                }
            }
        }

        private DreamWorldInput ReadQaInput()
        {
            if (obstacleQa != null)
            {
                return obstacleQa.Read(simulation);
            }
            return WebQaRuntime.Current.NarrativeRetryAudit
                ? narrativeRetryAudit.Read(simulation) : DreamWorldQaPilot.ComputeInput(simulation);
        }

        private bool HandleEasyModeToggle()
        {
            if (inputAdapter == null || !inputAdapter.ToggleEasyPressed)
            {
                return false;
            }
            bool nextEasy = !simulation.EasyMode;
            InitializeSimulation(nextEasy, simulation.Opening.IsFinished, simulation.CheckpointIndex);
            hudController?.ShowToast(nextEasy ? "Modo Fácil ativado." : "Modo Normal ativado.", 2.5f);
            return true;
        }

        private void ConfigureNarrativeCommands()
        {
            if (inputAdapter == null)
            {
                return;
            }
            int beat = -1;
            if (simulation.Phase == DreamWorldPhase.Opening && simulation.Opening.Current != null
                && simulation.Opening.Current.HasDialogue)
            {
                beat = simulation.Opening.BeatIndex;
            }
            else if (simulation.Phase == DreamWorldPhase.NightmareIntro && simulation.NightmareIntro.Current != null
                && simulation.NightmareIntro.Current.HasDialogue)
            {
                beat = simulation.NightmareIntro.BeatIndex;
            }
            else if (simulation.IsNightmareWakeDialogueVisible)
            {
                beat = simulation.NightmareWake.BeatIndex;
            }
            string dialogue = beat >= 0 ? $"DreamWorld:dialogue:{simulation.Phase}:{beat}" : null;
            bool retry = (simulation.Phase == DreamWorldPhase.GameOver && simulation.PhaseTimer > 0.5f)
                || (simulation.Phase == DreamWorldPhase.CockroachAttack && simulation.CockroachStrikeCount > 0);
            string confirmation = retry ? $"DreamWorld:retry:{simulation.Phase}" : null;
            bool blockJump = simulation.Phase == DreamWorldPhase.Opening || simulation.IsInNightmareCinematic
                || simulation.Phase == DreamWorldPhase.CockroachAttack || simulation.Phase == DreamWorldPhase.GameOver;
            inputAdapter.ConfigureNarrativeCommands(dialogue, confirmation, blockJump);
        }

        private void StepFrame(DreamWorldInput input, float dt)
        {
            int fallsBeforeStep = simulation.Falls;
            simulation.Step(input, dt);
            cameraController?.UpdateCamera(simulation, dt);
            worldPresenter?.UpdateWorld(simulation);
            if (IsFallBelowFrame())
            {
                int falls = simulation.Falls;
                simulation.ResolveFallBoundary(true);
                if (simulation.Falls != falls && simulation.Phase != DreamWorldPhase.GameOver)
                {
                    cameraController.SnapTo(simulation);
                    worldPresenter?.UpdateWorld(simulation);
                }
            }

            if (simulation.Falls != fallsBeforeStep)
            {
                WebQaRuntime.LogEvent("dreamworld_fall", $"falls={simulation.Falls} checkpoint={simulation.CheckpointIndex}");
            }

            playerController?.UpdatePlayer(simulation, dt, worldPresenter);
            hudController?.UpdateHud(simulation, dt);
            audioController?.UpdateAudio(simulation, dt);
            if (obstacleQa != null && simulation.IsHiddenBehindRock
                && Mathf.Abs(simulation.CockroachBeamX - simulation.X) <= simulation.CockroachBeamHalfWidth)
            {
                int bit = 1 << simulation.ActiveCoverRockIndex;
                if ((qaObservedShadows & bit) == 0)
                {
                    qaObservedShadows |= bit;
                    WebQaRuntime.LogEvent("dream_shelter_shadow", $"index={simulation.ActiveCoverRockIndex} hidden=True x={simulation.X:F1} beam={simulation.CockroachBeamX:F1}");
                }
            }
            if (obstacleQa != null && simulation.ActiveCoverRockIndex != lastQaCover)
            {
                lastQaCover = simulation.ActiveCoverRockIndex;
                WebQaRuntime.LogEvent("dream_shelter", $"index={lastQaCover} hidden={simulation.IsHiddenBehindRock} x={simulation.X:F1} beam={simulation.CockroachBeamX:F1}");
            }
        }

        private bool IsFallBelowFrame()
        {
            if (cameraController == null)
            {
                return false;
            }

            if (simulation.IsOnFallingClimber &&
                worldPresenter != null &&
                worldPresenter.TryGetClimberBounds(simulation.ClimberIndex, out Bounds bounds))
            {
                return cameraController.IsClimberBelowFrame(bounds);
            }

            return cameraController.IsPlayerBelowFrame(simulation);
        }

        private void HandlePhaseChanged(DreamWorldPhase phase)
        {
            WebQaRuntime.LogEvent(
                "dreamworld_phase",
                $"phase={phase} x={simulation.X:F1} y={simulation.Y:F1} checkpoint={simulation.CheckpointIndex}");
            if (phase == DreamWorldPhase.Finished)
            {
                WebQaRuntime.LogEvent("dreamworld_finished", $"falls={simulation.Falls}");
            }
        }

        private void HandleCheckpointReached(int checkpointIndex)
        {
            CheckpointSave.Reach(gameObject.scene.name, checkpointIndex + 1);
            hudController?.ShowToast($"Folha segura alcançada (Checkpoint {checkpointIndex + 1}).", 3.2f);
            WebQaRuntime.LogEvent("dreamworld_checkpoint", $"index={checkpointIndex} x={simulation.X:F1}");
        }

        private void HandleMessageRaised(string message)
        {
            hudController?.ShowToast(message, 4.2f);
        }
    }
}
