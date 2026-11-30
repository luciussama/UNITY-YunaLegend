using UnityEngine;
using YunaLegend.DreamWorld.Core;
using YunaLegend.Qa.Runtime;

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
        [SerializeField] private bool startInEasyMode;

        private DreamWorldSimulation simulation;

        public DreamWorldSimulation Simulation => simulation;

        public void Configure(
            DreamWorldInputAdapter input,
            DreamWorldPlayerController player,
            DreamWorldWorldPresenter world,
            DreamWorldCameraController cam,
            DreamWorldHudController hud)
        {
            inputAdapter = input;
            playerController = player;
            worldPresenter = world;
            cameraController = cam;
            hudController = hud;
        }

        private void Start()
        {
            bool easy = startInEasyMode || WebQaRuntime.Current.AutoPlay;
            InitializeSimulation(easy, skipOpening: false);
        }

        private void InitializeSimulation(bool easyMode, bool skipOpening)
        {
            simulation = new DreamWorldSimulation(easyMode, skipOpening);
            simulation.PhaseChanged += HandlePhaseChanged;
            simulation.CheckpointReached += HandleCheckpointReached;
            simulation.MessageRaised += HandleMessageRaised;

            hudController?.EnsureBuilt();
            playerController?.UpdatePlayer(simulation, 0f);
            worldPresenter?.UpdateWorld(simulation);
            cameraController?.SnapTo(simulation);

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

            float dt = Mathf.Min(0.05f, Time.deltaTime);
            DreamWorldInput input = inputAdapter != null ? inputAdapter.Sample() : DreamWorldInput.None;

            if (inputAdapter != null && inputAdapter.ToggleEasyPressed)
            {
                bool nextEasy = !simulation.EasyMode;
                InitializeSimulation(nextEasy, skipOpening: simulation.Opening.IsFinished);
                hudController?.ShowToast(nextEasy ? "Modo Fácil ativado." : "Modo Normal ativado.", 2.5f);
                return;
            }

            if (inputAdapter != null && inputAdapter.RetryPressed)
            {
                simulation.RetryFromCheckpoint();
            }

            if (WebQaRuntime.Current.AutoPlay)
            {
                input = DreamWorldQaPilot.ComputeInput(simulation);
            }

            simulation.Step(input, dt);
            playerController?.UpdatePlayer(simulation, dt);
            worldPresenter?.UpdateWorld(simulation);
            cameraController?.UpdateCamera(simulation, dt);
            hudController?.UpdateHud(simulation, dt);
        }

        private void HandlePhaseChanged(DreamWorldPhase phase)
        {
            WebQaRuntime.LogEvent(
                "dreamworld_phase",
                $"phase={phase} x={simulation.X:F1} y={simulation.Y:F1} checkpoint={simulation.CheckpointIndex}");
        }

        private void HandleCheckpointReached(int checkpointIndex)
        {
            hudController?.ShowToast($"Folha segura alcançada (Checkpoint {checkpointIndex + 1}).", 3.2f);
            WebQaRuntime.LogEvent("dreamworld_checkpoint", $"index={checkpointIndex} x={simulation.X:F1}");
        }

        private void HandleMessageRaised(string message)
        {
            hudController?.ShowToast(message, 4.2f);
        }
    }
}
