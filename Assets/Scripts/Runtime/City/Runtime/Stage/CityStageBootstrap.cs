using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using YunaLegend.City.Core;
using YunaLegend.Presentation;
using YunaLegend.Progress;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Composition Root for Phase 08 (City_Gameplay).
    /// Connects pure CityRun simulation with 3D Diablo-style isometric scenery, 5-year-old 3D Yuna,
    /// patrolling crowds, blue fairy Nanda, low-pass muffled soundtrack, HUD, and opt-in QA Pilot.
    /// </summary>
    public sealed class CityStageBootstrap : MonoBehaviour
    {
        private CityRun _run;
        private CityQaPilot _qaPilot;
        private CityMazeView _mazeView;
        private CityYuna3DView _yunaView;
        private CityPedestrianView _pedestrianView;
        private CityNandaView _nandaView;
        private CityAudioController _audioController;
        private CityHudController _hudController;
        private CityInteriorOverlayView _interiorOverlayView;
        private Camera _mainCamera;
        private CityLightingPilotView _lightingPilot;
        private CitySkyView _skyView;
        private readonly CityQaPerformanceView _qaPerformance = new CityQaPerformanceView();

        private CityPhase _lastLoggedPhase;
        private int _lastLoggedEarmuffCount;
        private int _lastVerifiedGateCount;
        private float _qaNextSnapshot;
        private int _lastVerifiedWrongRouteCount;
        private bool _auditFailureLogged;
        private int _lastPassedBarrierCount;
        private int _lastRouteLanternIndex = -1;
        private bool _loggedEarmuffTimeout;
        private CityStoryStage _lastPerfStage;
        private int _qaPerfFrames;
        private float _qaPerfElapsed;
        private float _qaPerfWorstMs;
        private int _qaPerfSpikes50Ms;
        private int _qaWinFrames;
        private float _qaWinElapsed;
        private float _qaWinWorstMs;

        public const string ReturnFromFlowerHouseKey = "YunaLegend.City.ReturnFromFlowerHouse";
        public const string CityCompletedPrefKey = "YunaLegend.City.Completed";
        public const string TheatreSceneName = "Theatre_Gameplay";
        private const string EasyModePrefKey = "YunaLegend.EasyMode";
        private const string FlowerHouseSceneName = "FlowerHouse_Gameplay";

        private bool _loadingFlowerHouseScene;
        private bool _loadingTheatreScene;

        public CityRun Run => _run;

        private void Awake()
        {
            EnsureEventSystem();
            EnsureCameraAndLighting();

            bool easyMode = PlayerPrefs.GetInt(EasyModePrefKey, 0) == 1;
            _run = new CityRun(CityMazeCatalog.CreateDefault(), easyMode: easyMode);
            if (PlayerPrefs.GetInt(ReturnFromFlowerHouseKey, 0) == 1)
            {
                PlayerPrefs.DeleteKey(ReturnFromFlowerHouseKey);
                PlayerPrefs.Save();
                _run.ResumeAfterFlowerHouse();
            }

            _qaPilot = new CityQaPilot(auditGates: true);

            _mazeView = new CityMazeView(transform, _run.Catalog);
            _yunaView = new CityYuna3DView(transform);
            _pedestrianView = new CityPedestrianView(transform, _run.Catalog);
            _nandaView = new CityNandaView(transform, _run.Catalog);
            _audioController = new CityAudioController(transform);
            _hudController = new CityHudController(transform);
            _interiorOverlayView = new CityInteriorOverlayView(transform);

            _yunaView.FootstepPlanted += (surface, isLeft) => _audioController.PlayFootstep(surface, isLeft);

            _hudController.RestartRequested += HandleRestart;
            _hudController.MenuRequested += HandleReturnToMenu;

            _lightingPilot = CityLightingPilotView.TryApply(transform);

            _lastLoggedPhase = _run.Phase;
            _lastPerfStage = _run.StoryStage;
            SyncVisuals(0.016f);
        }

        private void Update()
        {
            if (_loadingFlowerHouseScene || _loadingTheatreScene)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            CityInputFrame input = ReadInput(dt);

            _qaPerformance.BeginFrame();
            _run.Step(input, dt);
            _qaPerformance.SimulationFinished();

            // Entering the 2nd door (Casa 2 — A Casa das Flores) launches the playable FlowerHouse stage!
            if (_run.Phase == CityPhase.FlowerHouseCinematic
                && Application.CanStreamedLevelBeLoaded(FlowerHouseSceneName))
            {
                _loadingFlowerHouseScene = true;
                PlayerPrefs.SetInt(ReturnFromFlowerHouseKey, 1);
                PlayerPrefs.Save();
                SceneManager.LoadScene(FlowerHouseSceneName);
                return;
            }

            // Frente C (v4.17): ao concluir a chegada ao teatro (fim da CityEndingCinematic),
            // registrar a conclusao da Cidade nos saves e cortar direto para Theatre_Gameplay.
            if (_run.Phase == CityPhase.Complete)
            {
                PlayerPrefs.SetInt(CityCompletedPrefKey, 1);
                PlayerPrefs.Save();
                EmitQaTelemetryIfEnabled();
                WebQaRuntime.LogEvent("city_transition_to_theatre",
                    "from=City_Gameplay;to=" + TheatreSceneName + ";city_completed=1");

                if (Application.CanStreamedLevelBeLoaded(TheatreSceneName))
                {
                    _loadingTheatreScene = true;
                    CheckpointSave.LoadFresh(TheatreSceneName);
                    return;
                }
            }

            SyncVisuals(dt);
            _qaPerformance.EndFrame(_run);
            EmitQaTelemetryIfEnabled();
        }

        public void SyncVisuals(float dt)
        {
            float aspect = _mainCamera != null ? _mainCamera.aspect : (16f / 9f);
            CityCameraPose pose = CityCameraFraming.Evaluate(
                _run.PlayerX,
                _run.PlayerZ,
                aspect,
                _run.Phase == CityPhase.Ending || _run.Phase == CityPhase.Complete,
                _run.Ending.ReliefBlend);

            if (_mainCamera != null)
            {
                CitySensoryFrame sensory = CitySensoryEvaluator.Evaluate(_run);
                Vector3 camPos = new Vector3(pose.CameraX, pose.CameraY, pose.CameraZ);
                Vector3 lookAt = new Vector3(pose.LookAtX, pose.LookAtY, pose.LookAtZ);
                Vector3 viewBack = (camPos - lookAt).normalized;

                // Subtle camera breath pullback on earmuff relief ("room to breathe") + micro-shake under overload.
                camPos += viewBack * sensory.CameraBreathPullback;
                if (sensory.CameraMicroShake > 0.0001f)
                {
                    float t = _run.ElapsedSeconds;
                    camPos.x += Mathf.Sin(t * 27.3f) * sensory.CameraMicroShake;
                    camPos.y += Mathf.Cos(t * 33.7f) * sensory.CameraMicroShake * 0.65f;
                }

                _mainCamera.fieldOfView = pose.FieldOfView;
                _mainCamera.transform.position = camPos;
                _mainCamera.transform.LookAt(lookAt);
            }

            if (_skyView != null && _mainCamera != null)
            {
                _skyView.Sync(_mainCamera.transform.position);
            }

            _mazeView.Sync(_run, pose, dt, aspect);
            _yunaView.Sync(_run, dt);
            _pedestrianView.Sync(_run, dt);
            _nandaView.Sync(_run, dt);
            _audioController.Sync(_run);
            _hudController.Sync(_run);
            _interiorOverlayView.Sync(_run);
            _lightingPilot?.Sync();
        }

        private CityInputFrame ReadInput(float dt)
        {
            bool holdForMobilePushIn = _interiorOverlayView != null && _interiorOverlayView.IsHoldingDialogueForMobilePushIn;
            bool reading = !holdForMobilePushIn
                && (_run.Opening.HasVisibleDialogue && _run.Phase == CityPhase.Opening
                    || _run.Phase == CityPhase.FlowerHouseCinematic && !_run.FlowerHouse.IsComplete
                    || _run.Phase == CityPhase.Ending && _run.Ending.HasVisibleDialogue
                    || _run.Phase == CityPhase.CatRoomMiniStage && _run.CatRoom.HasVisibleDialogue);
            bool canOpenDoorNow = _run.Phase == CityPhase.Exploring && _run.CanOpenDoor;
            if (WebQaRuntime.Current.AutoPlay)
            {
                CityInputFrame qa = _qaPilot.Decide(_run, dt);
                bool advance = reading && NarrativeCommandInput.Advance("city.dialogue", qa.AdvanceDialogue);
                bool confirm = canOpenDoorNow && NarrativeCommandInput.Confirm("city.door", qa.OpenDoor);
                return new CityInputFrame(qa.MoveX, qa.MoveZ,
                    qa.TriggerEarmuffs && !NarrativeCommandInput.ConsumedThisFrame, advance, confirm);
            }

            float moveX = 0f;
            float moveZ = 0f;
            bool triggerEarmuffs = _hudController.ConsumeTouchEarmuffTrigger();
            bool advanceDialogue = reading && NarrativeCommandInput.Advance("city.dialogue");
            bool openDoor = canOpenDoorNow && NarrativeCommandInput.Confirm("city.door");

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveX -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveX += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveZ += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveZ -= 1f;

                if (!reading && !canOpenDoorNow && !NarrativeCommandInput.ConsumedThisFrame
                    && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame))
                {
                    triggerEarmuffs = true;
                }
            }

            if (reading || NarrativeCommandInput.ConsumedThisFrame)
            {
                triggerEarmuffs = false;
            }

            Vector2 touchMove = _hudController.GetTouchMove();
            if (touchMove.sqrMagnitude > 0.01f)
            {
                moveX = touchMove.x;
                moveZ = touchMove.y;
            }

            // In 2.5D side-scrolling Cat Room, keep raw horizontal moveX & jump directly!
            if (_run.Phase == CityPhase.CatRoomMiniStage)
            {
                bool jump = !reading && !NarrativeCommandInput.ConsumedThisFrame
                    && (triggerEarmuffs || moveZ > 0.35f);
                return new CityInputFrame(moveX, moveZ, jump, advanceDialogue);
            }

            Vector2 worldMove = ProjectInputToIsoGround(moveX, moveZ);
            return new CityInputFrame(worldMove.x, worldMove.y, triggerEarmuffs, advanceDialogue, openDoor);
        }

        private Vector2 ProjectInputToIsoGround(float inputX, float inputY)
        {
            if (Mathf.Abs(inputX) < 0.01f && Mathf.Abs(inputY) < 0.01f)
            {
                return Vector2.zero;
            }

            if (_mainCamera == null)
            {
                return new Vector2(inputX, inputY);
            }

            Vector3 fwd = _mainCamera.transform.forward;
            fwd.y = 0f;
            fwd.Normalize();

            Vector3 right = _mainCamera.transform.right;
            right.y = 0f;
            right.Normalize();

            Vector3 worldDir = right * inputX + fwd * inputY;
            if (worldDir.sqrMagnitude > 1f)
            {
                worldDir.Normalize();
            }

            return new Vector2(worldDir.x, worldDir.z);
        }

        private void EmitQaTelemetryIfEnabled()
        {
            if (!WebQaRuntime.Current.Enabled)
            {
                return;
            }

            if (_run.PassedBarrierCount != _lastPassedBarrierCount)
            {
                _lastPassedBarrierCount = _run.PassedBarrierCount;
                Debug.Log("[QA_EVENT] city_barrier_passed count=" + _run.PassedBarrierCount
                    + " total=" + _run.TotalBarrierCount + " next=" + _run.NextBarrierId
                    + " fone=" + _run.EarmuffState + " timer=" + _run.EarmuffTimer);
            }

            if (_mazeView.ActiveRouteLanternIndex != _lastRouteLanternIndex)
            {
                _lastRouteLanternIndex = _mazeView.ActiveRouteLanternIndex;
                Debug.Log("[QA_EVENT] city_route_light lamp=" + _lastRouteLanternIndex
                    + " waypoint=" + _run.GuidanceWaypointIndex + " next=" + _run.NextBarrierId);
            }

            if (!_loggedEarmuffTimeout && _qaPilot.VerifiedEarmuffTimeout)
            {
                _loggedEarmuffTimeout = true;
                Debug.Log("[QA_EVENT] city_earmuff_timeout_verified active=2 recharge=3");
            }

            int openCount = 0;
            for (int i = 0; i < _run.Catalog.StreetBlockers.Count; i++)
            {
                if (_run.GetBlockerOpenFactor(i) > 0f)
                {
                    openCount++;
                }
            }
            if (openCount > 1)
            {
                Debug.LogError("[QA_EVENT] city_audit_failed simultaneous_open_barriers=" + openCount);
            }

            if (_qaPilot.VerifiedWrongRouteCount != _lastVerifiedWrongRouteCount)
            {
                _lastVerifiedWrongRouteCount = _qaPilot.VerifiedWrongRouteCount;
                Debug.Log("[QA_EVENT] city_wrong_route_verified id=" + _qaPilot.LastVerifiedWrongRouteId
                    + " count=" + _lastVerifiedWrongRouteCount);
            }

            if (!_auditFailureLogged && !string.IsNullOrEmpty(_qaPilot.AuditFailure))
            {
                _auditFailureLogged = true;
                Debug.LogError("[QA_EVENT] city_audit_failed " + _qaPilot.AuditFailure);
            }

            if (_qaPilot.VerifiedClosedGateCount != _lastVerifiedGateCount)
            {
                _lastVerifiedGateCount = _qaPilot.VerifiedClosedGateCount;
                Debug.Log("[QA_EVENT] city_gate_closed_verified id=" + _qaPilot.LastVerifiedGateId
                    + " count=" + _lastVerifiedGateCount);
            }

            float unscaledMs = Time.unscaledDeltaTime * 1000f;
            if (unscaledMs > 0f && unscaledMs < 5000f)
            {
                _qaPerfFrames++;
                _qaPerfElapsed += Time.unscaledDeltaTime;
                if (unscaledMs > _qaPerfWorstMs) _qaPerfWorstMs = unscaledMs;
                if (unscaledMs >= 50f) _qaPerfSpikes50Ms++;

                _qaWinFrames++;
                _qaWinElapsed += Time.unscaledDeltaTime;
                if (unscaledMs > _qaWinWorstMs) _qaWinWorstMs = unscaledMs;
            }

            if (_run.StoryStage != _lastPerfStage)
            {
                LogPerfSummary(_lastPerfStage.ToString());
                _lastPerfStage = _run.StoryStage;
            }

            if (_run.ElapsedSeconds >= _qaNextSnapshot)
            {
                _qaNextSnapshot = _run.ElapsedSeconds + 1f;
                float winFps = _qaWinElapsed > 0.001f ? _qaWinFrames / _qaWinElapsed : 0f;
                Debug.Log(FormattableString.Invariant(
                    $"[QA_EVENT] city_snapshot phase={_run.Phase} stage={_run.StoryStage} x={_run.PlayerX:F3} z={_run.PlayerZ:F3} fone={_run.EarmuffState} progress={_run.LabyrinthProgress} waypoint={_qaPilot.CurrentWaypointIndex} blocker={_run.LastMovementBlockerId} next={_run.NextBarrierId} passed={_run.PassedBarrierCount} open={openCount} fps={winFps:F1} worst_ms={_qaWinWorstMs:F1}"));
                _qaWinFrames = 0;
                _qaWinElapsed = 0f;
                _qaWinWorstMs = 0f;
            }

            if (_run.Phase != _lastLoggedPhase)
            {
                _lastLoggedPhase = _run.Phase;
                Debug.Log("[QA_EVENT] city_phase=" + _run.Phase + " district=" + _run.CurrentDistrict);
                if (_run.Phase == CityPhase.Complete)
                {
                    LogPerfSummary(_lastPerfStage.ToString() + "_Final");
                }
            }

            if (_run.EarmuffActivationsCount != _lastLoggedEarmuffCount)
            {
                _lastLoggedEarmuffCount = _run.EarmuffActivationsCount;
                Debug.Log("[QA_EVENT] city_earmuff_pulse=" + _run.EarmuffActivationsCount);
            }
        }

        private void LogPerfSummary(string label)
        {
            if (_qaPerfFrames <= 0 || _qaPerfElapsed <= 0.001f)
            {
                return;
            }

            float avgFps = _qaPerfFrames / _qaPerfElapsed;
            Debug.Log(FormattableString.Invariant(
                $"[QA_EVENT] city_perf_stage label={label} frames={_qaPerfFrames} avg_fps={avgFps:F1} worst_ms={_qaPerfWorstMs:F1} spikes_50ms={_qaPerfSpikes50Ms}"));
            _qaPerfFrames = 0;
            _qaPerfElapsed = 0f;
            _qaPerfWorstMs = 0f;
            _qaPerfSpikes50Ms = 0;
        }

        private void HandleRestart()
        {
            _run.Reset();
            _qaPilot.Reset();
            _qaNextSnapshot = 0f;
            _lastVerifiedGateCount = 0;
            _lastVerifiedWrongRouteCount = 0;
            _lastLoggedEarmuffCount = 0;
            _auditFailureLogged = false;
            _lastPassedBarrierCount = 0;
            _lastRouteLanternIndex = -1;
            _loggedEarmuffTimeout = false;
            SyncVisuals(0.016f);
        }

        private void HandleReturnToMenu()
        {
            SceneManager.LoadScene("TitleScreen");
        }

        private void EnsureCameraAndLighting()
        {
            _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                _mainCamera = camGo.GetComponent<Camera>();
            }

            _mainCamera.clearFlags = CameraClearFlags.SolidColor;
            _mainCamera.backgroundColor = new Color(0.10f, 0.13f, 0.25f, 1f);
            _mainCamera.nearClipPlane = 0.2f;
            _mainCamera.farClipPlane = 140f;

            // Nocturnal trilight ambient so shadows from street lanterns, car
            // headlights, and fairy Nanda carve depth. Jardim16 (Sérgio,
            // 2026-12-22): the pilot build read TOO dark — he asked for more
            // indirect diffuse fill, so the trilight rises ~40% while the
            // direct sources keep carving the shadows.
            // Jardim19 (Sérgio, 2026-12-22, pacote moderado da pesquisa de
            // lift noturno, diário #3490/#3491): Sky +30% e Equator +~25%
            // para os bolsos levantados pelo grading mostrarem textura em
            // vez de cinza-azul chapado; Ground intacto (ancora o chao).
            // O fog sai do azul quase-preto e casa com o horizonte do
            // CitySkyView: vira perspectiva aerea que LEVANTA a distancia,
            // com o Start alem do primeiro plano para nao tocar nos focos.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.26f, 0.35f, 0.60f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.16f, 0.20f, 0.34f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.07f, 0.13f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.10f, 0.13f, 0.25f, 1f);
            RenderSettings.fogStartDistance = 36f;
            RenderSettings.fogEndDistance = 78f;

            // Keep directional moonlight subtle so the 3 diegetic light sources (lanterns, cars, Nanda) dominate
            Light directional = null;
            Light[] existingLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < existingLights.Length; i++)
            {
                if (existingLights[i].type == LightType.Directional)
                {
                    directional = existingLights[i];
                    break;
                }
            }

            if (directional == null)
            {
                var sunGo = new GameObject("MoonlightDirectional");
                sunGo.transform.SetParent(transform, false);
                sunGo.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
                directional = sunGo.AddComponent<Light>();
                directional.type = LightType.Directional;
            }

            directional.color = new Color(0.55f, 0.68f, 0.96f);
            directional.intensity = 0.50f;
            directional.shadows = LightShadows.Soft;
            directional.shadowStrength = 0.85f;
            directional.shadowBias = 0.05f;
            directional.shadowNormalBias = 0.30f;

            EnsurePostProcessing();

            // Céu de verdade (expansão estética, 2026-12-22): gradiente,
            // estrelas e lua atrás da cidade, seguindo a câmera.
            _skyView = new CitySkyView(transform);
        }

        // Piloto estético (Sérgio, 2026-12-22): a fase não tinha NENHUM
        // pós-processamento em produção — sem Bloom o vidro das lâmpadas e a
        // Nanda não florescem, e sem tonemapping/grading a noite fica lavada.
        // Volume global criado em runtime (a cena é montada pelo bootstrap),
        // mesmo receituário do DarkRoomPostProcessingSetup, com grading
        // pensado para a noite azul + lâmpadas quentes.
        private void EnsurePostProcessing()
        {
            _mainCamera.allowHDR = true;
            UniversalAdditionalCameraData cameraData = _mainCamera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;

            var volumeGo = new GameObject("CityGlobalVolume");
            volumeGo.transform.SetParent(transform, false);
            Volume volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.82f);
            bloom.intensity.Override(0.38f);
            bloom.scatter.Override(0.62f);
            bloom.clamp.Override(6f);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.14f);
            color.contrast.Override(6f);
            color.saturation.Override(7f);

            // Lift de visibilidade noturna (Sérgio, 2026-12-22, pacote
            // moderado): o LiftGammaGain soma luz SO na faixa das sombras,
            // com tinta azul (convencao de noite azul/Purkinje). Os focos
            // dos postes e da Nanda moram nas altas luzes e passam
            // intocados; gamma/gain neutros. Custo ~zero: mesmo passe de
            // pos que ja existe, nenhuma luz nova (protege o desempenho
            // do jardim18). Receita e fontes no diário #3490.
            LiftGammaGain liftGammaGain = profile.Add<LiftGammaGain>(true);
            liftGammaGain.lift.Override(new Vector4(0.05f, 0.06f, 0.095f, 0f));
            liftGammaGain.gamma.Override(new Vector4(1f, 1f, 1f, 0f));
            liftGammaGain.gain.Override(new Vector4(1f, 1f, 1f, 0f));

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.55f);
            vignette.color.Override(new Color(0.02f, 0.02f, 0.05f));
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                esGo.transform.position = Vector3.zero;
            }
        }
    }
}
