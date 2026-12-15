using YunaLegend.Dialogue.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using YunaLegend.Picnic.Core;
using YunaLegend.Presentation;
using YunaLegend.Progress;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.Picnic.Runtime
{
    /// <summary>
    /// Composition root for Picnic_Gameplay (1B faithful port): wires input, pure PicnicSimulation,
    /// opt-in PicnicQaPilot, and specialist SRP views.
    /// </summary>
    public sealed class PicnicStageBootstrap : MonoBehaviour
    {
        [SerializeField] private Camera stageCamera;
        [SerializeField] private PicnicPlatformController platforms;
        [SerializeField] private PicnicSceneryController scenery;
        [SerializeField] private PicnicActorController actors;
        [SerializeField] private PicnicNarrativeAndHudController ui;
        [SerializeField] private PicnicAudioController audioController;

        private const string StoryContext = "picnic.story";
        private bool paused;
        private float qaAccumulatedTime;
        public PicnicSimulation Simulation { get; private set; }

        public void Configure(Camera cam, PicnicPlatformController platformCtrl,
            PicnicSceneryController sceneryCtrl, PicnicActorController actorCtrl,
            PicnicNarrativeAndHudController uiCtrl, PicnicAudioController audioCtrl = null)
        {
            stageCamera = cam;
            platforms = platformCtrl;
            scenery = sceneryCtrl;
            actors = actorCtrl;
            ui = uiCtrl;
            audioController = audioCtrl;
        }

        private void Start()
        {
            var editorPreview = GameObject.Find("PicnicEditorPreview");
            if (editorPreview != null)
            {
                Destroy(editorPreview);
                if (stageCamera != null)
                {
                    var oldBg = stageCamera.transform.Find("GardenPanorama");
                    if (oldBg != null) Destroy(oldBg.gameObject);
                }
            }

            bool easy = PlayerPrefs.GetInt("YunaLegend.EasyMode", 0) == 1;
            int checkpoint = CheckpointSave.InitialCheckpoint(gameObject.scene.name);
            Simulation = new PicnicSimulation(easy, initialCheckpoint: checkpoint,
                qaInvulnerable: WebQaRuntime.Current.AutoPlay);
            Simulation.CheckpointReached += HandleCheckpointReached;
            Simulation.Event += HandleDomainEvent;

            platforms.Build(Simulation.Level);
            scenery.Build(stageCamera, Simulation.Level);
            actors.Build(Simulation);
            ui.Build();
            if (audioController == null)
            {
                audioController = gameObject.AddComponent<PicnicAudioController>();
            }
            audioController.Build();

            ui.AdvanceRequested += HandleAdvance;
            ui.SkipRequested += HandleSkip;
            ui.RetryRequested += HandleRetry;
            ui.MenuRequested += HandleMenu;
            ui.PauseRequested += TogglePause;

            ApplyViews();
            WebQaRuntime.LogEvent("picnic_1b_ready", "platforms=" + Simulation.Level.StaticPlatforms.Count);
        }

        private readonly NarrativeCommandBuffer qaCommandBuffer = new NarrativeCommandBuffer();

        private void Update()
        {
            if (Simulation == null) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) TogglePause();
            if (paused) return;

            float dt = Mathf.Min(0.1f, UnityEngine.Time.deltaTime);
            if (WebQaRuntime.Current.AutoPlay)
            {
                if (Simulation.IsReadingStory)
                {
                    bool skip = NarrativeCommandInput.Skip(StoryContext);
                    qaCommandBuffer.Queue(!skip && NarrativeCommandInput.Advance(StoryContext), skipRequested: skip);
                }
                else
                {
                    qaCommandBuffer.Clear();
                }
                PicnicQaPilot.Advance(Simulation, dt, ref qaAccumulatedTime, FilterQaNarrativeInput);
            }
            else
            {
                float kbAxis = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                             - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float axis = Mathf.Abs(kbAxis) > 0.01f ? kbAxis : ui.TouchAxis;
                bool jump = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || ui.ConsumeTouchJump();
                bool reading = Simulation.IsReadingStory;
                bool advance = reading && NarrativeCommandInput.Advance(StoryContext);
                bool skip = reading && NarrativeCommandInput.Skip(StoryContext);
                jump &= !reading && !NarrativeCommandInput.GameplayInputBlocked;
                Simulation.Step(dt, new PicnicInput(axis, jump, advance, skip));
            }

            ApplyViews();
        }

        private PicnicInput FilterQaNarrativeInput(PicnicSimulation simulation, PicnicInput input)
        {
            if (!simulation.IsReadingStory)
            {
                qaCommandBuffer.Clear();
                return input;
            }
            NarrativeCommandFrame pending = qaCommandBuffer.Take();
            bool skip = pending.Skip || NarrativeCommandInput.Skip(StoryContext);
            bool advance = !skip && (pending.Advance || NarrativeCommandInput.Advance(StoryContext, input.Advance));
            return new PicnicInput(0f, false, advance, skip);
        }

        private void ApplyViews()
        {
            platforms.Apply(Simulation);
            actors.Apply(Simulation);
            scenery.Apply(Simulation);
            ui.Apply(Simulation, paused);
            if (audioController != null) audioController.Apply(Simulation);
        }

        private void TogglePause()
        {
            paused = !paused;
            if (audioController != null) audioController.SetPaused(paused);
            ui.Apply(Simulation, paused);
        }

        private void HandleAdvance()
        {
            NarrativeCommandInput.RequestAdvance(StoryContext);
        }

        private void HandleSkip()
        {
            NarrativeCommandInput.RequestSkip(StoryContext);
        }

        private void HandleRetry()
        {
            if (paused) { TogglePause(); return; }
            if (Simulation.Stage == PicnicStage.GameOver)
            {
                Simulation.Retry();
                ApplyViews();
            }
        }

        private void HandleMenu()
        {
            SceneManager.LoadScene("TitleScreen");
        }

        private void HandleCheckpointReached(int checkpointIndex)
        {
            CheckpointSave.Reach(gameObject.scene.name, checkpointIndex);
        }

        private void HandleDomainEvent(string evt)
        {
            if (audioController != null) audioController.OnDomainEvent(evt);
            WebQaRuntime.LogEvent("picnic_" + evt, $"x={Simulation.PlayerX:F1} y={Simulation.PlayerY:F1} hp={Simulation.Hp}");
            if (evt == "scene-seen:ending")
            {
                CheckpointSave.LoadFresh("DreamWorld_Gameplay");
            }
        }

        private void OnDestroy()
        {
            if (Simulation != null)
            {
                Simulation.Event -= HandleDomainEvent;
                Simulation.CheckpointReached -= HandleCheckpointReached;
            }
            if (ui != null)
            {
                ui.AdvanceRequested -= HandleAdvance;
                ui.SkipRequested -= HandleSkip;
                ui.RetryRequested -= HandleRetry;
                ui.MenuRequested -= HandleMenu;
                ui.PauseRequested -= TogglePause;
            }
        }
    }
}
