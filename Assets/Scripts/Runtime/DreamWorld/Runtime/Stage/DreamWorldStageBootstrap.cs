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

        private void Start()
        {
            if (audioController == null)
            {
                audioController = GetComponent<DreamWorldAudioController>()
                    ?? gameObject.AddComponent<DreamWorldAudioController>();
            }

            hudController?.BindInput(inputAdapter);

            bool easy = startInEasyMode || WebQaRuntime.Current.AutoPlay;
            int checkpointId = CheckpointSave.InitialCheckpoint(gameObject.scene.name);
            InitializeSimulation(easy, skipOpening: false, initialCheckpointIndex: checkpointId - 1);
        }

        private void InitializeSimulation(bool easyMode, bool skipOpening, int initialCheckpointIndex)
        {
            qaTimeAccumulator = 0f;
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
            if (simulation == null)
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
            DreamWorldInput input = inputAdapter != null ? inputAdapter.Sample() : DreamWorldInput.None;

            if (inputAdapter != null && inputAdapter.ToggleEasyPressed)
            {
                bool nextEasy = !simulation.EasyMode;
                InitializeSimulation(nextEasy, simulation.Opening.IsFinished, simulation.CheckpointIndex);
                hudController?.ShowToast(nextEasy ? "Modo Fácil ativado." : "Modo Normal ativado.", 2.5f);
                return;
            }

            if (inputAdapter != null && inputAdapter.RetryPressed)
            {
                simulation.RetryFromCheckpoint();
            }

            if (!WebQaRuntime.Current.AutoPlay)
            {
                StepFrame(input, dt);
                return;
            }

            qaTimeAccumulator += dt;
            while (qaTimeAccumulator >= DreamWorldQaPilot.StepSeconds)
            {
                qaTimeAccumulator -= DreamWorldQaPilot.StepSeconds;
                StepFrame(DreamWorldQaPilot.ComputeInput(simulation), DreamWorldQaPilot.StepSeconds);
            }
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
