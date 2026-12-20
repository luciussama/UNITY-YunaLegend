using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using YunaLegend.Brinquedao.Core;
using YunaLegend.Presentation;
using YunaLegend.Picnic.Runtime;
using YunaLegend.Progress;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.Brinquedao.Runtime
{
    public sealed class PlaygroundStage : MonoBehaviour
    {
        private PlaygroundRun run;
        private PlaygroundScenery scenery;
        private PlaygroundHud hud;
        private PlaygroundAudio audioView;
        private PicnicYunaRigView rig;
        private PlaygroundNanda nanda;
        private SpriteRenderer restingYuna;
        private SpriteRenderer footShadow;
        private Texture2D shadowTexture;
        private Sprite shadowSprite;
        private Sprite drowsySprite;
        private Sprite asleepSprite;
        private Camera stageCamera;
        private PlaygroundBackdropView backdrop;
        private TrailRenderer speedTrail;
        private Material trailMaterial;
        private float pendingTime;
        private PlaygroundOpening opening;
        private PlaygroundOpeningView openingView;
        private int openingBeat = -1;
        private static bool enterFromNightmare;
        private int facing = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSceneEntry() => enterFromNightmare = false;

        public static void ContinueFromNightmare()
        {
            const string scene = "Brinquedao_Gameplay";
            if (!Application.CanStreamedLevelBeLoaded(scene)) return;
            enterFromNightmare = true;
            CheckpointSave.LoadFresh(scene);
        }
        private float gaitDistance;
        private float strideDistance;
        private PlaygroundSpeedFeetView speedFeet;
        private bool jumpQueued;
        private bool autoPlay;
#if UNITY_EDITOR
        [SerializeField] private bool editorAutoPlay;
        public const string EditorAutoPlayPref = "Yuna.Brinquedao.EditorAutoPlay";
#endif
        private bool mobile;
        private PlaygroundSection previousSection;

        private void Start()
        {
            autoPlay = WebQaRuntime.Current.AutoPlay;
#if UNITY_EDITOR
            if (!autoPlay) autoPlay = editorAutoPlay || UnityEditor.EditorPrefs.GetBool(EditorAutoPlayPref, false);
#endif
            mobile = Application.isMobilePlatform || (WebQaRuntime.Current.Enabled && Screen.height > Screen.width);
            int checkpoint = autoPlay ? 0 : CheckpointSave.InitialCheckpoint(gameObject.scene.name);
            bool fromNightmare = enterFromNightmare;
            enterFromNightmare = false;
            // Balanceamento 2026-12-20: a fase passa a ler o toggle global de
            // modo facil (antes ignorado pelo Brinquedao).
            bool easyMode = PlayerPrefs.GetInt("YunaLegend.EasyMode", 0) == 1;
            run = new PlaygroundRun(checkpoint, easyMode);
            scenery = gameObject.AddComponent<PlaygroundScenery>();
            scenery.Build();
            hud = gameObject.AddComponent<PlaygroundHud>();
            hud.Build(mobile);
            audioView = gameObject.AddComponent<PlaygroundAudio>();
            audioView.Build();
            var actor = new GameObject("Yuna · rig 2D");
            actor.transform.SetParent(transform, false);
            rig = actor.AddComponent<PicnicYunaRigView>();
            if (!rig.TryBuild(baseSortingOrder: 10))
                Debug.LogError("Brinquedão: falha ao carregar o rig da Yuna.", this);
            actor.transform.localScale = Vector3.one * 1.48f;
            speedFeet = new GameObject("Pés velozes · rastro ilustrado").AddComponent<PlaygroundSpeedFeetView>();
            speedFeet.Build(actor.transform);
            var resting = new GameObject("Yuna · cochilo", typeof(SpriteRenderer));
            resting.transform.SetParent(transform, false);
            restingYuna = resting.GetComponent<SpriteRenderer>();
            restingYuna.sortingOrder = 10;
            restingYuna.enabled = false;
            var shadowObj = new GameObject("Yuna · sombra de contato", typeof(SpriteRenderer));
            shadowObj.transform.SetParent(transform, false);
            footShadow = shadowObj.GetComponent<SpriteRenderer>();
            footShadow.sortingOrder = 8;
            shadowTexture = PlaygroundProceduralAssets.CreateRadialDiscTexture(1.8f);
            shadowSprite = Sprite.Create(shadowTexture, new Rect(0, 0, shadowTexture.width, shadowTexture.height), new Vector2(0.5f, 0.5f), 64f);
            footShadow.sprite = shadowSprite;
            footShadow.color = new Color(0.18f, 0.12f, 0.24f, 0.30f);
            footShadow.transform.localScale = new Vector3(1.15f, 0.32f, 1f);
            footShadow.enabled = false;
            drowsySprite = PicnicAtlasCatalog.Slice("yuna-sleeping-v1", PicnicAtlasCatalog.YunaDrowsyFrame);
            asleepSprite = PicnicAtlasCatalog.Slice("yuna-sleeping-v1", PicnicAtlasCatalog.YunaAsleepFrame);
            BuildLightingAndCamera();
            stageCamera.backgroundColor = new Color32(236, 224, 198, 255);
            scenery.BindCamera(stageCamera);
            backdrop = stageCamera.gameObject.AddComponent<PlaygroundBackdropView>();
            backdrop.Build(stageCamera);
            BuildSpeedTrail(actor.transform);
            var fairy = new GameObject("Nanda · companheira de voo");
            fairy.transform.SetParent(transform, false);
            nanda = fairy.AddComponent<PlaygroundNanda>();
            nanda.Build();
            fairy.SetActive(false);
            stageCamera.transform.position = CameraTarget();
            run.CheckpointReached += checkpoint =>
            {
                if (!autoPlay) CheckpointSave.Reach(gameObject.scene.name, checkpoint);
                WebQaRuntime.LogEvent("playground_checkpoint", $"index={checkpoint}");
            };
            run.Cue += audioView.Play;
            run.CreativeNotePlayed += note => audioView.Play("echo-" + note);
            previousSection = run.Section;
            if (checkpoint == 0)
            {
                opening = new PlaygroundOpening(fromNightmare);
                var openingRoot = new GameObject("Direção da abertura");
                openingRoot.transform.SetParent(transform, false);
                openingView = openingRoot.AddComponent<PlaygroundOpeningView>();
                openingView.Build();
                hud.SetVisible(false);
                audioView.PresentOpening(opening);
                rig.gameObject.SetActive(false);
                openingView.Present(opening);
                WebQaRuntime.LogEvent("playground_opening", $"fromNightmare={fromNightmare} beat={opening.Index + 1}");
            }
            else
            {
                StartGameplay();
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || hud.MenuPressed)
            {
                SceneManager.LoadScene("TitleScreen");
                return;
            }
            if (hud.NextStagePressed)
            {
                SceneManager.LoadScene("City_Gameplay");
                return;
            }
            Mouse mouse = Mouse.current;
            if (opening != null)
            {
                bool advance = NarrativeCommandInput.Advance("playground.opening");
                UpdateOpening(advance);
                return;
            }
            bool spacePressed = keyboard?.spaceKey.wasPressedThisFrame ?? false;
            bool retryClick = run.Lost && mouse != null && mouse.leftButton.wasPressedThisFrame &&
                !hud.IsMenuPointer(mouse.position.ReadValue());
            bool fallingOut = run.LostToCollapse && !run.CollapseFinished;
            if (!fallingOut && (hud.RetryPressed || (keyboard?.rKey.wasPressedThisFrame ?? false) ||
                (run.Lost && spacePressed) || retryClick))
            {
                run.Retry();
                spacePressed = false;
                hud.ConsumeJump();
                stageCamera.transform.position = CameraTarget();
                jumpQueued = false;
                speedTrail.Clear();
                nanda.Present(PlayerPosition(), 0f, snap: true);
            }

            float steer = hud.Axis;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) steer--;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) steer++;
                jumpQueued |= spacePressed || keyboard.wKey.wasPressedThisFrame
                    || keyboard.upArrowKey.wasPressedThisFrame;
            }
            jumpQueued |= hud.ConsumeJump();
            float dt = Mathf.Min(0.1f, Time.deltaTime);
            pendingTime += dt;
            while (pendingTime >= PlaygroundRun.StepSeconds)
            {
                pendingTime -= PlaygroundRun.StepSeconds;
                run.Tick(autoPlay ? PlaygroundQaPilot.Steer(run) : steer, autoPlay ? PlaygroundQaPilot.Jump(run) : jumpQueued, autoPlay);
                jumpQueued = false;
                gaitDistance += run.Speed * PlaygroundRun.StepSeconds;
                strideDistance += Mathf.Abs(run.Speed) * PlaygroundRun.StepSeconds;
            }

            if (previousSection != run.Section)
            {
                audioView.Play(run.Section == PlaygroundSection.Finished ? "finish" : "boost");
                WebQaRuntime.LogEvent(run.Section == PlaygroundSection.Finished ? "playground_finished" : "playground_section",
                    $"section={run.Section} hits={run.Hits}");
                previousSection = run.Section;
                if (run.Section == PlaygroundSection.Finished &&
                    Application.CanStreamedLevelBeLoaded("City_Gameplay"))
                {
                    enabled = false;
                    SceneManager.LoadScene("City_Gameplay");
                    return;
                }
            }

            facing = PlaygroundMomentum.Facing(run.Speed, facing);
            scenery.Present(run);
            hud.Present(run);
            audioView.Present(run, strideDistance);
            PresentYuna(dt);
            if (run.NapTime > 0f)
                nanda.PresentNap(PlayerPosition(), PlaygroundNapCinematic.Evaluate(run.NapTime), dt);
            else
                nanda.Present(PlayerPosition(), dt);
            float baseSize = mobile ? PlaygroundMobileCameraFraming.HalfHeight(stageCamera.aspect) : 5.6f;
            if (run.EchoLeap) baseSize = Mathf.Max(baseSize,
                PlaygroundMobileCameraFraming.EchoLeapHalfHeight(run.Y, stageCamera.aspect));
            if (run.Section == PlaygroundSection.Breakaway)
                baseSize = Mathf.Max(baseSize, 11.5f / Mathf.Max(0.35f, stageCamera.aspect));
            else if (mobile && run.Section == PlaygroundSection.Sprint)
                baseSize = Mathf.Max(baseSize, 8f / Mathf.Max(0.35f, stageCamera.aspect));
            if (run.Section == PlaygroundSection.Finale)
            {
                float wide = Mathf.Max(baseSize, 7f);
                float portraitFloor = mobile ? 1.32f / Mathf.Max(0.35f, stageCamera.aspect) : 0f;
                baseSize = Mathf.Lerp(wide, Mathf.Max(2.9f, portraitFloor), PlaygroundFinale.Closeup(run.X));
            }
            if (run.NapTime > 0f)
            {
                var nap = PlaygroundNapCinematic.Evaluate(run.NapTime);
                baseSize = mobile ? Mathf.Max(nap.CameraSize, 1.35f / Mathf.Max(0.35f, stageCamera.aspect)) : nap.CameraSize;
            }
            float flightFocus = PlaygroundFinale.Closeup(run.X);
            float sway = Mathf.Sin(run.Time * 6.3f) * flightFocus;
            stageCamera.transform.rotation = Quaternion.Euler(9f + 1.5f * sway, -5f, 2.6f * sway);
            float crest = PlaygroundMobileCameraFraming.CrestFocus(run.X);
            float closeSize = mobile ? Mathf.Max(2.95f, 1.05f / Mathf.Max(0.35f, stageCamera.aspect)) : 2.95f;
            stageCamera.orthographicSize = Mathf.Lerp(stageCamera.orthographicSize,
                Mathf.Lerp(baseSize, closeSize, crest),
                PlaygroundMobileCameraFraming.Blend(dt));
            bool stunt = run.Section == PlaygroundSection.Finale || PlaygroundCourse.InLoops(run.X) || run.Section == PlaygroundSection.Trampolines || run.Section == PlaygroundSection.SideBounces;
            float followRate = PlaygroundFinale.HasWind(run.X) ? 4.8f : stunt ? 2.4f : 1f;
            stageCamera.transform.position = Vector3.Lerp(stageCamera.transform.position, CameraTarget(),
                PlaygroundMobileCameraFraming.Blend(dt * followRate));
            backdrop?.Sync();
        }

        private void UpdateOpening(bool advance)
        {
            opening.Step(Time.unscaledDeltaTime, advance);
            if (opening.Finished)
            {
                openingView.gameObject.SetActive(false);
                Destroy(openingView.gameObject);
                openingView = null;
                opening = null;
                hud.ConsumeJump();
                StartGameplay();
                WebQaRuntime.LogEvent("playground_opening_finished");
                return;
            }

            if (openingBeat != opening.Index)
            {
                openingBeat = opening.Index;
                WebQaRuntime.LogEvent("playground_opening_beat", $"beat={openingBeat + 1}");
            }
            openingView.Present(opening);
            audioView.PresentOpening(opening, openingView.ArrivalTravelDistance);
            float frameTime = Mathf.Floor(opening.Elapsed * 12f) / 12f;
            float approach = opening.Index < 5 ? 0f : opening.Index == 5 ? 0.10f :
                Mathf.SmoothStep(0.10f, 0.72f, frameTime / opening.Current.Duration);
            if (opening.Index >= 5 && openingView.HasArrivalArtwork)
                approach = 0.10f;
            Vector3 normal = CameraTarget();
            stageCamera.transform.position = Vector3.Lerp(normal + new Vector3(-7f, 4.2f, -3f), normal, approach);
            stageCamera.orthographicSize = Mathf.Lerp(11f, NormalCameraSize(), approach);
        }

        private Vector3 PlayerPosition() => run.NapTime > 0f
            ? new Vector3(PlaygroundEpilogue.Rest, PlaygroundEpilogue.MatHeight, -0.18f)
            : new Vector3(PlaygroundCourse.WorldX(run.X), run.Y, PlaygroundCourse.Depth(run.X) - 0.18f);

        private float NormalCameraSize() => mobile
            ? PlaygroundMobileCameraFraming.HalfHeight(stageCamera.aspect) : 5.6f;

        private void StartGameplay()
        {
            stageCamera.transform.position = CameraTarget();
            stageCamera.orthographicSize = NormalCameraSize();
            PresentYuna(0f);
            nanda.gameObject.SetActive(true);
            nanda.Present(PlayerPosition(), 0f, snap: true);
            hud.SetVisible(true);
            audioView.Present(run);
            WebQaRuntime.LogEvent("playground_start", $"section={run.Section}");
        }

        private void PresentYuna(float dt)
        {
            speedFeet.Present(run, gaitDistance, false);
            bool resting = run.NapTime > 0f && drowsySprite != null && asleepSprite != null;
            rig.gameObject.SetActive(!resting);
            restingYuna.enabled = resting;
            if (resting)
            {
                var nap = PlaygroundNapCinematic.Evaluate(run.NapTime);
                restingYuna.sprite = nap.YunaAsleep ? asleepSprite : drowsySprite;
                Bounds bounds = restingYuna.sprite.bounds;
                float scale = (nap.YunaAsleep ? 1.04f : 1.62f) / bounds.size.y;
                float breath = nap.YunaBreathScale;
                restingYuna.transform.localScale = new Vector3(scale, scale * breath, scale);
                restingYuna.transform.localRotation = Quaternion.Euler(0f, 0f, nap.YunaTiltDeg);
                restingYuna.transform.position = new Vector3(PlaygroundEpilogue.Rest - bounds.center.x * scale,
                    PlaygroundEpilogue.MatHeight + 0.06f - bounds.min.y * scale * breath, -0.34f);
                speedTrail.emitting = false;
                if (footShadow != null) footShadow.enabled = false;
                return;
            }
            bool slide = run.Section == PlaygroundSection.Spiral || run.Section == PlaygroundSection.Slides ||
                run.Section == PlaygroundSection.MegaLoop || run.Section == PlaygroundSection.LoopTube ||
                run.Section == PlaygroundSection.FastTube;
            slide &= Mathf.Abs(run.Speed) > 0.15f || !run.Grounded;
            slide |= run.Section == PlaygroundSection.Finale && PlaygroundFinale.Motion(run.X) == FinaleMotion.Tube;
            bool trampoline = run.Section == PlaygroundSection.Trampolines || run.Section == PlaygroundSection.SideBounces ||
                (run.Section == PlaygroundSection.Finale || run.Section == PlaygroundSection.Epilogue) && !run.Grounded;
            bool looping = PlaygroundCourse.InLoops(run.X);
            Vector3 up = looping ? PlaygroundScenery.TrackUp(run.X) : Vector3.up;
            float zOffset = slide ? -0.62f : -0.18f;
            rig.transform.position = new Vector3(PlaygroundCourse.WorldX(run.X), run.Y,
                PlaygroundCourse.Depth(run.X) + zOffset) + up * (slide ? 0.12f : 0f);
            if (footShadow != null)
            {
                bool showShadow = run.Grounded && !slide && !looping && !run.Lost;
                footShadow.enabled = showShadow;
                if (showShadow)
                    footShadow.transform.position = new Vector3(PlaygroundCourse.WorldX(run.X), run.Y + 0.03f, PlaygroundCourse.Depth(run.X) - 0.14f);
            }
            bool showFlight = PlaygroundFinale.HasWind(run.X);
            var pose = showFlight ? PlaygroundPose.EvaluateShowFlight(run) : slide || trampoline
                ? PlaygroundPose.Evaluate(run, slide)
                : PlaygroundPose.EvaluateTraversal(run, strideDistance * (96f / 6f));
            speedTrail.emitting = !run.Lost && (showFlight || run.Speed > 24f);
            speedTrail.time = showFlight ? 0.23f : 0.13f;
            speedTrail.startWidth = showFlight ? 0.24f : 0.14f;
            float tumble = run.Lost && !run.LostToCollapse ? 105f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(run.LoseTime * 2.2f)) : 0f;
            float bank = Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg;
            float trip = run.Section == PlaygroundSection.Sprint && !run.Lost
                ? -20f * Mathf.Clamp01(run.Hurt / 0.65f) : 0f;
            rig.transform.rotation = Quaternion.Euler(0f, 0f, tumble + bank + trip);
            bool reboundsBack = run.Section == PlaygroundSection.Finale &&
                PlaygroundCourse.WorldX(run.X + 0.05f) < PlaygroundCourse.WorldX(run.X);
            rig.ApplyPose(pose, reboundsBack || facing < 0 && run.Hurt <= 0 ? -1 : 1, 1f, dt,
                onGround: run.Grounded && !trampoline,
                exactPose: false);
            speedFeet.Present(run, gaitDistance, !slide && !trampoline && run.Hurt <= 0f);
        }

        private Vector3 CameraTarget()
        {
            if (run.EchoLeap)
                return new Vector3(PlaygroundCourse.WorldX(run.X) + 4f,
                    PlaygroundMobileCameraFraming.EchoLeapAnchorY(run.Y), -18f);
            if (run.NapTime > 0f)
            {
                var nap = PlaygroundNapCinematic.Evaluate(run.NapTime);
                return new Vector3(PlaygroundEpilogue.Rest + nap.CameraOffsetX,
                    PlaygroundEpilogue.MatHeight + nap.CameraOffsetY, -18f);
            }
            float lead = Mathf.Lerp(2f, mobile ? 2.8f : 4f, Mathf.Clamp01(run.Speed / 26f));
            bool looping = PlaygroundCourse.InLoops(run.X);
            if (looping) lead = mobile ? 0.8f : 1.8f;
            if (run.Section == PlaygroundSection.Breakaway) lead = 7.3f;
            else if (run.Section == PlaygroundSection.Sprint) lead = mobile ? 4.7f : 5.3f;
            lead *= facing;
            float crest = PlaygroundMobileCameraFraming.CrestFocus(run.X);
            if (run.Section == PlaygroundSection.Finale)
            {
                float ahead = PlaygroundCourse.WorldX(run.X + 0.2f) - PlaygroundCourse.WorldX(run.X);
                lead = PlaygroundFinale.HasWind(run.X) ? 1.58f : 1.58f + Mathf.Sign(ahead) * 1.35f;
            }
            float anchorY = looping || run.Section == PlaygroundSection.Finale ? 2.7f : 4.2f;
            if (PlaygroundFinale.HasWind(run.X))
            {
                float ahead = Mathf.Min(PlaygroundFinale.PoolStart, run.X + run.Speed * 0.032f);
                float focus = PlaygroundFinale.Closeup(run.X);
                anchorY = Mathf.Lerp(3.2f, 3.95f, focus) + Mathf.Clamp(PlaygroundCourse.Height(ahead) - run.Y,
                    -1.9f, 1.9f);
            }
            return new Vector3(PlaygroundCourse.WorldX(run.X) + Mathf.Lerp(lead, 1.58f, crest),
                (run.LostToCollapse ? run.CollapseOriginY : run.Y) + Mathf.Lerp(anchorY, 2.06f, crest), PlaygroundCourse.Depth(run.X) - 18f);
        }

        private void BuildSpeedTrail(Transform actor)
        {
            var streak = new GameObject("Rastro de velocidade");
            streak.transform.SetParent(actor, false);
            streak.transform.localPosition = new Vector3(0f, 0.48f, 0.25f);
            speedTrail = streak.AddComponent<TrailRenderer>();
            speedTrail.time = 0.13f;
            speedTrail.startWidth = 0.14f;
            speedTrail.endWidth = 0.025f;
            speedTrail.startColor = new Color(0.77f, 0.95f, 1f, 0.45f);
            speedTrail.endColor = new Color(1f, 0.83f, 0.48f, 0f);
            trailMaterial = new Material(Shader.Find("Sprites/Default"));
            speedTrail.sharedMaterial = trailMaterial;
            speedTrail.emitting = false;
        }

        private void OnDestroy()
        {
            if (trailMaterial != null) Destroy(trailMaterial);
            if (shadowSprite != null) Destroy(shadowSprite);
            if (shadowTexture != null) Destroy(shadowTexture);
        }

        private void BuildLightingAndCamera()
        {
            var view = new GameObject("Câmera lateral", typeof(Camera), typeof(AudioListener));
            view.tag = "MainCamera";
            stageCamera = view.GetComponent<Camera>();
            stageCamera.orthographic = true;
            stageCamera.orthographicSize = 5.6f;
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = new Color32(65, 79, 158, 255);
            stageCamera.transform.rotation = Quaternion.Euler(9f, -5f, 0f);
            var key = new GameObject("Iluminação interna do brinquedão", typeof(Light)).GetComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.95f, 0.87f);
            key.intensity = 0.93f;
            key.transform.rotation = Quaternion.Euler(44f, -28f, 0f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = stageCamera.backgroundColor;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 76f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.69f, 0.73f, 0.91f);
        }
    }
}
