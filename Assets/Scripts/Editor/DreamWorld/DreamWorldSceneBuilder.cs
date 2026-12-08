using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YunaLegend.DreamWorld.Core;
using YunaLegend.DreamWorld.Runtime;

namespace YunaLegend.Editor.DreamWorld
{
    /// <summary>
    /// Construtor v2 da cena DreamWorld_Gameplay.unity (Fase 6 - O Jardim dos Sonhos),
    /// incorporando integralmente o Plano de Acao do Game Artist Agent (P0 + P1 + P2):
    /// - Lua ilustrada + halo radial aditivo + nuvens + ceu estrelado + nevoa de abismo (P0.1)
    /// - Malhas 3D decimadas para WebGL + dente-de-leao 2.5D ilustrado (P0.2)
    /// - Cotonete legivel na abelha, olhos brilhantes na aranha, asas translucidas no besouro/abelha (P0.3)
    /// - Fios de teia finos reluzentes e galhos espinhosos continuos sem cortes no ar (P0.4)
    /// - Shader Painterly noturno em todos os 3D + Rim Light lunar e sombra de contato em Yuna/Nanda 2D (P1)
    /// - Esporos acoplados a camera + fitas de vento no voo + pos-processamento pictorico (P2)
    /// </summary>
    public static class DreamWorldSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/DreamWorld_Gameplay.unity";
        private const string MeshesDir = "Assets/Art/DreamWorld/Meshes";
        private const string TexturesDir = "Assets/Art/DreamWorld/Textures";
        private const string SpritesDir = "Assets/Art/DreamWorld/Sprites";
        private const string MaterialsDir = "Assets/Art/DreamWorld/Materials";
        private const string PostProcessPath = "Assets/Art/DreamWorld/DreamWorld_PostProcessProfile.asset";
        private const string EvidenceDir = "Evidence/DreamWorld";
        private static readonly string[] ThornMeshVariants =
        {
            "dw_thorn_branch_pointed_0",
            "dw_thorn_branch_pointed_1",
            "dw_thorn_branch_pointed_2"
        };

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Jogar (Play Direto)", false, 10)]
        public static void PlayDreamWorldDirectly()
        {
            if (TryOpenDreamWorldScene())
            {
                EditorApplication.isPlaying = true;
            }
        }

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Abrir Cena", false, 20)]
        private static void OpenDreamWorldScene() => TryOpenDreamWorldScene();

        private static bool TryOpenDreamWorldScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return false;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorSceneManager.playModeStartScene = null;
            return true;
        }

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Reconstruir Cena", false, 25)]
        public static void BuildDreamWorldScene()
        {
            EditorSceneManager.playModeStartScene = null;
            EnsureDirectory(MaterialsDir);
            AssetDatabase.Refresh();
            EnsureTextureImporters();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var meshCache = new Dictionary<string, Mesh>();
            var matCache = new Dictionary<string, Material>();

            ConfigureNocturnalAtmosphere();
            CreateMoonlightAndFill();
            CreatePostProcessVolume();

            Camera mainCam = CreateMainCamera(out DreamWorldCameraController camCtrl);
            Transform skyRoot = CreateStarrySkyBackdrop(matCache);
            Transform moonRoot = CreatePaintedMoonAndHalo(matCache);
            Transform cloudRoot = CreateNocturnalClouds(matCache);
            Transform fogRoot = CreateAbyssHeightFog(matCache);

            CreateCameraAttachedSpores(mainCam.transform, matCache);
            ParticleSystem windRibbons = CreateCameraWindRibbons(mainCam.transform, matCache);

            DreamWorldLayoutSpec layout = DreamWorldLayout.Build(false);
            var climberBindings = new List<DreamWorldWorldPresenter.ClimberBinding>();
            var beetleBindings = new List<DreamWorldWorldPresenter.BeetleBinding>();
            var beeBindings = new List<DreamWorldWorldPresenter.BeeBinding>();
            var spiderBindings = new List<DreamWorldWorldPresenter.SpiderBinding>();
            var glowBindings = new List<DreamWorldWorldPresenter.CheckpointGlowBinding>();

            var envRoot = new GameObject("DreamWorld_Environment");
            BuildPlatformsAndClearing(envRoot.transform, layout, meshCache, matCache, glowBindings);
            BuildClimbersAndWebs(envRoot.transform, layout, meshCache, matCache, climberBindings);
            BuildBeetles(envRoot.transform, layout, matCache, beetleBindings);
            BuildBees(envRoot.transform, layout, matCache, beeBindings);
            BuildSpiders(envRoot.transform, layout, matCache, spiderBindings);
            BuildThornCorridor(envRoot.transform, layout, meshCache, matCache);
            DreamWorldCockroachEscapePresenter cockroachEscape = BuildCockroachMudEscape(
                envRoot.transform, layout, matCache, skyRoot, moonRoot, cloudRoot, fogRoot);
            BuildParallaxForestDecor(envRoot.transform, meshCache, matCache);

            DreamWorldPlayerController playerCtrl = CreatePlayerAndSleepingNanda(meshCache, matCache);

            var presenterGo = new GameObject("DreamWorld_WorldPresenter");
            var presenter = presenterGo.AddComponent<DreamWorldWorldPresenter>();
            presenter.Configure(
                climberBindings.ToArray(),
                beetleBindings.ToArray(),
                beeBindings.ToArray(),
                spiderBindings.ToArray(),
                glowBindings.ToArray(),
                skyRoot,
                moonRoot,
                cloudRoot,
                fogRoot,
                mainCam.transform,
                windRibbons,
                cockroachEscape);

            var hudGo = new GameObject("DreamWorld_HUD");
            var hudCtrl = hudGo.AddComponent<DreamWorldHudController>();

            var inputGo = new GameObject("DreamWorld_Input");
            var inputAdapter = inputGo.AddComponent<DreamWorldInputAdapter>();

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var audioGo = new GameObject("DreamWorld_Audio");
            var audioCtrl = audioGo.AddComponent<DreamWorldAudioController>();
            const string audioDir = "Assets/Audio/DreamWorld/Resources";
            audioCtrl.Configure(
                AssetDatabase.LoadAssetAtPath<AudioClip>(audioDir + "/Misty Blues.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>(audioDir + "/jump-girl.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>(audioDir + "/wings-beetle.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>(audioDir + "/wings-bee-v2.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>(audioDir + "/wings-dive.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/land_plush.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/fairy_twinkle.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/game_over_fall.wav"));

            var bootstrapGo = new GameObject("DreamWorld_Bootstrap");
            var bootstrap = bootstrapGo.AddComponent<DreamWorldStageBootstrap>();
            bootstrap.Configure(inputAdapter, playerCtrl, presenter, camCtrl, hudCtrl, audioCtrl);

            var previewSim = new DreamWorldSimulation(false, false);
            playerCtrl.transform.position = DreamWorldCoordinates.ToWorldPoint(previewSim.X, previewSim.Y, -0.18f);
            camCtrl.SnapTo(previewSim);
            presenter.UpdateWorld(previewSim);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[DreamWorldSceneBuilder] Cena v2 construida com sucesso em: " + ScenePath);
        }

        public static void BuildAndCaptureBatch()
        {
            BuildDreamWorldScene();
            CaptureVerificationScreenshots();
        }

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Capturar Galho e Folha Planadora", false, 32)]
        public static void CaptureBranchLeafHandoff()
        {
            if (!File.Exists(ScenePath))
            {
                BuildDreamWorldScene();
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureTakeoffTreeVisual();
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory(EvidenceDir);

            Camera cam = Camera.main;
            var player = Object.FindFirstObjectByType<DreamWorldPlayerController>();
            var presenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            var cameraController = Object.FindFirstObjectByType<DreamWorldCameraController>();
            if (cam == null || player == null || presenter == null || cameraController == null)
            {
                throw new System.InvalidOperationException(
                    "[DreamWorldSceneBuilder] Componentes obrigatorios ausentes para captura do galho.");
            }

            var sim = new DreamWorldSimulation(easyMode: true);
            int maxSteps = (int)(240f / DreamWorldQaPilot.StepSeconds);
            for (int i = 0; i < maxSteps
                && sim.CheckpointIndex < DreamWorldConfig.GlideCheckpointIndex
                && sim.Falls == 0
                && sim.Phase != DreamWorldPhase.Finished; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), DreamWorldQaPilot.StepSeconds);
            }

            if (sim.CheckpointIndex != DreamWorldConfig.GlideCheckpointIndex
                || sim.Phase != DreamWorldPhase.GlideApproach)
            {
                throw new System.InvalidOperationException(
                    $"[DreamWorldSceneBuilder] Piloto nao alcancou o galho: phase={sim.Phase}, checkpoint={sim.CheckpointIndex}, falls={sim.Falls}.");
            }

            cameraController.SnapTo(sim);
            presenter.UpdateWorld(sim);
            player.UpdatePlayer(sim, 0f, presenter);
            CaptureShot(cam, "11_tree_branch_review_v3.png");
            Debug.Log("[DreamWorldSceneBuilder] Captura v3 do galho seguro salva.");
        }

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Capturar Folha-Paraquedas e Espinhos", false, 33)]
        public static void CaptureGlideThornRevision()
        {
            if (!File.Exists(ScenePath))
            {
                throw new System.InvalidOperationException(
                    "[DreamWorldSceneBuilder] A cena existente nao foi encontrada; nao sera reconstruida para esta revisao.");
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;
            var player = Object.FindFirstObjectByType<DreamWorldPlayerController>();
            var presenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            var cameraController = Object.FindFirstObjectByType<DreamWorldCameraController>();
            if (cam == null || player == null || presenter == null || cameraController == null)
            {
                throw new System.InvalidOperationException(
                    "[DreamWorldSceneBuilder] Componentes obrigatorios ausentes para captura dos espinhos.");
            }

            EnsureGlideThornVisuals(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory(EvidenceDir);

            var sim = new DreamWorldSimulation(easyMode: true);
            const float captureX = 34028f;
            int maxSteps = (int)(240f / DreamWorldQaPilot.StepSeconds);
            for (int i = 0; i < maxSteps
                && sim.Falls == 0
                && sim.Phase != DreamWorldPhase.Finished; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), DreamWorldQaPilot.StepSeconds);
                if (sim.Phase == DreamWorldPhase.Gliding && sim.X >= captureX)
                {
                    cameraController.SnapTo(sim);
                    presenter.UpdateWorld(sim);
                    player.UpdatePlayer(sim, 0f, presenter);
                    CaptureShot(cam, "13_glider_parachute_thorns_transition.png");
                    Debug.Log("[DreamWorldSceneBuilder] Captura do voo com folha-paraquedas salva.");
                    return;
                }
            }

            throw new System.InvalidOperationException(
                $"[DreamWorldSceneBuilder] Piloto nao alcancou o trecho de espinhos para captura: phase={sim.Phase}, x={sim.X}, falls={sim.Falls}.");
        }

        public static void CaptureClimbRefinementEvidenceBatch()
        {
            if (!File.Exists(ScenePath))
            {
                BuildDreamWorldScene();
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(EvidenceDir);

            Camera cam = Camera.main;
            var player = Object.FindFirstObjectByType<DreamWorldPlayerController>();
            var presenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            if (cam == null || player == null || presenter == null)
            {
                throw new System.InvalidOperationException("[DreamWorldSceneBuilder] Componentes ausentes para captura de refino.");
            }

            string seqDir = Path.Combine(EvidenceDir, "climb_seq");
            Directory.CreateDirectory(seqDir);

            var simGrass = new DreamWorldSimulation(false, true);
            const float dt = 1f / 60f;
            int frameIdx = 0;

            // 1. Approach and grab
            for (int step = 0; step < 360; step++)
            {
                bool jumpNow = simGrass.Phase == DreamWorldPhase.Grounded && simGrass.X >= 360f;
                simGrass.Step(new DreamWorldInput(1f, 0f, jumpNow), dt);
                presenter.UpdateWorld(simGrass);
                player.UpdatePlayer(simGrass, dt, presenter);
                if (simGrass.Phase == DreamWorldPhase.Climbing)
                {
                    cam.transform.SetPositionAndRotation(
                        new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                        Quaternion.Euler(3.2f, 2.0f, 0f));
                    CaptureShot(cam, $"climb_seq/frame_{frameIdx++:D3}.png");
                    break;
                }
            }

            // 2. Rest & breathing (exact same 30th step as climb_diag_00_before.png!)
            for (int step = 0; step < 30; step++)
            {
                simGrass.Step(DreamWorldInput.None, dt);
                presenter.UpdateWorld(simGrass);
                player.UpdatePlayer(simGrass, dt, presenter);
                if (step % 5 == 4)
                {
                    cam.transform.SetPositionAndRotation(
                        new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                        Quaternion.Euler(3.2f, 2.0f, 0f));
                    CaptureShot(cam, $"climb_seq/frame_{frameIdx++:D3}.png");
                }
            }

            cam.transform.SetPositionAndRotation(
                new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                Quaternion.Euler(3.2f, 2.0f, 0f));
            CaptureShot(cam, "climb_diag_00_after.png");
            CaptureShot(cam, "02_grass_stalks.png");

            // Capture proof frame WITHOUT the stalk so art direction can verify continuous dress fold across hips -> thighs
            string stalkMeshName = simGrass.CurrentClimber != null ? simGrass.CurrentClimber.Id + "_Mesh" : "grass-0_Mesh";
            GameObject firstStalk = GameObject.Find(stalkMeshName);
            Renderer firstStalkRenderer = firstStalk != null && firstStalk.TryGetComponent(out Renderer sr) ? sr : null;
            if (firstStalkRenderer != null)
            {
                firstStalkRenderer.enabled = false;
                CaptureShot(cam, "climb_skirt_no_stalk_proof.png");
                firstStalkRenderer.enabled = true;
            }

            // 3. Climb up two full cycles (~2 * 56u), capturing high/low stride extremes + pause on angled stalk + climb down one cycle
            for (int step = 0; step < 34; step++)
            {
                simGrass.Step(new DreamWorldInput(0f, 1f, false), dt);
                presenter.UpdateWorld(simGrass);
                player.UpdatePlayer(simGrass, dt, presenter);
                if (step == 8)
                {
                    cam.transform.SetPositionAndRotation(
                        new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                        Quaternion.Euler(3.2f, 2.0f, 0f));
                    CaptureShot(cam, "climb_skirt_stride_high.png");
                }
                else if (step == 20)
                {
                    cam.transform.SetPositionAndRotation(
                        new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                        Quaternion.Euler(3.2f, 2.0f, 0f));
                    CaptureShot(cam, "climb_skirt_stride_low.png");
                }

                if (step % 3 == 2)
                {
                    cam.transform.SetPositionAndRotation(
                        new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                        Quaternion.Euler(3.2f, 2.0f, 0f));
                    CaptureShot(cam, $"climb_seq/frame_{frameIdx++:D3}.png");
                }
            }

            // Pause at rest on the curved/angled upper stalk
            for (int step = 0; step < 12; step++)
            {
                simGrass.Step(DreamWorldInput.None, dt);
                presenter.UpdateWorld(simGrass);
                player.UpdatePlayer(simGrass, dt, presenter);
                if (step % 4 == 3)
                {
                    cam.transform.SetPositionAndRotation(
                        new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                        Quaternion.Euler(3.2f, 2.0f, 0f));
                    CaptureShot(cam, $"climb_seq/frame_{frameIdx++:D3}.png");
                }
            }

            CaptureShot(cam, "climb_hug_angled_stalk.png");

            // Climb down deeply into the skinny lower stem to verify exact 3D contour tracking top-to-bottom
            for (int step = 0; step < 54; step++)
            {
                simGrass.Step(new DreamWorldInput(0f, -1f, false), dt);
                presenter.UpdateWorld(simGrass);
                player.UpdatePlayer(simGrass, dt, presenter);
                if (step == 18)
                {
                    cam.transform.SetPositionAndRotation(
                        new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                        Quaternion.Euler(3.2f, 2.0f, 0f));
                    CaptureShot(cam, "climb_stalk_mid_stem.png");
                }
                else if (step == 53)
                {
                    cam.transform.SetPositionAndRotation(
                        new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                        Quaternion.Euler(3.2f, 2.0f, 0f));
                    CaptureShot(cam, "climb_stalk_lower_stem.png");

                    // Temporary edge overlay proving TryGetClimbSurface matches the real 3D stalk pixel-for-pixel
                    GameObject stalkOverlay = CreateTemporaryStalkEdgeOverlay(simGrass, presenter);
                    CaptureShot(cam, "climb_stalk_edge_overlay_proof.png");
                    Object.DestroyImmediate(stalkOverlay);
                }

                if (step % 3 == 2)
                {
                    cam.transform.SetPositionAndRotation(
                        new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                        Quaternion.Euler(3.2f, 2.0f, 0f));
                    CaptureShot(cam, $"climb_seq/frame_{frameIdx++:D3}.png");
                }
            }

            // 4. Jump exit (skirt & far pigtail recover aerial pose immediately)
            simGrass.Step(new DreamWorldInput(1f, 0f, true), dt);
            presenter.UpdateWorld(simGrass);
            player.UpdatePlayer(simGrass, dt, presenter);
            cam.transform.position = new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f);
            CaptureShot(cam, $"climb_seq/frame_{frameIdx++:D3}.png");

            for (int step = 0; step < 16; step++)
            {
                simGrass.Step(new DreamWorldInput(1f, 0f, false), dt);
                presenter.UpdateWorld(simGrass);
                player.UpdatePlayer(simGrass, dt, presenter);
                if (step % 4 == 3)
                {
                    cam.transform.position = new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f);
                    CaptureShot(cam, $"climb_seq/frame_{frameIdx++:D3}.png");
                }
            }

            CaptureShot(cam, "climb_04_jump_exit.png");
            Debug.Log($"[DreamWorldSceneBuilder] CLIMB_REFINE_OK frames={frameIdx}");
        }

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Capturar Evidencia Apoio Besouro e Abelha", false, 34)]
        public static void CaptureInsectSupportEvidenceBatch()
        {
            if (!File.Exists(ScenePath))
            {
                BuildDreamWorldScene();
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(EvidenceDir);

            Camera cam = Camera.main;
            var player = Object.FindFirstObjectByType<DreamWorldPlayerController>();
            var presenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            var cameraController = Object.FindFirstObjectByType<DreamWorldCameraController>();
            if (cam == null || player == null || presenter == null || cameraController == null)
            {
                throw new System.InvalidOperationException(
                    "[DreamWorldSceneBuilder] Componentes obrigatorios ausentes para captura de apoio dos insetos.");
            }

            CaptureSingleInsectEvidence(cam, player, presenter, cameraController, beetle: true, legacyRight: 100f);
            CaptureSingleInsectEvidence(cam, player, presenter, cameraController, beetle: false, legacyRight: 98f);
            Debug.Log("[DreamWorldSceneBuilder] INSECT_SUPPORT_EVIDENCE_OK");
        }

        private static void CaptureSingleInsectEvidence(
            Camera cam,
            DreamWorldPlayerController player,
            DreamWorldWorldPresenter presenter,
            DreamWorldCameraController cameraController,
            bool beetle,
            float legacyRight)
        {
            string tag = beetle ? "beetle" : "bee";
            var profile = beetle ? DreamWorldInsectSupport.Beetle : DreamWorldInsectSupport.Bee;
            const float dt = 1f / 60f;

            // Pass 1: Walk onto head past legacy limit -> stop at last valid edge -> overlay -> walk off and fall
            var sim = CreateLandedInsectSimulation(beetle, profile.Left + 25f, dt);
            float walkHeadOffset = beetle ? 124f : 126f;
            int guard = 0;
            while (guard++ < 360)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
                presenter.UpdateWorld(sim);
                player.UpdatePlayer(sim, dt, presenter);
                DreamWorldPoint poseNow = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
                if (sim.X - poseNow.X >= walkHeadOffset)
                {
                    break;
                }
            }

            cameraController.SnapTo(sim);
            presenter.UpdateWorld(sim);
            player.UpdatePlayer(sim, dt, presenter);
            CaptureShot(cam, $"insect_{tag}_01_walk_head.png");

            // Continue walking until the last valid point before the front edge (Right - 2f), then stop
            guard = 0;
            while (guard++ < 120)
            {
                DreamWorldPoint poseNow = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
                if (sim.X - poseNow.X >= profile.Right - 3.5f)
                {
                    break;
                }

                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
                presenter.UpdateWorld(sim);
                player.UpdatePlayer(sim, dt, presenter);
            }

            for (int i = 0; i < 8; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
                presenter.UpdateWorld(sim);
                player.UpdatePlayer(sim, dt, presenter);
            }

            cameraController.SnapTo(sim);
            presenter.UpdateWorld(sim);
            player.UpdatePlayer(sim, dt, presenter);
            CaptureShot(cam, $"insect_{tag}_02_stop_last_edge.png");

            // Temporary debug overlay on real game camera: profile curve + legacy edge (red) + new edge (lime) + logical foot (yellow)
            DreamWorldPoint poseOverlay = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
            GameObject overlay = CreateTemporarySupportOverlay(profile, poseOverlay, legacyRight, sim.X, sim.Y);
            CaptureShot(cam, $"insect_{tag}_overlay.png");
            Object.DestroyImmediate(overlay);

            // Step past the front edge without jumping -> immediate fall
            for (int i = 0; i < 10; i++)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
                presenter.UpdateWorld(sim);
                player.UpdatePlayer(sim, dt, presenter);
            }

            cameraController.SnapTo(sim);
            presenter.UpdateWorld(sim);
            player.UpdatePlayer(sim, dt, presenter);
            CaptureShot(cam, $"insect_{tag}_03_fall_past_edge.png");

            // Pass 2: Jump cleanly from the last valid point on the head
            var simJump = CreateLandedInsectSimulation(beetle, profile.Right - 2f, dt);
            for (int i = 0; i < 4; i++)
            {
                simJump.Step(DreamWorldInput.None, dt);
                presenter.UpdateWorld(simJump);
                player.UpdatePlayer(simJump, dt, presenter);
            }

            simJump.Step(new DreamWorldInput(0f, 0f, true), dt);
            for (int i = 0; i < 10; i++)
            {
                simJump.Step(new DreamWorldInput(1f, 0f, false), dt);
                presenter.UpdateWorld(simJump);
                player.UpdatePlayer(simJump, dt, presenter);
            }

            cameraController.SnapTo(simJump);
            presenter.UpdateWorld(simJump);
            player.UpdatePlayer(simJump, dt, presenter);
            CaptureShot(cam, $"insect_{tag}_04_jump_from_last_edge.png");
        }

        private static DreamWorldSimulation CreateLandedInsectSimulation(bool beetle, float offset, float dt)
        {
            var sim = new DreamWorldSimulation(false, true);
            var profile = beetle ? DreamWorldInsectSupport.Beetle : DreamWorldInsectSupport.Bee;
            DreamWorldPoint pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
            var simType = typeof(DreamWorldSimulation);
            simType.GetProperty(nameof(DreamWorldSimulation.Phase)).SetValue(sim, DreamWorldPhase.Airborne);
            simType.GetProperty(nameof(DreamWorldSimulation.SupportKind)).SetValue(sim, DreamWorldSupportKind.None);
            simType.GetProperty(nameof(DreamWorldSimulation.X)).SetValue(sim, pose.X + offset);
            simType.GetProperty(nameof(DreamWorldSimulation.Y)).SetValue(sim, pose.Y + profile.TopAt(offset) - 8f);
            simType.GetProperty(nameof(DreamWorldSimulation.VelocityX)).SetValue(sim, 0f);
            simType.GetProperty(nameof(DreamWorldSimulation.VelocityY)).SetValue(sim, 160f);

            for (int i = 0; i < 20 && sim.Phase == DreamWorldPhase.Airborne; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
            }

            return sim;
        }

        private static GameObject CreateTemporarySupportOverlay(
            DreamWorldInsectSupport profile,
            DreamWorldPoint pose,
            float legacyRight,
            float footX,
            float footY)
        {
            var root = new GameObject("Temp_InsectSupportOverlay");
            const float z = -0.35f;

            // 1. Dorsal profile curve (bright green)
            var curvePts = new Vector3[profile.PointCount];
            for (int i = 0; i < profile.PointCount; i++)
            {
                curvePts[i] = DreamWorldCoordinates.ToWorldPoint(
                    pose.X + profile.OffsetAt(i),
                    pose.Y + profile.HeightAt(i),
                    z);
            }

            AddDebugLine(root.transform, "ProfileCurve", curvePts, new Color(0.25f, 1f, 0.45f, 1f), 0.045f);

            // 2. Legacy front edge (red vertical line)
            float legacyY = pose.Y + profile.TopAt(legacyRight);
            AddDebugLine(root.transform, "LegacyEdge", new[]
            {
                DreamWorldCoordinates.ToWorldPoint(pose.X + legacyRight, legacyY - 55f, z),
                DreamWorldCoordinates.ToWorldPoint(pose.X + legacyRight, legacyY + 85f, z),
            }, new Color(1f, 0.22f, 0.22f, 1f), 0.04f);

            // 3. New front edge (cyan vertical line)
            float newY = pose.Y + profile.TopAt(profile.Right);
            AddDebugLine(root.transform, "NewEdge", new[]
            {
                DreamWorldCoordinates.ToWorldPoint(pose.X + profile.Right, newY - 55f, z),
                DreamWorldCoordinates.ToWorldPoint(pose.X + profile.Right, newY + 55f, z),
            }, new Color(0.2f, 0.95f, 1f, 1f), 0.04f);

            // 4. Logical foot point crosshair (bright yellow)
            Vector3 fp = DreamWorldCoordinates.ToWorldPoint(footX, footY, z - 0.02f);
            AddDebugLine(root.transform, "FootCrossH", new[] { fp + Vector3.left * 0.14f, fp + Vector3.right * 0.14f }, Color.yellow, 0.045f);
            AddDebugLine(root.transform, "FootCrossV", new[] { fp + Vector3.down * 0.14f, fp + Vector3.up * 0.14f }, Color.yellow, 0.045f);

            return root;
        }

        private static GameObject CreateTemporaryStalkEdgeOverlay(
            DreamWorldSimulation sim,
            DreamWorldWorldPresenter presenter)
        {
            var root = new GameObject("Temp_StalkEdgeOverlay");
            var spec = sim.CurrentClimber;
            if (spec == null)
            {
                return root;
            }

            float minY = DreamWorldCoordinates.ToWorldY(spec.Bottom) + 0.15f;
            float maxY = DreamWorldCoordinates.ToWorldY(spec.Top) - 0.10f;
            const int samples = 36;
            var leftPts = new Vector3[samples];
            var rightPts = new Vector3[samples];
            for (int i = 0; i < samples; i++)
            {
                float y = Mathf.Lerp(minY, maxY, i / (float)(samples - 1));
                presenter.TryGetClimbSurface(sim, y, out Vector3 contact, out float halfW);
                leftPts[i] = new Vector3(contact.x - halfW, y, contact.z - 0.08f);
                rightPts[i] = new Vector3(contact.x + halfW, y, contact.z - 0.08f);
            }

            AddDebugLine(root.transform, "StalkLeftEdge", leftPts, new Color(0.15f, 1f, 1f, 1f), 0.032f);
            AddDebugLine(root.transform, "StalkRightEdge", rightPts, new Color(1f, 0.25f, 0.85f, 1f), 0.032f);
            return root;
        }

        private static void AddDebugLine(Transform parent, string name, Vector3[] points, Color color, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = points.Length;
            lr.SetPositions(points);
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = color;
            lr.sharedMaterial = mat;
            lr.startColor = color;
            lr.endColor = color;
        }

        public static void CaptureCentipedeRootEndsBatch()
        {
            if (!File.Exists(ScenePath))
            {
                BuildDreamWorldScene();
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(EvidenceDir);

            Camera cam = Camera.main;
            var presenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            if (cam == null || presenter == null)
            {
                Debug.LogError("[DreamWorldSceneBuilder] Camera ou presenter ausente na captura da raiz da centopeia.");
                return;
            }

            var sim = new DreamWorldSimulation(false, true);
            presenter.UpdateWorld(sim);

            DreamWorldPlatformSpec entrance = sim.Layout.FindCheckpoint(0);
            DreamWorldPlatformSpec exit = sim.Layout.FindCheckpoint(1);
            float startX = DreamWorldCoordinates.ToWorldX(entrance.Right);
            float endX = DreamWorldCoordinates.ToWorldX(exit.CenterX);

            float prevFov = cam.fieldOfView;
            cam.fieldOfView = 56f;

            // Retrato mobile (540x1200, 9:20) mostrando inicio esquerdo e fim direito da raiz da centopeia.
            cam.transform.SetPositionAndRotation(new Vector3(startX - 0.8f, -1.6f, -15.5f), Quaternion.identity);
            CaptureShotSized(cam, "centipede_root_entry_portrait.png", 540, 1200);

            cam.transform.SetPositionAndRotation(new Vector3(endX + 0.8f, -0.4f, -15.5f), Quaternion.identity);
            CaptureShotSized(cam, "centipede_root_exit_portrait.png", 540, 1200);

            cam.fieldOfView = prevFov;
            Debug.Log("[DreamWorldSceneBuilder] Capturas de inicio e fim da raiz da centopeia concluidas.");
        }

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Capturar Evidencias Visuais", false, 30)]
        public static void CaptureVerificationScreenshots()
        {
            if (!File.Exists(ScenePath))
            {
                BuildDreamWorldScene();
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(EvidenceDir);

            Camera cam = Camera.main;
            var player = Object.FindFirstObjectByType<DreamWorldPlayerController>();
            var presenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            if (cam == null || player == null || presenter == null)
            {
                Debug.LogError("[DreamWorldSceneBuilder] Componentes obrigatorios ausentes para captura.");
                return;
            }

            ParticleSystem spores = FindChildParticleSystem(cam.transform, "Camera_BioluminescentSpores");
            ParticleSystem wind = FindChildParticleSystem(cam.transform, "Camera_WindRibbons");

            // 1. Opening clearing with Yuna + human-scale sleeping Nanda with folded wings
            var simOpening = new DreamWorldSimulation(false, false);
            player.UpdatePlayer(simOpening, 0f);
            cam.transform.SetPositionAndRotation(new Vector3(1.1f, 1.55f, -9.6f), Quaternion.Euler(4f, 1.5f, 0f));
            presenter.UpdateWorld(simOpening);
            SimulateParticlesForShot(spores, 4.0f);
            if (wind != null) { wind.Clear(); }
            CaptureShot(cam, "01_clearing_opening.png");

            // 2. Section 1: Real gameplay grab + rest + climb + jump exit on the first grass stalk
            var simGrass = new DreamWorldSimulation(false, true);
            CaptureClimbGrabSequence(cam, player, presenter, spores, simGrass, maxGrabSteps: 360);

            // 3. Section 3: Flying transport beetles with translucent wings + Yuna standing flush on shell
            player.SetPreviewPose(DreamWorldPhase.Grounded);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(14094f, 590f, -0.18f);
            cam.transform.SetPositionAndRotation(new Vector3(143.4f, 1.25f, -12.2f), Quaternion.Euler(3f, 2f, 0f));
            presenter.UpdateWorld(simGrass);
            SimulateParticlesForShot(spores, 3.0f);
            CaptureShot(cam, "03_beetles_drift.png");

            // 4. Section 4: Friendly bees with unmistakable cotton swab + wings + Yuna standing flush on fuzzy back
            DreamWorldBeeSpec firstBee = simGrass.Layout.Bees[0];
            float beeTopY = firstBee.TopAt(simGrass.Time);
            player.SetPreviewPose(DreamWorldPhase.Grounded);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(firstBee.X, beeTopY, -0.18f);
            cam.transform.SetPositionAndRotation(
                new Vector3(DreamWorldCoordinates.ToWorldX(firstBee.X) + 2.4f, DreamWorldCoordinates.ToWorldY(beeTopY) + 1.1f, -11.4f),
                Quaternion.Euler(3f, 2f, 0f));
            presenter.UpdateWorld(simGrass);
            SimulateParticlesForShot(spores, 3.0f);
            CaptureShot(cam, "04_friendly_bees.png");

            // 5. Section 5: Delicate silk webs + glowing-eyed spiders + Yuna climbing
            player.SetPreviewPose(DreamWorldPhase.Climbing);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(26390f, 355f, -0.45f);
            cam.transform.SetPositionAndRotation(new Vector3(267.4f, 2.5f, -12.0f), Quaternion.Euler(3f, 2f, 0f));
            presenter.UpdateWorld(simGrass);
            SimulateParticlesForShot(spores, 3.0f);
            CaptureShot(cam, "05_spider_webs.png");

            // 6. Section 6: Leaf Glider corridor with continuous thorny branches + wind ribbons + Yuna holding leaf
            player.SetPreviewPose(DreamWorldPhase.Gliding);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(29320f, 385f, -0.18f);
            cam.transform.SetPositionAndRotation(new Vector3(297.2f, 2.4f, -13.5f), Quaternion.Euler(3f, 3f, 0f));
            presenter.UpdateWorld(simGrass);
            SimulateParticlesForShot(spores, 3.0f);
            if (wind != null)
            {
                ParticleSystem.EmissionModule em = wind.emission;
                em.enabled = true;
                SimulateParticlesForShot(wind, 2.5f);
            }

            CaptureShot(cam, "06_leaf_glider_thorns.png");
            Debug.Log("[DreamWorldSceneBuilder] 6 evidencias visuais v2 salvas em " + EvidenceDir);
        }

        private static ParticleSystem FindChildParticleSystem(Transform parent, string childName)
        {
            if (parent == null)
            {
                return null;
            }

            Transform child = parent.Find(childName);
            if (child == null)
            {
                return null;
            }

            return child.TryGetComponent(out ParticleSystem ps) ? ps : null;
        }

        private static void CaptureClimbGrabSequence(
            Camera cam,
            DreamWorldPlayerController player,
            DreamWorldWorldPresenter presenter,
            ParticleSystem spores,
            DreamWorldSimulation simGrass,
            int maxGrabSteps)
        {
            const float dt = 1f / 60f;
            bool capturedGrab = false;
            for (int step = 0; step < maxGrabSteps; step++)
            {
                bool jumpNow = simGrass.Phase == DreamWorldPhase.Grounded && simGrass.X >= 360f;
                simGrass.Step(new DreamWorldInput(1f, 0f, jumpNow), dt);
                presenter.UpdateWorld(simGrass);
                player.UpdatePlayer(simGrass, dt, presenter);
                if (simGrass.Phase == DreamWorldPhase.Climbing)
                {
                    capturedGrab = true;
                    cam.transform.SetPositionAndRotation(
                        new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                        Quaternion.Euler(3.2f, 2.0f, 0f));
                    SimulateParticlesForShot(spores, 1.0f);
                    CaptureShot(cam, "climb_01_grab.png");
                    break;
                }
            }

            if (!capturedGrab)
            {
                string error =
                    $"[DreamWorldSceneBuilder] Auditoria de escalada falhou: nenhuma pegada (Climbing) ocorreu em {maxGrabSteps} passos (phase={simGrass.Phase}, x={simGrass.X:F1}, y={simGrass.Y:F1}). Capturas subsequentes abortadas.";
                Debug.LogError(error);
                throw new System.InvalidOperationException(error);
            }

            // Settle into rest pose on the stalk
            for (int step = 0; step < 30; step++)
            {
                simGrass.Step(DreamWorldInput.None, dt);
                presenter.UpdateWorld(simGrass);
                player.UpdatePlayer(simGrass, dt, presenter);
            }

            cam.transform.SetPositionAndRotation(
                new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f),
                Quaternion.Euler(3.2f, 2.0f, 0f));
            SimulateParticlesForShot(spores, 2.0f);
            CaptureShot(cam, "02_grass_stalks.png");

            // Climb up sequence frame (stays on the curved mid-upper body of the stalk)
            for (int step = 0; step < 14; step++)
            {
                simGrass.Step(new DreamWorldInput(0f, 1f, false), dt);
                presenter.UpdateWorld(simGrass);
                player.UpdatePlayer(simGrass, dt, presenter);
            }

            cam.transform.position = new Vector3(player.transform.position.x + 2.8f, player.transform.position.y + 1.2f, -12.0f);
            CaptureShot(cam, "climb_03_up.png");

            // Jump exit frame (first free airborne frames)
            simGrass.Step(new DreamWorldInput(1f, 0f, true), dt);
            presenter.UpdateWorld(simGrass);
            player.UpdatePlayer(simGrass, dt, presenter);
            for (int step = 0; step < 5; step++)
            {
                simGrass.Step(new DreamWorldInput(1f, 0f, false), dt);
                presenter.UpdateWorld(simGrass);
                player.UpdatePlayer(simGrass, dt, presenter);
            }

            cam.transform.position = new Vector3(player.transform.position.x + 2.6f, player.transform.position.y + 1.4f, -11.5f);
            CaptureShot(cam, "climb_04_jump_exit.png");
        }

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Capturar Folha e Queda", false, 31)]
        public static void CaptureVegetationReview()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                Directory.CreateDirectory(EvidenceDir);

                Camera cam = Camera.main;
                var player = Object.FindFirstObjectByType<DreamWorldPlayerController>();
                var presenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
                var sim = new DreamWorldSimulation(skipOpening: true);
                player.UpdatePlayer(sim, 0f);

                DreamWorldPlatformSpec leaf = sim.Layout.Platforms[1];
                CaptureVegetationPose(cam, player, presenter, sim, leaf.Left + leaf.Width * 0.5f, leaf.Top,
                    DreamWorldPhase.Grounded, "07_leaf_stem_review.png");
                CaptureVegetationPose(cam, player, presenter, sim, 590f, DreamWorldConfig.FallLimit - 10f,
                    DreamWorldPhase.Airborne, "08_grass_fall_review.png");
                Debug.Log("[DreamWorldSceneBuilder] Capturas de folha e queda salvas em " + EvidenceDir);
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static void CaptureVegetationPose(
            Camera cam,
            DreamWorldPlayerController player,
            DreamWorldWorldPresenter presenter,
            DreamWorldSimulation sim,
            float x,
            float y,
            DreamWorldPhase phase,
            string fileName)
        {
            player.SetPreviewPose(phase);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(x, y, -0.18f);
            cam.transform.SetPositionAndRotation(
                player.transform.position + new Vector3(1.7f, 1.25f, -11.4f),
                Quaternion.Euler(3.2f, 2f, 0f));
            presenter.UpdateWorld(sim);
            CaptureShot(cam, fileName);
        }

        private static void SimulateParticlesForShot(ParticleSystem ps, float seconds)
        {
            if (ps == null)
            {
                return;
            }

            ps.Clear(true);
            ps.Simulate(seconds, true, true);
        }

        private static void CaptureShot(Camera cam, string fileName)
        {
            CaptureShotSized(cam, fileName, 1280, 720);
        }

        private static void CaptureShotSized(Camera cam, string fileName, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(rt);

            string fullPath = Path.Combine(EvidenceDir, fileName);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void EnsureTextureImporters()
        {
            string[] alphaTextures =
            {
                TexturesDir + "/T_DreamMoon_Painted.png",
                TexturesDir + "/T_DreamMoonHalo.png",
                TexturesDir + "/T_DreamCloud.png",
                TexturesDir + "/T_DreamAbyssFog.png",
                TexturesDir + "/T_DreamSpore_Soft.png",
                TexturesDir + "/T_DreamContactShadow.png",
                TexturesDir + "/T_DreamWing_Translucent.png",
                TexturesDir + "/T_DreamBeetle_Wings_HQ.png",
                TexturesDir + "/T_DreamBee_Wings_HQ.png",
                TexturesDir + "/T_Dream_beetle_Concept.png",
                TexturesDir + "/T_Dream_bee_Concept.png",
                TexturesDir + "/T_Dream_spider_Concept.png",
                TexturesDir + "/T_DreamWindRibbon.png",
                TexturesDir + "/T_DreamDandelion_Card.png",
                SpritesDir + "/Nanda_Sleeping_HumanScale.png"
            };

            for (int i = 0; i < alphaTextures.Length; i++)
            {
                if (!File.Exists(alphaTextures[i]))
                {
                    continue;
                }

                var importer = AssetImporter.GetAtPath(alphaTextures[i]) as TextureImporter;
                if (importer != null && !importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigureNocturnalAtmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.30f, 0.52f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.24f, 0.38f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.11f, 0.20f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.08f, 0.16f, 0.30f, 1f);
            RenderSettings.fogDensity = 0.011f;
        }

        private static void CreateMoonlightAndFill()
        {
            var moonLightGo = new GameObject("Directional_Moonlight");
            var moonLight = moonLightGo.AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.color = new Color(0.74f, 0.86f, 1.0f, 1f);
            moonLight.intensity = 1.75f;
            moonLight.shadows = LightShadows.Soft;
            moonLightGo.transform.rotation = Quaternion.Euler(32f, -26f, 0f);

            var fillGo = new GameObject("Directional_BiolumFill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.36f, 0.84f, 0.82f, 1f);
            fill.intensity = 0.65f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(-16f, 142f, 0f);
        }

        private static void CreatePostProcessVolume()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostProcessPath);
            }

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }

            bloom.threshold.Override(0.82f);
            bloom.intensity.Override(0.52f);
            bloom.scatter.Override(0.72f);

            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }

            vignette.color.Override(new Color(0.03f, 0.06f, 0.16f, 1f));
            vignette.intensity.Override(0.24f);

            if (!profile.TryGet(out ColorAdjustments colorAdj))
            {
                colorAdj = profile.Add<ColorAdjustments>(true);
            }

            colorAdj.postExposure.Override(0.12f);
            colorAdj.contrast.Override(8f);
            colorAdj.saturation.Override(10f);
            colorAdj.colorFilter.Override(new Color(0.92f, 0.96f, 1.0f, 1f));

            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("DreamWorld_PostProcessVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        private static Camera CreateMainCamera(out DreamWorldCameraController camCtrl)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.09f, 0.20f, 1f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 180f;

            var urpData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = true;

            camGo.AddComponent<AudioListener>();
            camCtrl = camGo.AddComponent<DreamWorldCameraController>();
            camCtrl.Configure(cam);
            return cam;
        }

        private static Transform CreateStarrySkyBackdrop(Dictionary<string, Material> matCache)
        {
            // Colossal nocturnal macro forest backdrop (canonical forest-blue-v1.png)
            var root = new GameObject("DreamWorld_MacroForestBackdrop").transform;
            Material forestMat = CreateUnlitQuadMaterial(matCache, "M_DreamForestBackdrop", "T_DreamForest_Backdrop.png", new Color(0.92f, 0.96f, 1f, 1f), false, false);
            CreateNoShadowQuad("ForestBackdropQuad", root, Vector3.zero, new Vector3(140f, 60f, 1f), forestMat);
            return root;
        }

        private static Transform CreatePaintedMoonAndHalo(Dictionary<string, Material> matCache)
        {
            // Subtle moonlit mist halo complementing the moon already painted in the colossal forest backdrop
            var root = new GameObject("DreamWorld_MoonHaloAccent").transform;
            Material haloMat = CreateUnlitQuadMaterial(matCache, "M_DreamMoonHalo_Soft", "T_DreamMoonHalo.png", new Color(0.65f, 0.85f, 1f, 0.35f), true, true);
            CreateNoShadowQuad("MoonHalo_Additive", root, new Vector3(4.2f, 1.8f, 0.8f), new Vector3(18f, 18f, 1f), haloMat);
            return root;
        }

        private static Transform CreateNocturnalClouds(Dictionary<string, Material> matCache)
        {
            var root = new GameObject("DreamWorld_NocturnalClouds").transform;
            Material cloudMat = CreateUnlitQuadMaterial(matCache, "M_DreamCloud_Soft", "T_DreamCloud.png", new Color(0.75f, 0.88f, 1f, 0.58f), true, false);

            CreateNoShadowQuad("Cloud_L", root, new Vector3(-11f, 2.2f, 0f), new Vector3(19f, 7.5f, 1f), cloudMat);
            CreateNoShadowQuad("Cloud_C", root, new Vector3(4.5f, 0.8f, -1.2f), new Vector3(22f, 8.2f, 1f), cloudMat);
            CreateNoShadowQuad("Cloud_R", root, new Vector3(19f, 3.0f, 0.5f), new Vector3(20f, 7.2f, 1f), cloudMat);
            return root;
        }

        private static Transform CreateAbyssHeightFog(Dictionary<string, Material> matCache)
        {
            var root = new GameObject("DreamWorld_AbyssHeightFog").transform;
            Material fogNearMat = CreateUnlitQuadMaterial(matCache, "M_DreamAbyssFog_Near", "T_DreamAbyssFog.png", new Color(0.78f, 0.90f, 1f, 0.82f), true, false);
            Material fogFarMat = CreateUnlitQuadMaterial(matCache, "M_DreamAbyssFog_Far", "T_DreamAbyssFog.png", new Color(0.65f, 0.82f, 1f, 0.92f), true, false);

            CreateNoShadowQuad("AbyssFog_Near", root, new Vector3(0f, -1.2f, 0f), new Vector3(52f, 9.5f, 1f), fogNearMat);
            CreateNoShadowQuad("AbyssFog_Far", root, new Vector3(0f, -0.4f, 8f), new Vector3(68f, 12.5f, 1f), fogFarMat);
            return root;
        }

        private static void CreateCameraAttachedSpores(Transform camTransform, Dictionary<string, Material> matCache)
        {
            var go = new GameObject("Camera_BioluminescentSpores");
            go.transform.SetParent(camTransform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 10.5f);

            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 7.5f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = new Color(0.62f, 0.95f, 1.0f, 0.82f);
            main.maxParticles = 140;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 20f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 12f, 8f);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = CreateUnlitQuadMaterial(matCache, "M_DreamSpore_Soft", "T_DreamSpore_Soft.png", Color.white, true, true);
        }

        private static ParticleSystem CreateCameraWindRibbons(Transform camTransform, Dictionary<string, Material> matCache)
        {
            var go = new GameObject("Camera_WindRibbons");
            go.transform.SetParent(camTransform, false);
            go.transform.SetLocalPositionAndRotation(new Vector3(9f, 0f, 11.5f), Quaternion.Euler(0f, -90f, 0f));

            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.startLifetime = 1.6f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(12f, 18f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startColor = new Color(0.75f, 0.92f, 1f, 0.42f);
            main.maxParticles = 36;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 14f;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2f, 9f, 4f);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.velocityScale = 0.08f;
            psr.lengthScale = 5.5f;
            psr.sharedMaterial = CreateUnlitQuadMaterial(matCache, "M_DreamWindRibbon", "T_DreamWindRibbon.png", Color.white, true, true);
            return ps;
        }

        private static void BuildPlatformsAndClearing(
            Transform parent,
            DreamWorldLayoutSpec layout,
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache,
            List<DreamWorldWorldPresenter.CheckpointGlowBinding> glowBindings)
        {
            var group = new GameObject("Platforms_And_Clearing").transform;
            group.SetParent(parent, false);
            Material dewMat = GetOrCreateEmissiveMaterial(matCache, "M_DreamDewdrop", new Color(0.60f, 0.95f, 1f, 1f), new Color(0.45f, 0.92f, 1f, 1f) * 2.2f);

            for (int i = 0; i < layout.Platforms.Count; i++)
            {
                DreamWorldPlatformSpec p = layout.Platforms[i];
                float centerX = DreamWorldCoordinates.ToWorldX(p.Left + (p.Width * 0.5f));
                float topY = DreamWorldCoordinates.ToWorldY(p.Top);
                float widthM = DreamWorldCoordinates.ToWorldLength(p.Width);

                if (p.Kind == DreamWorldPlatformKind.TakeoffBranch)
                {
                    BuildTakeoffTree(group, p);
                }
                else if (p.Kind == DreamWorldPlatformKind.MudGround)
                {
                    // Built with hand-painted mud terrain, boulders and mud pools in BuildCockroachMudEscape.
                }
                else
                {
                    GameObject go = InstantiateHunyuanAsset("dw_rest_leaf_hq", p.Id, group, meshCache, matCache);
                    if (p.Kind == DreamWorldPlatformKind.Ground)
                    {
                        // The leaf blade meets the gameplay support at the opening handoff.
                        go.transform.position = new Vector3(centerX, topY - 0.516f, 0f);
                        go.transform.localScale = new Vector3(widthM / 0.956f, 1.4f, 4.2f);
                    }
                    else
                    {
                        // Register the leaf blade to the landing plane independently of its long stem.
                        go.transform.position = new Vector3(centerX, topY - 0.98f, 0f);
                        go.transform.localScale = new Vector3(widthM * 1.15f, 2.55f, 2.6f);
                    }
                }

                if (p.CheckpointIndex >= 0)
                {
                    float dewX = p.Kind == DreamWorldPlatformKind.MudGround
                        ? DreamWorldCoordinates.ToWorldX(p.Left + 138f)
                        : centerX;
                    var dew = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    dew.name = "CheckpointDew_" + p.CheckpointIndex;
                    dew.transform.SetParent(group, false);
                    dew.transform.position = new Vector3(dewX, topY + 0.18f, -0.35f);
                    dew.transform.localScale = new Vector3(0.22f, 0.28f, 0.22f);
                    Object.DestroyImmediate(dew.GetComponent<Collider>());
                    dew.GetComponent<Renderer>().sharedMaterial = dewMat;

                    var lightGo = new GameObject("CheckpointGlow_" + p.CheckpointIndex);
                    lightGo.transform.SetParent(dew.transform, false);
                    lightGo.transform.localPosition = new Vector3(0f, 0.4f, -0.4f);
                    var light = lightGo.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(0.45f, 0.92f, 1.0f, 1f);
                    light.range = 6.8f;
                    light.intensity = 0.9f;
                    glowBindings.Add(new DreamWorldWorldPresenter.CheckpointGlowBinding
                    {
                        CheckpointIndex = p.CheckpointIndex,
                        GlowLight = light
                    });
                }
            }
        }

        private static void AddThickLayeredLeafStems(
            Transform parent,
            float centerX,
            float topY,
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache)
        {
            Mesh stalkMesh = LoadHunyuanMesh("dw_grass_stalk", meshCache);
            Material mossyLeafMat = LoadOrCreatePainterlyHunyuanMaterial("dw_rest_leaf_hq", matCache);
            if (stalkMesh == null || mossyLeafMat == null)
            {
                return;
            }

            var stemGroup = new GameObject("Clearing_LayeredStems").transform;
            stemGroup.SetParent(parent, false);
            stemGroup.position = new Vector3(centerX, topY - 0.16f, 0.18f);

            // dw_grass_stalk.obj possui topo em local Y = +1.0 e base em Y = -2.2.
            // Mantemos localPosition.y + scale.y <= -0.14 para que nenhuma haste atravesse
            // a superficie da folha inicial ou crie artefatos laterais fora do tronco.
            (Vector3 pos, Vector3 rot, Vector3 scale)[] layers =
            {
                (new Vector3(-0.14f, -3.16f, 0.08f), new Vector3(0f, 22f, -2f), new Vector3(3.2f, 3.0f, 2.8f)),
                (new Vector3(0.18f, -3.18f, 0.18f), new Vector3(0f, 148f, 2f), new Vector3(2.9f, 3.0f, 2.6f)),
                (new Vector3(0.02f, -3.22f, 0.28f), new Vector3(0f, 84f, 0f), new Vector3(2.6f, 3.0f, 2.4f)),
            };

            for (int i = 0; i < layers.Length; i++)
            {
                var layerGo = new GameObject("StemLayer_" + i);
                layerGo.transform.SetParent(stemGroup, false);
                layerGo.transform.SetLocalPositionAndRotation(layers[i].pos, Quaternion.Euler(layers[i].rot));
                layerGo.transform.localScale = layers[i].scale;
                layerGo.AddComponent<MeshFilter>().sharedMesh = stalkMesh;
                layerGo.AddComponent<MeshRenderer>().sharedMaterial = mossyLeafMat;
            }
        }

        private static void BuildTakeoffTree(Transform parent, DreamWorldPlatformSpec platform)
        {
            Sprite elbowSprite = Resources.Load<Sprite>("DreamWorldCentipede/RootElbow");
            if (elbowSprite == null)
            {
                throw new System.InvalidOperationException(
                    "[DreamWorldSceneBuilder] Pintura continua do galho e tronco nao foi encontrada.");
            }

            Transform tree = new GameObject(platform.Id + "_AncientTree").transform;
            tree.SetParent(parent, false);

            float supportTop = DreamWorldCoordinates.ToWorldY(platform.Top);
            float supportLeft = DreamWorldCoordinates.ToWorldX(platform.Left);
            // After mirroring, the level painted surface spans x=38..283 in RootElbow.png.
            const float supportStartFromSpriteLeftPixels = 38f;
            const float paintedSupportWidthPixels = 245f;
            float supportWidth = DreamWorldCoordinates.ToWorldLength(platform.Width);
            float visualWidth = supportWidth * elbowSprite.rect.width / paintedSupportWidthPixels;
            float scale = visualWidth / elbowSprite.bounds.size.x;
            float visualLeft = supportLeft
                - visualWidth * supportStartFromSpriteLeftPixels / elbowSprite.rect.width;
            const float supportRowFromTextureTop = 20f;
            float supportOffset = (elbowSprite.bounds.extents.y
                - supportRowFromTextureTop / elbowSprite.pixelsPerUnit) * scale;
            SpriteRenderer spriteRenderer = CreateTreeSprite(tree, "Continuous Tree Bough",
                elbowSprite,
                new Vector3(visualLeft + visualWidth * 0.5f,
                    supportTop - supportOffset, 0.15f),
                new Vector3(scale, scale, 1f),
                Color.white, 0);
            spriteRenderer.flipX = true;
        }

        private static void EnsureTakeoffTreeVisual()
        {
            GameObject platformGroup = GameObject.Find("DreamWorld_Environment/Platforms_And_Clearing");
            if (platformGroup == null)
            {
                throw new System.InvalidOperationException(
                    "[DreamWorldSceneBuilder] Grupo de plataformas ausente ao atualizar o galho seguro.");
            }

            var simulation = new DreamWorldSimulation(easyMode: true);
            DreamWorldPlatformSpec platform = simulation.Layout.FindCheckpoint(DreamWorldConfig.GlideCheckpointIndex);
            Transform tree = platformGroup.transform.Find(platform.Id + "_AncientTree");
            Transform oldBranch = platformGroup.transform.Find(platform.Id);
            if (tree != null)
            {
                Object.DestroyImmediate(tree.gameObject);
            }
            else if (oldBranch == null)
            {
                throw new System.InvalidOperationException(
                    "[DreamWorldSceneBuilder] Apoio rest-4 ausente; nao e seguro substituir a cena parcialmente.");
            }

            if (oldBranch != null)
            {
                Object.DestroyImmediate(oldBranch.gameObject);
            }

            BuildTakeoffTree(platformGroup.transform, platform);
        }

        private static SpriteRenderer CreateTreeSprite(Transform parent, string name, Sprite sprite,
            Vector3 position, Vector3 scale, Color color, int sortingOrder)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.SetPositionAndRotation(position, Quaternion.identity);
            gameObject.transform.localScale = scale;

            SpriteRenderer spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = sortingOrder;
            return spriteRenderer;
        }

        private static void BuildClimbersAndWebs(
            Transform parent,
            DreamWorldLayoutSpec layout,
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache,
            List<DreamWorldWorldPresenter.ClimberBinding> bindings)
        {
            var group = new GameObject("Grass_And_Webs").transform;
            group.SetParent(parent, false);
            Material silkMat = CreateUnlitColorMaterial(matCache, "M_DreamWebSilk_Delicate", new Color(0.84f, 0.95f, 1f, 0.72f), true);
            Material dewMat = GetOrCreateEmissiveMaterial(matCache, "M_DreamDewdrop", new Color(0.60f, 0.95f, 1f, 1f), new Color(0.45f, 0.92f, 1f, 1f) * 2.2f);

            for (int i = 0; i < layout.Climbers.Count; i++)
            {
                DreamWorldClimberSpec c = layout.Climbers[i];
                float worldX = DreamWorldCoordinates.ToWorldX(c.BaseX);
                float bottomY = DreamWorldCoordinates.ToWorldY(c.Bottom);
                float heightM = DreamWorldCoordinates.ToWorldLength(c.Bottom - c.Top);

                var pivot = new GameObject(c.Id);
                pivot.transform.SetParent(group, false);
                pivot.transform.position = new Vector3(worldX, bottomY, 0f);

                if (c.Kind == DreamWorldClimberKind.Grass)
                {
                    GameObject stalk = InstantiateHunyuanAsset("dw_grass_stalk", c.Id + "_Mesh", pivot.transform, meshCache, matCache);
                    float widthVar = 0.86f + ((i * 29 % 10) * 0.028f);
                    float heightVar = 1.02f + ((i * 17 % 7) * 0.03f);
                    stalk.transform.localScale = new Vector3(heightM * 0.43f * widthVar, heightM * heightVar, heightM * 0.43f * widthVar);
                    stalk.transform.localRotation = Quaternion.Euler(0f, (i * 53f) % 360f, 0f);
                }
                else
                {
                    // Delicate shimmering silk strand (0.018m radius) + dewdrop beads + upper anchor lines
                    var strand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    strand.name = c.Id + "_Silk";
                    strand.transform.SetParent(pivot.transform, false);
                    strand.transform.localPosition = new Vector3(0f, heightM * 0.5f, 0f);
                    strand.transform.localScale = new Vector3(0.018f, heightM * 0.5f, 0.018f);
                    Object.DestroyImmediate(strand.GetComponent<Collider>());
                    Renderer sr = strand.GetComponent<Renderer>();
                    sr.sharedMaterial = silkMat;
                    sr.shadowCastingMode = ShadowCastingMode.Off;

                    // Subtle diagonal anchor strands near top
                    for (int a = -1; a <= 1; a += 2)
                    {
                        var anchor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        anchor.name = c.Id + "_Anchor_" + (a < 0 ? "L" : "R");
                        anchor.transform.SetParent(pivot.transform, false);
                        anchor.transform.SetLocalPositionAndRotation(
                            new Vector3(a * 0.9f, heightM * 0.62f, 0.05f),
                            Quaternion.Euler(0f, 0f, a * -28f));
                        anchor.transform.localScale = new Vector3(0.011f, 1.8f, 0.011f);
                        Object.DestroyImmediate(anchor.GetComponent<Collider>());
                        Renderer ar = anchor.GetComponent<Renderer>();
                        ar.sharedMaterial = silkMat;
                        ar.shadowCastingMode = ShadowCastingMode.Off;
                    }

                    // Tiny glistening dewdrop beads along the silk thread
                    for (int d = 0; d < 3; d++)
                    {
                        var bead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        bead.name = c.Id + "_Dew_" + d;
                        bead.transform.SetParent(pivot.transform, false);
                        bead.transform.localPosition = new Vector3(0f, heightM * (0.34f + (d * 0.14f)), 0f);
                        bead.transform.localScale = Vector3.one * 0.055f;
                        Object.DestroyImmediate(bead.GetComponent<Collider>());
                        bead.GetComponent<Renderer>().sharedMaterial = dewMat;
                    }
                }

                bindings.Add(new DreamWorldWorldPresenter.ClimberBinding
                {
                    ClimberIndex = i,
                    Root = pivot.transform,
                    BaseWorldX = worldX,
                    BaseWorldY = bottomY
                });
            }
        }

        private static void BuildBeetles(
            Transform parent,
            DreamWorldLayoutSpec layout,
            Dictionary<string, Material> matCache,
            List<DreamWorldWorldPresenter.BeetleBinding> bindings)
        {
            var group = new GameObject("Transport_Beetles").transform;
            group.SetParent(parent, false);
            Material illustration = CreateUnlitQuadMaterial(matCache, "M_Dream_beetle_Concept", "T_Dream_beetle_Concept.png",
                new Color(0.88f, 0.93f, 1f), true, false);
            Material wingMat = CreateUnlitQuadMaterial(matCache, "M_DreamBeetle_Wings_HQ", "T_DreamBeetle_Wings_HQ.png", new Color(0.95f, 0.98f, 1f, 0.92f), true, false);

            for (int i = 0; i < layout.Beetles.Count; i++)
            {
                DreamWorldBeetleSpec b = layout.Beetles[i];
                var go = new GameObject(b.Id);
                go.transform.SetParent(group, false);
                go.transform.position = DreamWorldCoordinates.ToWorldPoint(b.StartX, b.StartY, 0f);
                CreateCreatureIllustration(go.transform, illustration, new Vector3(0.40f, 1.44f, 0f), 2.85f, 484f / 768f);

                Transform wingL = CreateWingPivot("Wing_L", go.transform, new Vector3(-0.08f, 0.96f, 0.14f), new Vector3(1.52f, 1.16f, 1f), wingMat);
                Transform wingR = CreateWingPivot("Wing_R", go.transform, new Vector3(0.08f, 1.06f, 0.28f), new Vector3(1.42f, 1.08f, 1f), wingMat);

                bindings.Add(new DreamWorldWorldPresenter.BeetleBinding
                {
                    BeetleIndex = i,
                    Root = go.transform,
                    WingLeft = wingL,
                    WingRight = wingR
                });
            }
        }

        private static void BuildBees(
            Transform parent,
            DreamWorldLayoutSpec layout,
            Dictionary<string, Material> matCache,
            List<DreamWorldWorldPresenter.BeeBinding> bindings)
        {
            var group = new GameObject("Friendly_Bees").transform;
            group.SetParent(parent, false);
            Material illustration = CreateUnlitQuadMaterial(matCache, "M_Dream_bee_Concept", "T_Dream_bee_Concept.png",
                new Color(0.88f, 0.93f, 1f), true, false);
            Material wingMat = CreateUnlitQuadMaterial(matCache, "M_DreamBee_Wings_HQ", "T_DreamBee_Wings_HQ.png", new Color(0.96f, 0.98f, 1f, 0.92f), true, false);

            for (int i = 0; i < layout.Bees.Count; i++)
            {
                DreamWorldBeeSpec b = layout.Bees[i];
                var go = new GameObject(b.Id);
                go.transform.SetParent(group, false);
                go.transform.position = DreamWorldCoordinates.ToWorldPoint(b.X, b.BaseY, 0f);
                CreateCreatureIllustration(go.transform, illustration, new Vector3(0.45f, 1.27f, 0f), 2.65f, 471f / 768f);

                // Asas ancoradas no torax/dorso superior da abelha (entre a faixa marrom central e o ombro atras da cabeca),
                // nunca no abdomen/ferrao.
                Transform wingL = CreateWingPivot("BeeWing_L", go.transform, new Vector3(0.46f, 1.00f, 0.14f), new Vector3(0.84f, 0.78f, 1f), wingMat);
                Transform wingR = CreateWingPivot("BeeWing_R", go.transform, new Vector3(0.58f, 1.02f, 0.24f), new Vector3(0.76f, 0.70f, 1f), wingMat);

                bindings.Add(new DreamWorldWorldPresenter.BeeBinding
                {
                    BeeIndex = i,
                    Root = go.transform,
                    WingLeft = wingL,
                    WingRight = wingR
                });
            }
        }

        private static void CreateCreatureIllustration(Transform parent, Material material, Vector3 topCenter, float width, float aspect)
        {
            float height = width * aspect;
            Vector3 center = topCenter - Vector3.up * (height * 0.5f);
            CreateNoShadowQuad("Painted_Illustration", parent, center, new Vector3(width, height, 1f), material);
        }

        private static Transform CreateWingPivot(string name, Transform parent, Vector3 localPos, Vector3 quadScale, Material wingMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPos;
            CreateNoShadowQuad(name + "_Quad", pivot, new Vector3(0f, quadScale.y * 0.45f, 0f), quadScale, wingMat);
            return pivot;
        }

        private static void BuildSpiders(
            Transform parent,
            DreamWorldLayoutSpec layout,
            Dictionary<string, Material> matCache,
            List<DreamWorldWorldPresenter.SpiderBinding> bindings)
        {
            var group = new GameObject("Web_Spiders").transform;
            group.SetParent(parent, false);
            Material illustration = CreateUnlitQuadMaterial(matCache, "M_Dream_spider_Concept", "T_Dream_spider_Concept.png",
                new Color(0.88f, 0.93f, 1f), true, false);

            for (int i = 0; i < layout.Spiders.Count; i++)
            {
                DreamWorldSpiderSpec s = layout.Spiders[i];
                DreamWorldClimberSpec web = layout.Climbers[s.ClimberIndex];
                var go = new GameObject(s.Id);
                go.transform.SetParent(group, false);
                go.transform.position = DreamWorldCoordinates.ToWorldPoint(web.BaseX, 320f, -0.12f);
                CreateCreatureIllustration(go.transform, illustration, Vector3.up * (1.85f * 465f / 768f * 0.5f), 1.85f, 465f / 768f);

                bindings.Add(new DreamWorldWorldPresenter.SpiderBinding
                {
                    SpiderIndex = i,
                    Root = go.transform
                });
            }
        }

        private static DreamWorldCockroachEscapePresenter BuildCockroachMudEscape(
            Transform parent,
            DreamWorldLayoutSpec layout,
            Dictionary<string, Material> matCache,
            Transform skyRoot,
            Transform moonRoot,
            Transform cloudRoot,
            Transform fogRoot)
        {
            var group = new GameObject("Cockroach_Mud_Escape").transform;
            group.SetParent(parent, false);
            var presenter = group.gameObject.AddComponent<DreamWorldCockroachEscapePresenter>();

            float startScriptX = DreamWorldConfig.MudEscapeStartX - 240f;
            float endScriptX = DreamWorldConfig.MudEscapeFinishX + 460f;
            float baseFloorWorldY = DreamWorldCoordinates.ToWorldY(DreamWorldConfig.MudEscapeGroundTop);

            // 1. TRUE 3D SCULPTED NATURAL CLAY-MUD TERRAIN MESH (240x12 with rock relief mounds, 3 hills & 4 carved mud basins)
            EnsureNormalMapImporter("T_dw_mud_clay_Normal.png");
            EnsureNormalMapImporter("T_dw_rotting_bark_Normal.png");
            EnsureNormalMapImporter("T_dw_mud_boulder_Normal.png");

            Material mudGroundMat = CreateTexturedLitMaterial(
                matCache,
                "M_DreamMudGround",
                "T_dw_mud_clay_Albedo.png",
                new Color(0.95f, 0.84f, 0.78f, 1f),
                new Vector2(1f, 1f),
                smoothness: 0.64f,
                normalMapFileName: "T_dw_mud_clay_Normal.png",
                bumpScale: 1.35f);

            Mesh terrainMesh = DreamWorldNightmare3DMeshFactory.CreateNaturalMudTerrainMesh(layout, startScriptX, endScriptX);
            var terrainGo = new GameObject("Sculpted_3D_MudTerrain");
            terrainGo.transform.SetParent(group, false);
            terrainGo.AddComponent<MeshFilter>().sharedMesh = terrainMesh;
            var terrainRend = terrainGo.AddComponent<MeshRenderer>();
            terrainRend.sharedMaterial = mudGroundMat;
            terrainRend.receiveShadows = true;

            // 2. TRUE 3D SCULPTED ROTTING DEAD TREES & HALF-SUNK MUD DEBRIS (ZERO PRIMITIVE CYLINDERS!)
            Material deadWoodMat = CreateTexturedLitMaterial(
                matCache,
                "M_DreamDeadWood",
                "T_dw_rotting_bark_Albedo.png",
                new Color(0.76f, 0.64f, 0.56f, 1f),
                new Vector2(1f, 1f),
                smoothness: 0.24f,
                normalMapFileName: "T_dw_rotting_bark_Normal.png",
                bumpScale: 1.55f);
            Material deepWoodMat = CreateTexturedLitMaterial(
                matCache,
                "M_DreamDeepDeadWood",
                "T_dw_rotting_bark_Albedo.png",
                new Color(0.42f, 0.34f, 0.32f, 1f),
                new Vector2(1f, 1f),
                smoothness: 0.16f,
                normalMapFileName: "T_dw_rotting_bark_Normal.png",
                bumpScale: 1.35f);
            Material darkMossMat = CreateTexturedLitMaterial(
                matCache,
                "M_DreamNearBlackMoss",
                "T_dw_mud_boulder_Albedo.png",
                new Color(0.22f, 0.24f, 0.18f, 1f),
                new Vector2(1.6f, 1.6f),
                smoothness: 0.18f,
                normalMapFileName: "T_dw_mud_boulder_Normal.png",
                bumpScale: 1.1f);
            Material mudClumpMat = CreateTexturedLitMaterial(
                matCache,
                "M_DreamMudClump",
                "T_dw_mud_clay_Albedo.png",
                new Color(0.68f, 0.52f, 0.44f, 1f),
                new Vector2(1.2f, 1.2f),
                smoothness: 0.72f,
                normalMapFileName: "T_dw_mud_clay_Normal.png",
                bumpScale: 1.25f);

            Mesh[] rottingTrees =
            {
                DreamWorldNightmare3DMeshFactory.CreateSculptedRottingTreeMesh(0),
                DreamWorldNightmare3DMeshFactory.CreateSculptedRottingTreeMesh(1),
                DreamWorldNightmare3DMeshFactory.CreateSculptedRottingTreeMesh(2)
            };
            Mesh[] fallenLogs =
            {
                DreamWorldNightmare3DMeshFactory.CreateSculptedFallenLogMesh(0),
                DreamWorldNightmare3DMeshFactory.CreateSculptedFallenLogMesh(1)
            };
            Mesh[] sculptedRocks =
            {
                DreamWorldNightmare3DMeshFactory.CreateSculptedBoulderMesh(0),
                DreamWorldNightmare3DMeshFactory.CreateSculptedBoulderMesh(1),
                DreamWorldNightmare3DMeshFactory.CreateSculptedBoulderMesh(2)
            };
            Mesh hollowStumpMesh = DreamWorldNightmare3DMeshFactory.CreateSculptedHollowStumpMesh();
            Mesh[] organicPuddles =
            {
                DreamWorldNightmare3DMeshFactory.CreateOrganicMudPuddleMesh(0),
                DreamWorldNightmare3DMeshFactory.CreateOrganicMudPuddleMesh(1),
                DreamWorldNightmare3DMeshFactory.CreateOrganicMudPuddleMesh(2),
                DreamWorldNightmare3DMeshFactory.CreateOrganicMudPuddleMesh(3)
            };

            // Muddy ground debris: half-sunk rotting logs & clay clumps (never blocking the front view of any mud puddle!)
            var debrisRoot = new GameObject("MudTerrain_3D_Debris").transform;
            debrisRoot.SetParent(group, false);
            for (int i = 0; i < 24; i++)
            {
                float dx = DreamWorldConfig.MudEscapeStartX + 90f + (i * 235f);
                bool nearMudPool = false;
                for (int p = 0; p < layout.MudPools.Count; p++)
                {
                    if (dx >= layout.MudPools[p].Left - 60f && dx <= layout.MudPools[p].Right + 60f)
                    {
                        nearMudPool = true;
                        break;
                    }
                }

                float dy = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(dx));
                float wx = DreamWorldCoordinates.ToWorldX(dx);

                // Half-sunk rotting logs & splintered branches sticking out of the clay mud
                if (i % 2 == 0)
                {
                    var sunkLog = new GameObject("HalfSunkLog_" + i);
                    sunkLog.transform.SetParent(debrisRoot, false);
                    float zPos = (!nearMudPool && i % 4 == 0) ? -0.68f : (1.32f + ((i % 3) * 0.35f));
                    sunkLog.transform.position = new Vector3(wx, dy - 0.06f, zPos);
                    sunkLog.transform.rotation = Quaternion.Euler(8f + (i % 11), (i * 37f) % 180f, ((i % 2 == 0) ? 1 : -1) * (6f + (i % 12)));
                    sunkLog.transform.localScale = Vector3.one * (0.52f + ((i % 3) * 0.22f));
                    sunkLog.AddComponent<MeshFilter>().sharedMesh = fallenLogs[i % fallenLogs.Length];
                    sunkLog.AddComponent<MeshRenderer>().sharedMaterial = deadWoodMat;
                }

                // Wet clay mud clumps & small half-buried pebbles along dry muddy banks
                if (!nearMudPool)
                {
                    var clump = new GameObject("MudClump_" + i);
                    clump.transform.SetParent(debrisRoot, false);
                    clump.transform.position = new Vector3(wx + 0.45f, dy - 0.04f, (i % 2 == 0) ? -0.82f : 0.95f);
                    clump.transform.rotation = Quaternion.Euler(0f, i * 41f, 0f);
                    clump.transform.localScale = new Vector3(0.45f + (i % 3) * 0.18f, 0.16f + (i % 2) * 0.08f, 0.38f + (i % 2) * 0.15f);
                    clump.AddComponent<MeshFilter>().sharedMesh = sculptedRocks[i % sculptedRocks.Length];
                    clump.AddComponent<MeshRenderer>().sharedMaterial = mudClumpMat;
                }
            }

            var tremorProps = new List<Transform>();
            var deadForestRoot = new GameObject("DeadForest_3D_Layers").transform;
            deadForestRoot.SetParent(group, false);

            // Layer A (Midground Z = +2.3..+3.6m): sculpted rotting dead trees & fallen rotting logs (tremble on footsteps!)
            for (int i = 0; i < 24; i++)
            {
                float propScriptX = DreamWorldConfig.MudEscapeStartX - 60f + (i * 255f);
                float propY = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(propScriptX));
                float propX = DreamWorldCoordinates.ToWorldX(propScriptX);
                bool fallen = i % 5 == 3;
                float zDepth = fallen ? 1.85f : (2.45f + ((i % 3) * 0.62f));

                var treeGo = new GameObject(fallen ? "FallenRottingLog_" + i : "MidRottingTree_" + i);
                treeGo.transform.SetParent(deadForestRoot, false);
                treeGo.AddComponent<MeshFilter>().sharedMesh = fallen ? fallenLogs[i % fallenLogs.Length] : rottingTrees[i % rottingTrees.Length];
                treeGo.AddComponent<MeshRenderer>().sharedMaterial = deadWoodMat;

                if (fallen)
                {
                    treeGo.transform.position = new Vector3(propX, propY + 0.14f, zDepth);
                    treeGo.transform.rotation = Quaternion.Euler(6f, (i * 23f) % 35f - 17f, ((i % 2 == 0) ? 1f : -1f) * 8f);
                    treeGo.transform.localScale = Vector3.one * (1.55f + ((i % 2) * 0.45f));
                }
                else
                {
                    float h = 6.2f + ((i % 3) * 1.65f);
                    treeGo.transform.position = new Vector3(propX, propY - 0.18f, zDepth);
                    treeGo.transform.rotation = Quaternion.Euler(0f, (i * 53f) % 360f, 0f);
                    treeGo.transform.localScale = new Vector3(h * 0.92f, h, h * 0.92f);
                }

                tremorProps.Add(treeGo.transform);
            }

            // Layer B (Deep Background Z = +6.6..+13.4m): dense towering sculpted dead trees behind the colossal cockroach
            for (int i = 0; i < 42; i++)
            {
                float propScriptX = DreamWorldConfig.MudEscapeStartX - 240f + (i * 158f);
                float propX = DreamWorldCoordinates.ToWorldX(propScriptX);
                float zDepth = 6.8f + ((i % 4) * 2.15f);
                float h = 10.5f + ((i % 5) * 2.6f);

                var deepTree = new GameObject("DeepRottingTree_" + i);
                deepTree.transform.SetParent(deadForestRoot, false);
                deepTree.transform.position = new Vector3(propX, baseFloorWorldY - 0.7f, zDepth);
                deepTree.transform.rotation = Quaternion.Euler(0f, (i * 71f) % 360f, 0f);
                deepTree.transform.localScale = new Vector3(h * 0.85f, h, h * 0.85f);
                deepTree.AddComponent<MeshFilter>().sharedMesh = rottingTrees[i % rottingTrees.Length];
                deepTree.AddComponent<MeshRenderer>().sharedMaterial = deepWoodMat;
            }

            // Layer C (Foreground framing silhouettes Z = -2.45m): rotting fallen roots passing close to camera for 3D parallax
            for (int i = 0; i < 8; i++)
            {
                float propScriptX = DreamWorldConfig.MudEscapeStartX + 160f + (i * 510f);
                float propY = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(propScriptX));
                float propX = DreamWorldCoordinates.ToWorldX(propScriptX);

                var fgLog = new GameObject("ForegroundRottingRoot_" + i);
                fgLog.transform.SetParent(deadForestRoot, false);
                fgLog.transform.position = new Vector3(propX, propY - 0.55f, -2.45f);
                fgLog.transform.rotation = Quaternion.Euler(14f, (i * 31f) % 50f - 25f, 16f);
                fgLog.transform.localScale = Vector3.one * 1.15f;
                fgLog.AddComponent<MeshFilter>().sharedMesh = fallenLogs[i % fallenLogs.Length];
                fgLog.AddComponent<MeshRenderer>().sharedMaterial = deepWoodMat;
            }

            // Layer D (Overhead dead canopy branches Y = baseFloor + 6.2m..8.8m): Yuna plummets THROUGH these gnarled logs from the sky!
            for (int i = 0; i < 12; i++)
            {
                float bx = DreamWorldCoordinates.ToWorldX(DreamWorldConfig.MudEscapeStartX - 80f + (i * 390f));
                var canopyBranch = new GameObject("OverheadCanopyBranch_" + i);
                canopyBranch.transform.SetParent(deadForestRoot, false);
                canopyBranch.transform.position = new Vector3(bx, baseFloorWorldY + 6.6f + ((i % 3) * 1.1f), 1.4f + ((i % 2) * 2.8f));
                canopyBranch.transform.rotation = Quaternion.Euler(0f, (i * 19f) % 30f, ((i % 2 == 0 ? 1 : -1) * 14f));
                canopyBranch.transform.localScale = new Vector3(2.8f, 1.4f, 1.4f);
                canopyBranch.AddComponent<MeshFilter>().sharedMesh = fallenLogs[i % fallenLogs.Length];
                canopyBranch.AddComponent<MeshRenderer>().sharedMaterial = deepWoodMat;
            }

            // 3. TRUE 3D SCULPTED NATURAL ROCKS & ROTTING STUMPS EMBEDDED IN EARTHEN RELIEF MOUNDS
            Material boulderMat = CreateTexturedLitMaterial(
                matCache,
                "M_DreamMudBoulder",
                "T_dw_mud_boulder_Albedo.png",
                new Color(0.76f, 0.80f, 0.86f, 1f),
                new Vector2(1.4f, 1.2f),
                smoothness: 0.30f,
                normalMapFileName: "T_dw_mud_boulder_Normal.png",
                bumpScale: 1.45f);

            for (int i = 0; i < layout.CoverRocks.Count; i++)
            {
                DreamWorldCoverRockSpec rock = layout.CoverRocks[i];
                float rx = DreamWorldCoordinates.ToWorldX(rock.CenterX);
                // Usa o ponto mais baixo do terreno sob a largura da pedra para garantir ZERO flutuacao em declives.
                float groundCenter = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(rock.CenterX));
                float groundLeft = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(rock.Left));
                float groundRight = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(rock.Right));
                float baseGroundY = Mathf.Min(groundCenter, Mathf.Min(groundLeft, groundRight));

                // Proporcao coerente com Yuna agachada (~0.92m): pedras ~1.35m-1.65m de altura, firmemente enterradas na lama!
                float rw = DreamWorldCoordinates.ToWorldLength(rock.Width) * 1.36f;
                float rh = DreamWorldCoordinates.ToWorldLength(rock.Height) * 1.42f;
                const float sinkIntoMud = 0.34f;

                var coverRoot = new GameObject("Cover3D_" + i + "_" + rock.Id).transform;
                coverRoot.SetParent(group, false);
                // Plano estritamente ATRAS da Yuna (Yuna caminha em Z = -0.18m); face frontal minima garantida em Z >= +0.22m
                // para ela encostar-se nos objetos sem nunca atravessar o meio deles!
                coverRoot.position = new Vector3(rx, baseGroundY, 0.22f);

                Mesh primaryMesh = sculptedRocks[i % sculptedRocks.Length];
                Mesh secondaryMesh = sculptedRocks[(i + 1) % sculptedRocks.Length];
                Mesh tertiaryMesh = sculptedRocks[(i + 2) % sculptedRocks.Length];

                void GroundMeshChild(GameObject go, Mesh mesh, Vector3 scale, float localX, float localZ, float extraSink, Quaternion rot)
                {
                    go.transform.SetParent(coverRoot, false);
                    go.transform.localScale = scale;
                    go.transform.localRotation = rot;
                    float minLocalY = mesh != null ? mesh.bounds.min.y : -0.5f;
                    // Calcula o raio maximo no plano XZ para garantir que mesmo rotacionado o objeto fique 100% atras de coverRoot.z (+0.22m).
                    float maxHalfDepthZ = mesh != null
                        ? Mathf.Max(
                            Mathf.Abs(mesh.bounds.min.x) * scale.x,
                            Mathf.Abs(mesh.bounds.max.x) * scale.x,
                            Mathf.Abs(mesh.bounds.min.z) * scale.z,
                            Mathf.Abs(mesh.bounds.max.z) * scale.z)
                        : (0.5f * Mathf.Max(scale.x, scale.z));
                    // Coloca a base real da malha enterrada em -(sinkIntoMud + extraSink) abaixo da linha da lama
                    // e a face frontal mais proxima atras de Z = +0.22m (0.40m atras da Yuna em Z = -0.18m)!
                    float anchoredY = (-minLocalY * scale.y) - (sinkIntoMud + extraSink);
                    float safeBackZ = maxHalfDepthZ + Mathf.Max(0f, localZ);
                    go.transform.localPosition = new Vector3(localX, anchoredY, safeBackZ);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                }

                float topSurfaceY;
                if (rock.Id.StartsWith("trunk"))
                {
                    var stumpGo = new GameObject("RottingHollowStump");
                    Vector3 stumpScale = new Vector3(rw * 0.96f, rh * 0.98f, 1.35f);
                    GroundMeshChild(stumpGo, hollowStumpMesh, stumpScale, 0f, 0f, 0.06f,
                        Quaternion.Euler(0f, i * 47f, (i % 2 == 0 ? 3f : -4f)));
                    stumpGo.AddComponent<MeshRenderer>().sharedMaterial = deadWoodMat;
                    float maxY = hollowStumpMesh != null ? hollowStumpMesh.bounds.max.y : 1f;
                    topSurfaceY = stumpGo.transform.localPosition.y + maxY * stumpScale.y;
                }
                else
                {
                    var mainRock = new GameObject("SculptedBoulder_Main");
                    Vector3 mainScale = new Vector3(rw * 0.68f, rh * 0.82f, 1.05f);
                    GroundMeshChild(mainRock, primaryMesh, mainScale, 0f, 0f, 0.04f,
                        Quaternion.Euler(0f, i * 67f, (i % 2 == 0 ? 5f : -5f)));
                    mainRock.AddComponent<MeshRenderer>().sharedMaterial = boulderMat;

                    var shoulderLeft = new GameObject("SculptedBoulder_Left");
                    Vector3 leftScale = new Vector3(rw * 0.44f, rh * 0.56f, 0.84f);
                    GroundMeshChild(shoulderLeft, secondaryMesh, leftScale, -rw * 0.30f, -0.06f, 0.08f,
                        Quaternion.Euler(6f, 120f + i * 25f, 8f));
                    shoulderLeft.AddComponent<MeshRenderer>().sharedMaterial = boulderMat;

                    var shoulderRight = new GameObject("SculptedBoulder_Right");
                    Vector3 rightScale = new Vector3(rw * 0.40f, rh * 0.50f, 0.80f);
                    GroundMeshChild(shoulderRight, tertiaryMesh, rightScale, rw * 0.28f, 0.08f, 0.08f,
                        Quaternion.Euler(-5f, 210f + i * 33f, -8f));
                    shoulderRight.AddComponent<MeshRenderer>().sharedMaterial = boulderMat;

                    float maxY = primaryMesh != null ? primaryMesh.bounds.max.y : 0.5f;
                    topSurfaceY = mainRock.transform.localPosition.y + maxY * mainScale.y;
                }

                // Natural moonlit moss mantle seated directly on the real top surface of the boulder/stump
                var mossTop = new GameObject("DarkMossMantle");
                mossTop.transform.SetParent(coverRoot, false);
                mossTop.transform.localPosition = new Vector3(0f, topSurfaceY - 0.06f, -0.04f);
                mossTop.transform.localScale = new Vector3(rw * 0.44f, rh * 0.14f, 0.62f);
                mossTop.AddComponent<MeshFilter>().sharedMesh = secondaryMesh;
                mossTop.AddComponent<MeshRenderer>().sharedMaterial = darkMossMat;
            }

            // 4. TRUE 3D EXPOSED ORGANIC MUD PUDDLES (open front view of glistening dark liquid mud + mossy back/side margins!)
            Material mudPoolMat = CreateTexturedLitMaterial(
                matCache,
                "M_DreamMudPool",
                "T_dw_mud_clay_Albedo.png",
                new Color(0.42f, 0.22f, 0.11f, 1f),
                new Vector2(2.8f, 1.5f),
                smoothness: 0.92f,
                normalMapFileName: "T_dw_mud_clay_Normal.png",
                bumpScale: 1.05f);
            Material mushroomMat = CreateTexturedLitMaterial(
                matCache,
                "M_DreamNightmareMushroom",
                "T_dw_mud_boulder_Albedo.png",
                new Color(0.58f, 0.42f, 0.38f, 1f),
                new Vector2(1f, 1f),
                smoothness: 0.25f);
            Material wormMat = CreateTexturedLitMaterial(
                matCache,
                "M_DreamWoodWorm",
                "T_dw_mud_ground_Albedo.png",
                new Color(0.48f, 0.36f, 0.30f, 1f),
                new Vector2(1f, 1f),
                smoothness: 0.68f);

            var puddleRipples = new List<Transform>();

            for (int i = 0; i < layout.MudPools.Count; i++)
            {
                DreamWorldMudPoolSpec pool = layout.MudPools[i];
                float px = DreamWorldCoordinates.ToWorldX(pool.CenterX);
                float leftBankY = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(pool.Left));
                float rightBankY = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(pool.Right));
                float centerPitY = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(pool.CenterX));
                // Clearly exposed liquid mud surface nestled right below the side/back banks with unobstructed front view!
                float liquidY = Mathf.Min(leftBankY, rightBankY) - 0.20f;
                liquidY = Mathf.Max(liquidY, centerPitY - 0.32f);
                float pw = DreamWorldCoordinates.ToWorldLength(pool.Width);

                var poolRoot = new GameObject("MudLake3D_" + i).transform;
                poolRoot.SetParent(group, false);
                poolRoot.position = new Vector3(px, liquidY, -0.05f);

                // Irregular wavy organic puddle mesh clearly visible from the front
                var liquidSurface = new GameObject("OrganicMudSurface");
                liquidSurface.transform.SetParent(poolRoot, false);
                liquidSurface.transform.localPosition = Vector3.zero;
                liquidSurface.transform.localScale = new Vector3(pw * 1.04f, 1f, 2.25f);
                liquidSurface.AddComponent<MeshFilter>().sharedMesh = organicPuddles[i % organicPuddles.Length];
                var liquidRend = liquidSurface.AddComponent<MeshRenderer>();
                liquidRend.sharedMaterial = mudPoolMat;
                liquidRend.receiveShadows = true;
                puddleRipples.Add(liquidSurface.transform);

                // Dense irregular moss cushions along the BACK margin & LEFT/RIGHT corners (never blocking the front view!)
                int mossCount = Mathf.Clamp(Mathf.RoundToInt(pw * 2.0f), 6, 11);
                for (int mc = 0; mc < mossCount; mc++)
                {
                    float frac = (mc / (float)(mossCount - 1)) - 0.5f;
                    float mx = frac * pw * 0.96f;
                    bool isCorner = mc == 0 || mc == mossCount - 1;
                    float mz = isCorner ? 0.12f : (0.88f + ((mc % 3) * 0.16f));
                    var mossChunk = new GameObject("MarginMoss_" + mc);
                    mossChunk.transform.SetParent(poolRoot, false);
                    mossChunk.transform.localPosition = new Vector3(mx, 0.16f + ((mc % 3) * 0.04f), mz);
                    mossChunk.transform.localRotation = Quaternion.Euler(0f, mc * 53f, 0f);
                    mossChunk.transform.localScale = new Vector3(0.55f + (mc % 3) * 0.24f, 0.18f + (mc % 2) * 0.08f, 0.42f + (mc % 2) * 0.18f);
                    mossChunk.AddComponent<MeshFilter>().sharedMesh = sculptedRocks[(mc + i) % sculptedRocks.Length];
                    mossChunk.AddComponent<MeshRenderer>().sharedMaterial = darkMossMat;
                }

                // Half-submerged rotting dead tree logs dipping from the back/side margins into the mud!
                var rotLogLeft = new GameObject("SubmergedDeadLog_Left");
                rotLogLeft.transform.SetParent(poolRoot, false);
                rotLogLeft.transform.localPosition = new Vector3(-pw * 0.38f, 0.12f, 0.72f);
                rotLogLeft.transform.localScale = Vector3.one * (0.72f + (i % 2) * 0.22f);
                rotLogLeft.transform.localRotation = Quaternion.Euler(14f, 28f, -16f);
                rotLogLeft.AddComponent<MeshFilter>().sharedMesh = fallenLogs[i % fallenLogs.Length];
                rotLogLeft.AddComponent<MeshRenderer>().sharedMaterial = deadWoodMat;

                var rotLogRight = new GameObject("SubmergedDeadLog_Right");
                rotLogRight.transform.SetParent(poolRoot, false);
                rotLogRight.transform.localPosition = new Vector3(pw * 0.36f, 0.10f, 0.64f);
                rotLogRight.transform.localScale = Vector3.one * 0.62f;
                rotLogRight.transform.localRotation = Quaternion.Euler(-12f, 152f, 12f);
                rotLogRight.AddComponent<MeshFilter>().sharedMesh = fallenLogs[(i + 1) % fallenLogs.Length];
                rotLogRight.AddComponent<MeshRenderer>().sharedMaterial = deadWoodMat;

                // Small 3D mushrooms & woodworms along the muddy bank
                for (int m = 0; m < 3; m++)
                {
                    var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stem.name = "MushroomStem_" + m;
                    stem.transform.SetParent(poolRoot, false);
                    stem.transform.localPosition = new Vector3((pw * 0.46f) - (m * 0.16f), 0.18f, 0.45f + (m * 0.08f));
                    stem.transform.localScale = new Vector3(0.04f, 0.08f, 0.04f);
                    Object.DestroyImmediate(stem.GetComponent<Collider>());
                    stem.GetComponent<Renderer>().sharedMaterial = mushroomMat;

                    var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    cap.name = "MushroomCap_" + m;
                    cap.transform.SetParent(poolRoot, false);
                    cap.transform.localPosition = new Vector3((pw * 0.46f) - (m * 0.16f), 0.25f + (m * 0.02f), 0.45f + (m * 0.08f));
                    cap.transform.localScale = new Vector3(0.15f, 0.07f, 0.15f);
                    Object.DestroyImmediate(cap.GetComponent<Collider>());
                    cap.GetComponent<Renderer>().sharedMaterial = mushroomMat;
                }

                var worm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                worm.name = "WoodWorm";
                worm.transform.SetParent(poolRoot, false);
                worm.transform.localPosition = new Vector3(-pw * 0.40f, 0.24f, 0.52f);
                worm.transform.localScale = new Vector3(0.05f, 0.13f, 0.05f);
                worm.transform.localRotation = Quaternion.Euler(0f, 0f, 74f);
                Object.DestroyImmediate(worm.GetComponent<Collider>());
                worm.GetComponent<Renderer>().sharedMaterial = wormMat;
            }

            // 5. PRESERVED Colossal Grotesque Cockroach lurking among the 3D dead trees + intense crimson-red eyes
            var cockroachRoot = new GameObject("GiantCockroach_Root").transform;
            cockroachRoot.SetParent(group, false);
            cockroachRoot.position = new Vector3(DreamWorldCoordinates.ToWorldX(DreamWorldConfig.MudEscapeStartX + 680f), baseFloorWorldY + 4.45f, 4.65f);

            Material cockroachMat = CreateUnlitQuadMaterial(
                matCache,
                "M_DreamGiantCockroach",
                "T_dw_giant_cockroach_Albedo.png",
                new Color(0.95f, 0.88f, 0.88f, 1f),
                transparent: true,
                additive: false);

            var roachQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            roachQuad.name = "Cockroach_Body";
            roachQuad.transform.SetParent(cockroachRoot, false);
            roachQuad.transform.localScale = new Vector3(16.5f, 11.8f, 1f);
            Object.DestroyImmediate(roachQuad.GetComponent<Collider>());
            roachQuad.GetComponent<Renderer>().sharedMaterial = cockroachMat;

            Material eyeMat = GetOrCreateEmissiveMaterial(
                matCache,
                "M_DreamCockroachEye",
                new Color(1f, 0.08f, 0.06f, 1f),
                new Color(1f, 0.05f, 0.04f, 1f) * 5.2f);

            Renderer leftEyeRend = CreateCockroachEye(cockroachRoot, "Cockroach_Eye_L", new Vector3(-0.84f, 0.56f, -0.14f), eyeMat, out Transform leftEyeAnchor);
            Renderer rightEyeRend = CreateCockroachEye(cockroachRoot, "Cockroach_Eye_R", new Vector3(0.84f, 0.56f, -0.14f), eyeMat, out Transform rightEyeAnchor);

            Mesh coneMesh = DreamWorldNightmare3DMeshFactory.CreateVolumetricGodRayConeMesh();
            Material beamMat = CreateUnlitQuadMaterial(
                matCache,
                "M_DreamCockroachBeam",
                "T_dw_godray_Beam.png",
                new Color(1f, 0.08f, 0.06f, 0.52f),
                transparent: true,
                additive: true);

            Renderer leftBeamRend = CreateSearchlightBeam(group, "Cockroach_Beam_L", coneMesh, beamMat, out Transform leftBeamRoot);
            Renderer rightBeamRend = CreateSearchlightBeam(group, "Cockroach_Beam_R", coneMesh, beamMat, out Transform rightBeamRoot);

            Material spotMat = CreateUnlitQuadMaterial(
                matCache,
                "M_DreamCockroachGroundSpot",
                "T_DreamMoonHalo.png",
                new Color(1f, 0.10f, 0.07f, 0.62f),
                transparent: true,
                additive: true);

            var groundSpot = GameObject.CreatePrimitive(PrimitiveType.Quad);
            groundSpot.name = "Cockroach_GroundSpot";
            groundSpot.transform.SetParent(group, false);
            Object.DestroyImmediate(groundSpot.GetComponent<Collider>());
            Renderer groundSpotRend = groundSpot.GetComponent<Renderer>();
            groundSpotRend.sharedMaterial = spotMat;

            // Two ULTRA-POWERFUL shadow-casting URP SpotLights mounted on the cockroach's glowing red eyes!
            Light leftSpot = CreateEyeShadowSpotLight(group, "Cockroach_SpotLight_L");
            Light rightSpot = CreateEyeShadowSpotLight(group, "Cockroach_SpotLight_R");

            Light moonLight = null;
            foreach (Light candidate in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (candidate.type == LightType.Directional)
                {
                    moonLight = candidate;
                    break;
                }
            }

            Material rippleMat = CreateUnlitQuadMaterial(
                matCache,
                "M_DreamMudRipple",
                "T_DreamContactShadow.png",
                new Color(0.18f, 0.11f, 0.12f, 0.88f),
                transparent: true,
                additive: false);

            var mudRipple = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mudRipple.name = "Mud_Submerge_Ripple";
            mudRipple.transform.SetParent(group, false);
            Object.DestroyImmediate(mudRipple.GetComponent<Collider>());
            mudRipple.GetComponent<Renderer>().sharedMaterial = rippleMat;
            mudRipple.SetActive(false);

            // 6. Footstep Dust & Mud Splash ParticleSystems
            Material dustParticleMat = CreateUnlitQuadMaterial(
                matCache,
                "M_DreamFootstepDust",
                "T_DreamSpore_Soft.png",
                new Color(0.32f, 0.22f, 0.22f, 0.55f),
                transparent: true,
                additive: false);
            ParticleSystem footstepDust = CreateNightmareBurstParticles(group, "Cockroach_FootstepDust", dustParticleMat, new Color(0.34f, 0.22f, 0.22f, 0.52f), 0.35f, 1.05f, 1.8f);

            Material splashParticleMat = CreateUnlitQuadMaterial(
                matCache,
                "M_DreamMudSplash",
                "T_DreamSpore_Soft.png",
                new Color(0.20f, 0.12f, 0.12f, 0.85f),
                transparent: true,
                additive: false);
            ParticleSystem mudSplash = CreateNightmareBurstParticles(group, "Mud_EntrySplash", splashParticleMat, new Color(0.22f, 0.13f, 0.12f, 0.88f), 0.14f, 0.38f, 3.6f);

            presenter.Configure(
                cockroachRoot,
                leftEyeAnchor,
                rightEyeAnchor,
                leftEyeRend,
                rightEyeRend,
                leftBeamRoot,
                rightBeamRoot,
                leftBeamRend,
                rightBeamRend,
                groundSpot.transform,
                groundSpotRend,
                leftSpot,
                rightSpot,
                moonLight,
                skyRoot,
                moonRoot,
                cloudRoot,
                fogRoot,
                mudRipple.transform,
                puddleRipples.ToArray(),
                tremorProps.ToArray(),
                footstepDust,
                mudSplash);

            return presenter;
        }

        private static Mesh CreateSculptedMudTerrainMesh(DreamWorldLayoutSpec layout, float startScriptX, float endScriptX)
        {
            string meshPath = MeshesDir + "/dw_sculpted_mud_terrain.asset";
            EnsureDirectory(MeshesDir);
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(meshPath);
            }

            const int xSteps = 180;
            float[] zProfile = { -2.4f, -1.2f, -0.45f, 0.45f, 1.8f, 4.2f, 8.2f, 14.0f };
            int zSteps = zProfile.Length;

            var verts = new Vector3[(xSteps + 1) * zSteps];
            var uvs = new Vector2[(xSteps + 1) * zSteps];
            var tris = new List<int>(xSteps * (zSteps - 1) * 6);

            for (int ix = 0; ix <= xSteps; ix++)
            {
                float u = ix / (float)xSteps;
                float scriptX = Mathf.Lerp(startScriptX, endScriptX, u);
                float wx = DreamWorldCoordinates.ToWorldX(scriptX);
                float playY = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(scriptX));

                // Carve deep 3D mud basins directly into the terrain mesh inside each mud pool!
                float basinCarve = 0f;
                for (int p = 0; p < layout.MudPools.Count; p++)
                {
                    DreamWorldMudPoolSpec pool = layout.MudPools[p];
                    float halfW = pool.Width * 0.5f;
                    float dist = Mathf.Abs(scriptX - pool.CenterX);
                    if (dist < halfW)
                    {
                        float k = 1f - (dist / halfW);
                        basinCarve = Mathf.Max(basinCarve, 1.35f * k * k * (3f - (2f * k)));
                    }
                }

                for (int iz = 0; iz < zSteps; iz++)
                {
                    float wz = zProfile[iz];
                    float wy = playY;
                    if (iz == 0)
                    {
                        wy = playY - 3.6f; // Front cliff skirt
                    }
                    else if (iz == 1)
                    {
                        wy = playY - 0.12f - (basinCarve * 0.55f);
                    }
                    else if (iz == 2 || iz == 3)
                    {
                        wy = playY - basinCarve; // Playable lane + carved mud pit
                    }
                    else if (iz == 4)
                    {
                        wy = playY + 0.14f - (basinCarve * 0.65f) + (Mathf.Sin(wx * 0.42f) * 0.18f);
                    }
                    else
                    {
                        // Background forest floor undulates gently upward into the dark woods
                        float backLift = (wz - 2.0f) * 0.08f;
                        wy = playY + backLift + (Mathf.Sin(wx * 0.31f + wz * 0.7f) * 0.32f);
                    }

                    int idx = (ix * zSteps) + iz;
                    verts[idx] = new Vector3(wx, wy, wz);
                    uvs[idx] = new Vector2(wx * 0.28f, wz * 0.28f);
                }
            }

            for (int ix = 0; ix < xSteps; ix++)
            {
                for (int iz = 0; iz < zSteps - 1; iz++)
                {
                    int a = (ix * zSteps) + iz;
                    int b = ((ix + 1) * zSteps) + iz;
                    int c = ((ix + 1) * zSteps) + iz + 1;
                    int d = (ix * zSteps) + iz + 1;
                    tris.Add(a);
                    tris.Add(d);
                    tris.Add(c);
                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(b);
                }
            }

            var mesh = new Mesh { name = "dw_sculpted_mud_terrain" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        private static Mesh CreateSculptedRockMesh()
        {
            string meshPath = MeshesDir + "/dw_sculpted_boulder_3d.asset";
            EnsureDirectory(MeshesDir);
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                return existing;
            }

            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh src = temp.GetComponent<MeshFilter>().sharedMesh;
            var mesh = new Mesh { name = "dw_sculpted_boulder_3d" };
            Vector3[] verts = src.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                float n1 = Mathf.Sin(v.x * 5.2f + v.y * 3.7f) * Mathf.Cos(v.z * 4.8f);
                float n2 = Mathf.Sin(v.y * 9.1f - v.z * 7.3f) * 0.5f;
                float disp = 1f + (0.20f * n1) + (0.11f * n2);
                v *= disp;
                // Flatten bottom slightly so boulders sit naturally in mud
                if (v.y < -0.25f)
                {
                    v.y = -0.25f + ((v.y + 0.25f) * 0.35f);
                }

                verts[i] = v;
            }

            mesh.vertices = verts;
            mesh.uv = src.uv;
            mesh.triangles = src.triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Object.DestroyImmediate(temp);
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        private static Transform CreateGnarledDeadTree3D(
            Transform parent,
            string name,
            Vector3 worldPos,
            float height,
            float radius,
            int seed,
            bool fallen,
            Material mat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = worldPos;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(root, false);
            Object.DestroyImmediate(trunk.GetComponent<Collider>());
            trunk.GetComponent<Renderer>().sharedMaterial = mat;

            if (fallen)
            {
                trunk.transform.localPosition = new Vector3(0f, radius * 1.1f, 0f);
                trunk.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
                trunk.transform.localRotation = Quaternion.Euler(0f, (seed * 17f) % 28f - 14f, 78f + ((seed % 3) * 5f));
                return root;
            }

            float lean = ((seed % 2 == 0) ? 1f : -1f) * (4f + (seed % 7));
            trunk.transform.localPosition = new Vector3(0f, height * 0.48f, 0f);
            trunk.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            trunk.transform.localRotation = Quaternion.Euler(0f, 0f, lean);

            // 2-3 dead branching limbs protruding in 3D
            int branches = 2 + (seed % 2);
            for (int b = 0; b < branches; b++)
            {
                var limb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                limb.name = "DeadLimb_" + b;
                limb.transform.SetParent(root, false);
                float side = (b % 2 == 0) ? 1f : -1f;
                float bh = height * (0.48f + (b * 0.18f));
                limb.transform.localPosition = new Vector3(side * (radius * 2.4f), bh, (b - 1) * 0.25f);
                limb.transform.localScale = new Vector3(radius * 0.9f, height * 0.22f, radius * 0.9f);
                limb.transform.localRotation = Quaternion.Euler((b - 1) * 14f, 0f, -side * (42f + (b * 11f)));
                Object.DestroyImmediate(limb.GetComponent<Collider>());
                limb.GetComponent<Renderer>().sharedMaterial = mat;
            }

            // Exposed gnarled roots gripping the mud
            for (int r = -1; r <= 1; r += 2)
            {
                var rootLimb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rootLimb.name = "ExposedRoot_" + r;
                rootLimb.transform.SetParent(root, false);
                rootLimb.transform.localPosition = new Vector3(r * radius * 1.9f, 0.24f, -0.18f);
                rootLimb.transform.localScale = new Vector3(radius * 0.95f, 0.55f, radius * 0.95f);
                rootLimb.transform.localRotation = Quaternion.Euler(14f, 0f, -r * 46f);
                Object.DestroyImmediate(rootLimb.GetComponent<Collider>());
                rootLimb.GetComponent<Renderer>().sharedMaterial = mat;
            }

            return root;
        }

        private static Light CreateEyeShadowSpotLight(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var spot = go.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.12f, 0.08f, 1f);
            spot.intensity = 88f;
            spot.range = 34f;
            spot.spotAngle = 38f;
            spot.innerSpotAngle = 14f;
            spot.shadows = LightShadows.Soft;
            spot.shadowStrength = 1.0f;
            spot.shadowBias = 0.03f;
            spot.shadowNormalBias = 0.25f;
            return spot;
        }

        private static ParticleSystem CreateNightmareBurstParticles(
            Transform parent,
            string name,
            Material mat,
            Color startColor,
            float minSize,
            float maxSize,
            float speed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = startColor;
            main.gravityModifier = 0.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 48f;
            shape.radius = 0.85f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        private static void CreateBoulderLobe(Transform parent, string name, Vector3 localPos, Vector3 scale, Vector3 euler, Material mat)
        {
            var lobe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lobe.name = name;
            lobe.transform.SetParent(parent, false);
            lobe.transform.localPosition = localPos;
            lobe.transform.localScale = scale;
            lobe.transform.localRotation = Quaternion.Euler(euler);
            Object.DestroyImmediate(lobe.GetComponent<Collider>());
            lobe.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Renderer CreateCockroachEye(Transform parent, string name, Vector3 localPos, Material mat, out Transform anchor)
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = name;
            eye.transform.SetParent(parent, false);
            eye.transform.localPosition = localPos;
            eye.transform.localScale = new Vector3(0.32f, 0.24f, 0.18f);
            Object.DestroyImmediate(eye.GetComponent<Collider>());
            Renderer rend = eye.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            anchor = eye.transform;
            return rend;
        }

        private static Renderer CreateSearchlightBeam(Transform parent, string name, Mesh mesh, Material mat, out Transform root)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            root = go.transform;
            return rend;
        }

        private static Mesh CreateSearchlightConeMesh()
        {
            string meshPath = MeshesDir + "/dw_cockroach_beam_cone.asset";
            EnsureDirectory(MeshesDir);
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                return existing;
            }

            var mesh = new Mesh { name = "dw_cockroach_beam_cone" };
            mesh.vertices = new[]
            {
                new Vector3(-0.08f, 0f, 0f),
                new Vector3(0.08f, 0f, 0f),
                new Vector3(0.62f, -1f, 0f),
                new Vector3(-0.62f, -1f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0.45f, 0.55f),
                new Vector2(0.55f, 0.55f),
                new Vector2(0.85f, 0.15f),
                new Vector2(0.15f, 0.15f)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        private static void EnsureNormalMapImporter(string fileName)
        {
            string assetPath = TexturesDir + "/" + fileName;
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            if (importer.textureType != TextureImporterType.NormalMap || importer.wrapMode != TextureWrapMode.Repeat)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
        }

        private static Material CreateTexturedLitMaterial(
            Dictionary<string, Material> cache,
            string matName,
            string textureFileName,
            Color tint,
            Vector2 tiling,
            float smoothness,
            string normalMapFileName = null,
            float bumpScale = 1.0f)
        {
            if (cache.TryGetValue(matName, out Material cached) && cached != null)
            {
                return cached;
            }

            string matPath = MaterialsDir + "/" + matName + ".mat";
            Shader urpLit = ResolveShaderOrThrow("Universal Render Pipeline/Lit", "Standard", matPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + "/" + textureFileName);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
            }

            if (!string.IsNullOrEmpty(normalMapFileName))
            {
                Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + "/" + normalMapFileName);
                if (normalTex != null)
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", normalTex);
                    mat.SetTextureScale("_BumpMap", tiling);
                    mat.SetFloat("_BumpScale", bumpScale);
                }
            }

            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            cache[matName] = mat;
            return mat;
        }

        public static void CaptureNightmareTerrainGifFramesBatch()
        {
            BuildDreamWorldScene();
            string outDir = Path.Combine(EvidenceDir, "NightmareGifFrames");
            Directory.CreateDirectory(outDir);

            Camera cam = Camera.main;
            var worldPresenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            var playerCtrl = Object.FindFirstObjectByType<DreamWorldPlayerController>();
            var sim = new DreamWorldSimulation(easyMode: false, skipOpening: true, initialCheckpointIndex: DreamWorldConfig.MudEscapeCheckpointIndex);

            int width = 800;
            int height = 450;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            cam.targetTexture = rt;

            // Pan across the mud terrain, sculpted rotting trees, natural relief rocks, carved mud lakes & colossal cockroach!
            const int frameCount = 28;
            for (int f = 0; f < frameCount; f++)
            {
                float progress = f / (float)(frameCount - 1);
                float scriptX = Mathf.Lerp(DreamWorldConfig.MudEscapeStartX + 180f, DreamWorldConfig.MudEscapeFinishX - 280f, progress);
                float scriptY = DreamWorldLayout.MudTerrainTopAt(scriptX);

                // Step simulation so cockroach patrols, eyes pulse and spotlight sweeps across the terrain
                for (int s = 0; s < 14; s++)
                {
                    sim.Step(DreamWorldInput.None, 1f / 60f);
                }

                worldPresenter?.UpdateWorld(sim);
                playerCtrl?.UpdatePlayer(sim, 1f / 60f, worldPresenter);

                // Keep cockroach & its blazing crimson God Ray SpotLights sweeping across the camera pan!
                var roachRoot = GameObject.Find("GiantCockroach_Root");
                float wx = DreamWorldCoordinates.ToWorldX(scriptX);
                float wy = DreamWorldCoordinates.ToWorldY(scriptY);
                if (roachRoot != null)
                {
                    roachRoot.transform.position = new Vector3(wx + 2.0f + Mathf.Sin(progress * Mathf.PI * 2f) * 1.1f, DreamWorldCoordinates.ToWorldY(DreamWorldConfig.MudEscapeGroundTop) + 4.45f, 4.65f);
                }

                float sweepX = wx + 1.2f + Mathf.Sin(progress * Mathf.PI * 6f) * 3.8f;
                Vector3 sweepTargetL = new Vector3(sweepX - 0.35f, wy + 0.05f, 0f);
                Vector3 sweepTargetR = new Vector3(sweepX + 0.35f, wy + 0.05f, 0f);
                var eyeL = GameObject.Find("Cockroach_Eye_L");
                var eyeR = GameObject.Find("Cockroach_Eye_R");
                var spotL = GameObject.Find("Cockroach_SpotLight_L");
                var spotR = GameObject.Find("Cockroach_SpotLight_R");
                var beamL = GameObject.Find("Cockroach_Beam_L");
                var beamR = GameObject.Find("Cockroach_Beam_R");
                if (eyeL != null && spotL != null)
                {
                    spotL.transform.position = eyeL.transform.position + new Vector3(0f, 0.15f, -0.55f);
                    spotL.transform.LookAt(sweepTargetL);
                }
                if (eyeR != null && spotR != null)
                {
                    spotR.transform.position = eyeR.transform.position + new Vector3(0f, 0.15f, -0.55f);
                    spotR.transform.LookAt(sweepTargetR);
                }
                if (eyeL != null && beamL != null)
                {
                    Vector3 orig = eyeL.transform.position + new Vector3(0f, 0f, -0.25f);
                    Vector3 delta = sweepTargetL - orig;
                    beamL.transform.position = orig;
                    beamL.transform.rotation = Quaternion.FromToRotation(Vector3.down, delta.normalized);
                    beamL.transform.localScale = new Vector3(1.55f, delta.magnitude * 1.08f, 1.55f);
                }
                if (eyeR != null && beamR != null)
                {
                    Vector3 orig = eyeR.transform.position + new Vector3(0f, 0f, -0.25f);
                    Vector3 delta = sweepTargetR - orig;
                    beamR.transform.position = orig;
                    beamR.transform.rotation = Quaternion.FromToRotation(Vector3.down, delta.normalized);
                    beamR.transform.localScale = new Vector3(1.55f, delta.magnitude * 1.08f, 1.55f);
                }

                cam.transform.position = new Vector3(wx + 1.6f, wy + 1.95f, -12.2f);
                cam.transform.rotation = Quaternion.Euler(4f, 0f, 0f);
                cam.Render();

                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, $"frame_{f:00}.png"), tex.EncodeToPNG());
            }

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log($"NIGHTMARE_GIF_FRAMES_OK: {Path.GetFullPath(outDir)} ({frameCount} frames)");
        }

        public static void CaptureTransitionCinematicFramesBatch()
        {
            BuildDreamWorldScene();
            string outDir = Path.Combine(EvidenceDir, "TransitionCinematicFrames");
            if (Directory.Exists(outDir))
            {
                Directory.Delete(outDir, true);
            }

            Directory.CreateDirectory(outDir);

            Camera cam = Camera.main;
            var worldPresenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            var playerCtrl = Object.FindFirstObjectByType<DreamWorldPlayerController>();
            var camCtrl = Object.FindFirstObjectByType<DreamWorldCameraController>();
            var hudCtrl = Object.FindFirstObjectByType<DreamWorldHudController>();

            // Fast-forward simulation cleanly via QA pilot to 1.8s before the end of the thorn corridor!
            var sim = new DreamWorldSimulation(easyMode: true, initialCheckpointIndex: DreamWorldConfig.GlideCheckpointIndex);
            const float simDt = DreamWorldQaPilot.StepSeconds;
            for (int i = 0; i < 4000 && sim.X < DreamWorldConfig.GlideEndX - 380f; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), simDt);
            }

            // Initialize HUD & switch Canvas to ScreenSpaceCamera so the dialogue box renders into our RenderTexture!
            hudCtrl?.EnsureBuilt();
            var canvas = hudCtrl != null ? hudCtrl.GetComponent<Canvas>() : null;
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1.2f;
            }

            camCtrl?.SnapTo(sim);

            const int width = 960;
            const int height = 540;
            const int fps = 15;
            const float captureDt = 1f / fps;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            cam.targetTexture = rt;

            int frameIdx = 0;
            float revealStartTime = -1f;
            float glideLandingStartTime = -1f;
            float gameplayStartTime = -1f;
            float elapsedCapture = 0f;

            // Capture ~18 seconds: final glide (1.8s) -> sky plummet (2.4s) -> Beat 1 (2.5s) -> Beat 2 (4.0s) -> Reveal (6.5s) -> Stealth (1.5s)
            while (frameIdx < fps * 22)
            {
                DreamWorldInput input = DreamWorldQaPilot.ComputeInput(sim);
                // Keep beats readable on video (2.6s on Beat 0, 4.2s on Beat 1)
                if (sim.Phase == DreamWorldPhase.NightmareIntro)
                {
                    float minRead = sim.NightmareIntro.BeatIndex == 0 ? 2.6f : 4.2f;
                    input = new DreamWorldInput(0f, 0f, sim.NightmareIntro.BeatElapsed >= minRead);
                }

                // Step simulation in 30Hz substeps matching captureDt
                sim.Step(input, captureDt * 0.5f);
                sim.Step(DreamWorldInput.None, captureDt * 0.5f);

                if (glideLandingStartTime < 0f && sim.Phase == DreamWorldPhase.GlideLanding)
                {
                    glideLandingStartTime = elapsedCapture;
                }

                if (revealStartTime < 0f && sim.Phase == DreamWorldPhase.NightmareReveal)
                {
                    revealStartTime = elapsedCapture;
                }

                if (revealStartTime >= 0f && gameplayStartTime < 0f && sim.Phase == DreamWorldPhase.Grounded)
                {
                    gameplayStartTime = elapsedCapture;
                }

                camCtrl?.UpdateCamera(sim, captureDt);
                worldPresenter?.UpdateWorld(sim);
                playerCtrl?.UpdatePlayer(sim, captureDt, worldPresenter);
                hudCtrl?.UpdateHud(sim, captureDt);
                Canvas.ForceUpdateCanvases();

                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, $"frame_{frameIdx:0000}.png"), tex.EncodeToPNG());

                frameIdx++;
                elapsedCapture += captureDt;

                if (gameplayStartTime >= 0f && elapsedCapture >= gameplayStartTime + 1.8f)
                {
                    break;
                }
            }

            File.WriteAllText(
                Path.Combine(outDir, "timing.json"),
                $"{{\"fps\":{fps},\"frames\":{frameIdx},\"glideLanding\":{glideLandingStartTime.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"revealStart\":{revealStartTime.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"gameplayStart\":{gameplayStartTime.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}");

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log($"TRANSITION_CINEMATIC_FRAMES_OK: {frameIdx} frames, glideLanding={glideLandingStartTime:F2}s, revealStart={revealStartTime:F2}s");
        }

        private static void BuildThornCorridor(
            Transform parent,
            DreamWorldLayoutSpec layout,
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache)
        {
            var group = new GameObject("Glide_Thorn_Corridor").transform;
            group.SetParent(parent, false);

            for (int i = 0; i < layout.Thorns.Count; i++)
            {
                DreamWorldThornPairSpec t = layout.Thorns[i];
                GameObject upper = InstantiateHunyuanAsset("dw_thorn_branch_hq", t.Id + "_Upper", group, meshCache, matCache);
                SetThornVisual(upper.transform, t, upper: true, yawDeg: (i * 67f) % 360f);
                GameObject lower = InstantiateHunyuanAsset("dw_thorn_branch_hq", t.Id + "_Lower", group, meshCache, matCache);
                SetThornVisual(lower.transform, t, upper: false, yawDeg: ((i * 113f) + 45f) % 360f);
            }
        }

        private static void EnsureGlideThornVisuals(UnityEngine.SceneManagement.Scene scene)
        {
            GameObject corridorObj = GameObject.Find("DreamWorld_Environment/Glide_Thorn_Corridor");
            Transform corridor = corridorObj != null ? corridorObj.transform : null;
            if (corridor == null)
            {
                throw new System.InvalidOperationException(
                    "[DreamWorldSceneBuilder] Corredor de espinhos ausente; a cena nao sera reconstruida.");
            }

            var simulation = new DreamWorldSimulation(easyMode: false);
            var meshCache = new Dictionary<string, Mesh>();
            for (int childIndex = corridor.childCount - 1; childIndex >= 0; childIndex--)
            {
                Transform child = corridor.GetChild(childIndex);
                if (TryGetThornIndex(child.name, out int index) && index >= simulation.Layout.Thorns.Count)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            for (int i = 0; i < simulation.Layout.Thorns.Count; i++)
            {
                DreamWorldThornPairSpec thorn = simulation.Layout.Thorns[i];
                Transform upper = corridor.Find(thorn.Id + "_Upper");
                Transform lower = corridor.Find(thorn.Id + "_Lower");
                if (upper == null || lower == null)
                {
                    throw new System.InvalidOperationException(
                        $"[DreamWorldSceneBuilder] Par de espinhos incompleto: {thorn.Id}.");
                }

                SetThornMesh(upper.gameObject, i % ThornMeshVariants.Length, meshCache);
                SetThornVisual(upper, thorn, upper: true);
                SetThornMesh(lower.gameObject, (i + 1) % ThornMeshVariants.Length, meshCache);
                SetThornVisual(lower, thorn, upper: false);
            }

            Mesh parachuteMesh = LoadHunyuanMesh("dw_glider_leaf_parachute", meshCache);
            if (parachuteMesh == null)
            {
                throw new System.InvalidOperationException(
                    "[DreamWorldSceneBuilder] Mesh da folha-paraquedas nao foi encontrado.");
            }

            MeshFilter[] meshFilters = Resources.FindObjectsOfTypeAll<MeshFilter>();
            for (int i = 0; i < meshFilters.Length; i++)
            {
                MeshFilter filter = meshFilters[i];
                if (filter.gameObject.scene == scene && filter.name == "GliderLeaf_3D")
                {
                    filter.sharedMesh = parachuteMesh;
                    return;
                }
            }

            throw new System.InvalidOperationException(
                "[DreamWorldSceneBuilder] Folha do personagem ausente na cena existente.");
        }

        private static bool TryGetThornIndex(string objectName, out int index)
        {
            index = -1;
            if (!objectName.StartsWith("thorn-", System.StringComparison.Ordinal))
            {
                return false;
            }

            int separator = objectName.IndexOf('_');
            return separator > 6 && int.TryParse(objectName.Substring(6, separator - 6), out index);
        }

        private static void SetThornMesh(
            GameObject branch,
            int variantIndex,
            Dictionary<string, Mesh> meshCache)
        {
            Mesh mesh = LoadHunyuanMesh(ThornMeshVariants[variantIndex], meshCache);
            if (mesh == null)
            {
                throw new System.InvalidOperationException(
                    $"[DreamWorldSceneBuilder] Mesh pontudo ausente: {ThornMeshVariants[variantIndex]}.");
            }

            if (!branch.TryGetComponent(out MeshFilter filter))
            {
                throw new System.InvalidOperationException(
                    $"[DreamWorldSceneBuilder] MeshFilter ausente em {branch.name}.");
            }

            filter.sharedMesh = mesh;
        }

        private static void SetThornVisual(
            Transform branch,
            DreamWorldThornPairSpec thorn,
            bool upper,
            float yawDeg = 0f)
        {
            float rootY = upper ? thorn.UpperTip : thorn.LowerTip;
            float lengthUnits = upper ? thorn.UpperLength : thorn.LowerLength;
            float halfThicknessUnits = upper ? thorn.UpperHalfThickness : thorn.LowerHalfThickness;
            float branchLength = DreamWorldCoordinates.ToWorldLength(lengthUnits);
            branch.SetPositionAndRotation(
                new Vector3(
                    DreamWorldCoordinates.ToWorldX(thorn.X),
                    DreamWorldCoordinates.ToWorldY(rootY),
                    0f),
                Quaternion.Euler(0f, yawDeg, upper ? 0f : 180f));

            const float referenceHalfThickness = 28f;
            float width = DreamWorldCoordinates.ToWorldLength(2f * halfThicknessUnits);
            float thicknessScale = halfThicknessUnits / referenceHalfThickness;
            // Na regiao visivel da ponta (Y=0..0.15), dw_thorn_branch_hq.obj mede ~0.055u de largura.
            // Escalamos para que a espessura visivel dos galhos espinhosos no vao bata 1:1 com a hitbox.
            float shaftScale = (width / 0.055f) * thicknessScale;
            branch.localScale = new Vector3(shaftScale, branchLength, shaftScale * 0.65f);
        }

        private static void BuildParallaxForestDecor(
            Transform parent,
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache)
        {
            var bgGroup = new GameObject("Background_Macro_Forest").transform;
            bgGroup.SetParent(parent, false);
            Material dandCardMat = CreateUnlitQuadMaterial(matCache, "M_DreamDandelion_Card", "T_DreamDandelion_Card.png", new Color(0.72f, 0.86f, 0.96f, 0.72f), true, false);
            Material fgDarkMat = CreateForegroundSilhouetteMaterial(matCache);

            // Macro forest clearing framing: colossal grass blades & misty distant dandelion (no cartoon glowing mushrooms!)
            CreateNoShadowQuad("BG_Clearing_Dandelion_25D", bgGroup, new Vector3(6.8f, 2.2f, 10.5f), new Vector3(6.2f, 11.5f, 1f), dandCardMat);

            // Colossal distant grass & giant fern/dandelion silhouettes along the macro nocturnal forest
            for (int x = 12; x <= 396; x += 16)
            {
                float z = 8.5f + ((x * 5) % 10);
                if ((x / 16) % 3 == 0)
                {
                    CreateNoShadowQuad($"BG_Dandelion25D_{x}", bgGroup, new Vector3(x, -0.6f, z + 4f), new Vector3(7.2f, 14.0f, 1f), dandCardMat);
                }
                else
                {
                    // Colossal nocturnal background grass stalks receding into mist
                    GameObject bgStalk = InstantiateHunyuanAsset("dw_grass_stalk", $"BG_MacroGrass_{x}", bgGroup, meshCache, matCache);
                    bgStalk.transform.position = new Vector3(x, -7.8f, z);
                    bgStalk.transform.localScale = new Vector3(9.5f, 14.5f, 9.5f);
                    bgStalk.transform.localRotation = Quaternion.Euler(0f, (x * 41) % 360, ((x % 2 == 0) ? 4f : -4f));
                    if (bgStalk.TryGetComponent(out Renderer r))
                    {
                        r.sharedMaterial = fgDarkMat;
                        r.receiveShadows = false;
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
            }

            // Dark foreground colossal grass silhouettes (Z = -3.4) for macro depth
            for (int x = 4; x <= 390; x += 22)
            {
                GameObject fg = InstantiateHunyuanAsset("dw_grass_stalk", $"FG_Silhouette_{x}", bgGroup, meshCache, matCache);
                fg.transform.position = new Vector3(x, -4.8f, -3.4f);
                fg.transform.localScale = new Vector3(3.1f, 4.2f, 3.1f);
                fg.transform.localRotation = Quaternion.Euler(0f, (x * 17) % 360, 0f);
                if (fg.TryGetComponent(out Renderer r))
                {
                    r.sharedMaterial = fgDarkMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }
        }

        private static void PlaceBackgroundMesh(
            Transform parent,
            string assetName,
            string objName,
            Vector3 pos,
            Vector3 scale,
            float rotY,
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache)
        {
            GameObject go = InstantiateHunyuanAsset(assetName, objName, parent, meshCache, matCache);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            if (go.TryGetComponent(out Renderer r))
            {
                r.receiveShadows = false;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static DreamWorldPlayerController CreatePlayerAndSleepingNanda(
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache)
        {
            Material moonlitSpriteMat = LoadOrCreateMoonlitSpriteMaterial(matCache);
            Material contactShadowMat = CreateUnlitQuadMaterial(matCache, "M_DreamContactShadow", "T_DreamContactShadow.png", Color.white, true, false);

            var playerGo = new GameObject("Yuna_2D_Player");
            var visualPivot = new GameObject("Yuna_VisualPivot").transform;
            visualPivot.SetParent(playerGo.transform, false);

            // Soft contact shadow directly beneath Yuna's feet
            GameObject contactShadow = CreateNoShadowQuad("Yuna_ContactShadow", playerGo.transform, new Vector3(0f, 0.03f, 0.06f), new Vector3(0.88f, 0.42f, 1f), contactShadowMat);
            contactShadow.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);

            // 3D Hunyuan glider leaf aligned above Yuna's raised hands
            GameObject gliderLeaf = InstantiateHunyuanAsset("dw_glider_leaf", "GliderLeaf_3D", playerGo.transform, meshCache, matCache);
            Mesh parachuteMesh = LoadHunyuanMesh("dw_glider_leaf_parachute", meshCache);
            if (parachuteMesh == null)
            {
                throw new System.InvalidOperationException(
                    "[DreamWorldSceneBuilder] Mesh da folha-paraquedas nao foi encontrado.");
            }

            gliderLeaf.GetComponent<MeshFilter>().sharedMesh = parachuteMesh;
            gliderLeaf.transform.localPosition = new Vector3(0.06f, 1.48f, 0.08f);
            gliderLeaf.transform.localScale = new Vector3(2.45f, 1.25f, 1.85f);
            gliderLeaf.SetActive(false);

            // Human-scale 2D sleeping Nanda lying cleanly ON TOP of the mossy clearing with folded wings!
            var nandaRoot = new GameObject("Nanda_2D_Sleeping_HumanScale").transform;
            nandaRoot.position = DreamWorldCoordinates.ToWorldPoint(45f, 594f, -0.05f);
            var nandaSpriteGo = new GameObject("Nanda_Sprite");
            nandaSpriteGo.transform.SetParent(nandaRoot, false);
            var nandaSr = nandaSpriteGo.AddComponent<SpriteRenderer>();
            nandaSr.sharedMaterial = moonlitSpriteMat;
            nandaSr.sortingOrder = 9;

            GameObject nandaShadow = CreateNoShadowQuad("Nanda_ContactShadow", nandaRoot, new Vector3(0f, 0.03f, 0.06f), new Vector3(1.55f, 0.55f, 1f), contactShadowMat);
            nandaShadow.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);

            var nandaSleepTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SpritesDir + "/Nanda_Sleeping_HumanScale.png");
            var nandaFallbackTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Nanda/Flight/Nanda_Flight_Atlas_v1.png");

            var ctrl = playerGo.AddComponent<DreamWorldPlayerController>();
            ctrl.Configure(
                visualPivot,
                contactShadow.transform,
                gliderLeaf.transform,
                nandaSr,
                nandaRoot,
                nandaSleepTex,
                nandaFallbackTex);

            return ctrl;
        }

        private static GameObject CreateNoShadowQuad(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = localPos;
            quad.transform.localScale = scale;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            Renderer r = quad.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return quad;
        }

        private static GameObject InstantiateHunyuanAsset(
            string assetName,
            string instanceName,
            Transform parent,
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache)
        {
            Mesh mesh = LoadHunyuanMesh(assetName, meshCache);
            Material mat = LoadOrCreatePainterlyHunyuanMaterial(assetName, matCache);

            var go = new GameObject(instanceName);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static Mesh LoadHunyuanMesh(string assetName, Dictionary<string, Mesh> cache)
        {
            if (cache.TryGetValue(assetName, out Mesh cached) && cached != null)
            {
                return cached;
            }

            string objPath = MeshesDir + "/" + assetName + ".obj";
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(objPath);
            Mesh found = null;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Mesh m)
                {
                    found = m;
                    break;
                }
            }

            if (found == null)
            {
                Debug.LogError("[DreamWorldSceneBuilder] Mesh Hunyuan3D nao encontrado: " + objPath);
            }

            cache[assetName] = found;
            return found;
        }

        private static Material LoadOrCreatePainterlyHunyuanMaterial(string assetName, Dictionary<string, Material> cache)
        {
            if (cache.TryGetValue(assetName, out Material cached) && cached != null)
            {
                return cached;
            }

            string matPath = MaterialsDir + "/M_" + assetName + ".mat";
            Shader painterly = ResolveShaderOrThrow(
                "YunaLegend/ToyRoom_Painterly3D",
                "Universal Render Pipeline/Lit",
                matPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(painterly);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != painterly)
            {
                mat.shader = painterly;
            }

            string texPath = TexturesDir + "/T_" + assetName + "_Albedo.png";
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                Color baseTint = Color.white;
                if (assetName == "dw_clearing_ground")
                {
                    baseTint = new Color(0.56f, 0.66f, 0.72f, 1f);
                }
                else if (assetName == "dw_grass_stalk")
                {
                    baseTint = new Color(0.68f, 0.82f, 0.78f, 1f);
                }

                mat.SetColor("_BaseColor", baseTint);
            }

            // Nocturnal storybook painterly calibration: indigo shadows + silver-blue moon rim light
            mat.SetColor("_ShadowColor", new Color(0.28f, 0.34f, 0.62f, 1f));
            mat.SetColor("_RimColor", new Color(0.72f, 0.88f, 1.0f, 1f));
            mat.SetFloat("_RimPower", 3.1f);
            mat.SetFloat("_RimStrength", assetName == "dw_spider" ? 0.68f : 0.42f);
            mat.SetFloat("_ShadowStep", -0.06f);
            mat.SetFloat("_ShadowFeather", 0.22f);
            mat.SetFloat("_BrushNoiseStrength", 0.055f);
            mat.SetColor("_OutlineColor", new Color(0.06f, 0.10f, 0.22f, 1f));
            mat.SetFloat("_OutlineWidth", 0.0f);

            if (assetName == "dw_mushroom")
            {
                mat.SetColor("_EmissionColor", new Color(0.18f, 0.46f, 0.62f, 1f) * 0.48f);
            }
            else if (assetName == "dw_clearing_ground")
            {
                mat.SetColor("_EmissionColor", new Color(0.08f, 0.22f, 0.32f, 1f) * 0.28f);
            }
            else
            {
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            cache[assetName] = mat;
            return mat;
        }

        private static Material CreateForegroundSilhouetteMaterial(Dictionary<string, Material> cache)
        {
            const string key = "M_DreamForeground_Dark";
            if (cache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            string matPath = MaterialsDir + "/" + key + ".mat";
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(unlit);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            mat.SetColor("_BaseColor", new Color(0.03f, 0.06f, 0.14f, 1f));
            EditorUtility.SetDirty(mat);
            cache[key] = mat;
            return mat;
        }

        private static Material LoadOrCreateMoonlitSpriteMaterial(Dictionary<string, Material> cache)
        {
            const string key = "M_DreamSprite_Moonlit";
            if (cache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            string matPath = MaterialsDir + "/" + key + ".mat";
            Shader spriteShader = ResolveShaderOrThrow(
                "YunaLegend/DreamWorld_SpriteMoonlit",
                "Sprites/Default",
                matPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(spriteShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != spriteShader)
            {
                mat.shader = spriteShader;
            }

            mat.SetColor("_Color", new Color(0.90f, 0.94f, 1.0f, 1f));
            mat.SetColor("_RimColor", new Color(0.72f, 0.90f, 1.0f, 1f));
            mat.SetFloat("_RimStrength", 0.62f);
            mat.SetFloat("_RimWidth", 2.4f);
            EditorUtility.SetDirty(mat);
            cache[key] = mat;
            return mat;
        }

        private static Material CreateUnlitQuadMaterial(
            Dictionary<string, Material> cache,
            string matName,
            string textureFileName,
            Color tint,
            bool transparent,
            bool additive)
        {
            if (cache.TryGetValue(matName, out Material cached) && cached != null)
            {
                return cached;
            }

            string matPath = MaterialsDir + "/" + matName + ".mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + "/" + textureFileName);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
            }

            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Cull", 0f); // Double-sided

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", additive ? 2f : 0f);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetFloat("_ZWrite", 1f);
                mat.renderQueue = (int)RenderQueue.Geometry;
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }

            EditorUtility.SetDirty(mat);
            cache[matName] = mat;
            return mat;
        }

        private static Material CreateUnlitColorMaterial(Dictionary<string, Material> cache, string matName, Color color, bool transparent)
        {
            return CreateUnlitQuadMaterial(cache, matName, string.Empty, color, transparent, false);
        }

        private static Material GetOrCreateEmissiveMaterial(
            Dictionary<string, Material> cache,
            string matName,
            Color baseColor,
            Color emissionColor)
        {
            if (cache.TryGetValue(matName, out Material cached) && cached != null)
            {
                return cached;
            }

            string matPath = MaterialsDir + "/" + matName + ".mat";
            Shader urpLit = ResolveShaderOrThrow(
                "Universal Render Pipeline/Lit",
                "Standard",
                matPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);
            EditorUtility.SetDirty(mat);
            cache[matName] = mat;
            return mat;
        }

        private static Shader ResolveShaderOrThrow(string primaryName, string fallbackName, string materialContext)
        {
            Shader shader = Shader.Find(primaryName);
            if (shader == null)
            {
                shader = Shader.Find(fallbackName);
            }

            if (shader == null)
            {
                string message =
                    $"[DreamWorldSceneBuilder] Shaders indisponiveis para {materialContext}: '{primaryName}' e fallback '{fallbackName}'. Material nao foi persistido.";
                Debug.LogError(message);
                throw new System.InvalidOperationException(message);
            }

            return shader;
        }

        public static void VerifyTriageAcceptanceBatch()
        {
            // 1. Normal build + capture path (verifies materials, thorn corridor, and grab capture)
            BuildAndCaptureBatch();

            // 2. Verify optional camera children absent in a temporary scene (UNT0008 safety)
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var tempCamGo = new GameObject("TempCam", typeof(Camera));
            ParticleSystem missingSpores = FindChildParticleSystem(tempCamGo.transform, "Camera_BioluminescentSpores");
            ParticleSystem missingWind = FindChildParticleSystem(tempCamGo.transform, "Camera_WindRibbons");
            if (missingSpores != null || missingWind != null)
            {
                throw new System.InvalidOperationException("Filhos opcionais ausentes da camera deveriam retornar null.");
            }

            // 3. Verify climb audit failure path when Climbing is NOT reached within maxGrabSteps (even with existing PNGs)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;
            var player = Object.FindFirstObjectByType<DreamWorldPlayerController>();
            var presenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            bool threwMissingGrab = false;
            try
            {
                var shortSim = new DreamWorldSimulation(false, true);
                CaptureClimbGrabSequence(cam, player, presenter, null, shortSim, maxGrabSteps: 5);
            }
            catch (System.InvalidOperationException ex) when (ex.Message.Contains("nenhuma pegada (Climbing) ocorreu"))
            {
                threwMissingGrab = true;
                Debug.Log("[DreamWorldSceneBuilder] Falha esperada de pegada ausente confirmada: " + ex.Message);
            }

            if (!threwMissingGrab)
            {
                throw new System.InvalidOperationException("Auditoria de escalada nao falhou quando nenhuma pegada ocorreu.");
            }

            Debug.Log("[DreamWorldSceneBuilder] TRIAGE_ACCEPTANCE_OK");
        }

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Capturar Revisao Pose Agachada", false, 39)]
        public static void CaptureCrouchPoseReviewBatch()
        {
            string reviewDir = Path.Combine(EvidenceDir, "CrouchPoseReview");
            string gifFramesDir = Path.Combine(reviewDir, "gif_frames");
            Directory.CreateDirectory(reviewDir);
            Directory.CreateDirectory(gifFramesDir);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("ReviewCamera", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 0.82f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.20f, 0.24f, 0.31f, 1f);
            cam.transform.position = new Vector3(0.05f, 0.62f, -5f);
            cam.transform.rotation = Quaternion.identity;

            // Contrasting floor strip with top surface EXACTLY at Y = 0.00
            var floorGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floorGo.name = "GroundSurface";
            floorGo.transform.position = new Vector3(0f, -0.45f, 0.5f);
            floorGo.transform.localScale = new Vector3(6f, 0.90f, 1f);
            var floorMat = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.11f, 0.13f, 0.18f, 1f) };
            floorGo.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            // Crisp reference line right at Y = 0.00 so foot grounding is pixel-verifiable
            var lineGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            lineGo.name = "GroundLine";
            lineGo.transform.position = new Vector3(0f, 0f, -0.30f);
            lineGo.transform.localScale = new Vector3(6f, 0.012f, 1f);
            var lineMat = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.95f, 0.82f, 0.28f, 1f) };
            lineGo.GetComponent<MeshRenderer>().sharedMaterial = lineMat;

            var yunaRoot = new GameObject("YunaCrouchReview");
            yunaRoot.transform.position = Vector3.zero;
            var visualPivot = new GameObject("YunaVisualPivot").transform;
            visualPivot.SetParent(yunaRoot.transform, false);
            var playerCtrl = yunaRoot.AddComponent<DreamWorldPlayerController>();
            playerCtrl.Configure(visualPivot, null, null, null, null, null, null);

            void RenderPose(float vx, float clock, string relativePath, bool hiding = false)
            {
                playerCtrl.SetCrouchReviewPose(vx, clock, alertLevel: 0.05f, lightingOverride: Color.white, hidingBehindRock: hiding);
                CaptureShotSized(cam, relativePath, 768, 768);
            }

            const float cyclePeriod = (2f * Mathf.PI) / 7.8f;
            RenderPose(0f, 0f, "CrouchPoseReview/crouch_idle.png");
            RenderPose(0f, 0f, "CrouchPoseReview/crouch_hide.png", hiding: true);

            const int gifFrameCount = 7;
            for (int i = 0; i < gifFrameCount; i++)
            {
                float t = cyclePeriod * ((i + 0.1f) / (float)gifFrameCount);
                RenderPose(140f, t, $"CrouchPoseReview/gif_frames/frame_{i:D2}.png");
            }

            RenderPose(140f, cyclePeriod * (1.1f / 7f), "CrouchPoseReview/crouch_step_1.png");
            RenderPose(140f, cyclePeriod * (2.1f / 7f), "CrouchPoseReview/crouch_step_2.png");
            RenderPose(140f, cyclePeriod * (4.1f / 7f), "CrouchPoseReview/crouch_step_3.png");
            RenderPose(140f, cyclePeriod * (5.1f / 7f), "CrouchPoseReview/crouch_step_4.png");

            Object.DestroyImmediate(floorMat);
            Object.DestroyImmediate(lineMat);
            Debug.Log("[DreamWorldSceneBuilder] Captura de revisao da pose agachada concluida em: " + reviewDir);
        }

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Capturar Revisao Ataque da Barata", false, 40)]
        public static void CaptureCockroachAttackReviewBatch()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                BuildDreamWorldScene();
            }

            string reviewDir = Path.Combine(EvidenceDir, "CockroachAttackReview");
            string framesDir = Path.Combine(reviewDir, "frames");
            Directory.CreateDirectory(reviewDir);
            Directory.CreateDirectory(framesDir);

            Camera cam = Camera.main;
            var worldPresenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            var playerCtrl = Object.FindFirstObjectByType<DreamWorldPlayerController>();
            var cameraCtrl = Object.FindFirstObjectByType<DreamWorldCameraController>();
            var hudCtrl = Object.FindFirstObjectByType<DreamWorldHudController>();

            var sim = new DreamWorldSimulation(
                easyMode: false,
                skipOpening: true,
                initialCheckpointIndex: DreamWorldConfig.MudEscapeCheckpointIndex);

            // Walk Yuna just past the first cover rock so the rock sits right next to her while exposed.
            float exposedX = sim.Layout.CoverRocks[0].Right + 95f;
            const float simDt = 1f / 60f;
            for (int i = 0; i < 600 && sim.X < exposedX && sim.Phase == DreamWorldPhase.Grounded; i++)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), simDt);
            }

            // Wait until the spotlight naturally detects Yuna and triggers CockroachAttack.
            for (int i = 0; i < 60 * 10 && sim.Phase != DreamWorldPhase.CockroachAttack; i++)
            {
                sim.Step(DreamWorldInput.None, simDt);
            }

            if (sim.Phase != DreamWorldPhase.CockroachAttack)
            {
                throw new System.InvalidOperationException($"Expected CockroachAttack phase, got {sim.Phase} at X={sim.X}.");
            }

            // Sync camera & presenters cleanly at the start of the attack.
            worldPresenter?.UpdateWorld(sim);
            playerCtrl?.UpdatePlayer(sim, simDt, worldPresenter);
            cameraCtrl?.SnapTo(sim);

            const int width = 960;
            const int height = 540;
            const int frameCount = 44;
            const int subStepsPerFrame = 4; // 4 * (1/60s) = 1/15s -> 15 FPS, 44 frames = 2.93s

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var uiRt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            var uiTex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            cam.targetTexture = rt;

            // Render HUD to a transparent UI RenderTexture (no post-processing) and alpha-composite over the blurred scene,
            // matching ScreenSpaceOverlay in real gameplay pixel-for-pixel.
            Canvas hudCanvas = null;
            RenderMode prevRenderMode = RenderMode.ScreenSpaceOverlay;
            Camera uiCam = null;
            if (hudCtrl != null)
            {
                hudCtrl.UpdateHud(sim, simDt);
                hudCanvas = hudCtrl.GetComponent<Canvas>();
                if (hudCanvas != null)
                {
                    var uiCamGo = new GameObject("ReviewUiOverlayCam", typeof(Camera));
                    uiCam = uiCamGo.GetComponent<Camera>();
                    uiCam.clearFlags = CameraClearFlags.SolidColor;
                    uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                    uiCam.cullingMask = 1 << 5; // UI layer only
                    uiCam.orthographic = true;
                    uiCam.targetTexture = uiRt;
                    var uiUrp = uiCamGo.AddComponent<UniversalAdditionalCameraData>();
                    uiUrp.renderPostProcessing = false;

                    prevRenderMode = hudCanvas.renderMode;
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = uiCam;
                    hudCanvas.planeDistance = 1f;
                    SetLayerRecursively(hudCanvas.gameObject, 5);
                }
            }

            for (int f = 0; f < frameCount; f++)
            {
                if (f > 0)
                {
                    for (int s = 0; s < subStepsPerFrame; s++)
                    {
                        sim.Step(DreamWorldInput.None, simDt);
                        worldPresenter?.UpdateWorld(sim);
                        playerCtrl?.UpdatePlayer(sim, simDt, worldPresenter);
                        cameraCtrl?.UpdateCamera(sim, simDt);
                    }
                }
                else
                {
                    worldPresenter?.UpdateWorld(sim);
                    playerCtrl?.UpdatePlayer(sim, simDt, worldPresenter);
                    cameraCtrl?.UpdateCamera(sim, simDt);
                }

                if (hudCtrl != null)
                {
                    hudCtrl.UpdateHud(sim, subStepsPerFrame * simDt);
                    Canvas.ForceUpdateCanvases();
                }

                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);

                if (uiCam != null)
                {
                    uiCam.Render();
                    RenderTexture.active = uiRt;
                    uiTex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    Color32[] basePx = tex.GetPixels32();
                    Color32[] uiPx = uiTex.GetPixels32();
                    for (int p = 0; p < basePx.Length; p++)
                    {
                        byte a = uiPx[p].a;
                        if (a == 0)
                        {
                            continue;
                        }

                        float af = a / 255f;
                        float inv = 1f - af;
                        basePx[p] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(uiPx[p].r * af + basePx[p].r * inv), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(uiPx[p].g * af + basePx[p].g * inv), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(uiPx[p].b * af + basePx[p].b * inv), 0, 255),
                            255);
                    }

                    tex.SetPixels32(basePx);
                }

                tex.Apply();
                byte[] png = tex.EncodeToPNG();

                string framePath = Path.Combine(framesDir, $"frame_{f:00}.png");
                File.WriteAllBytes(framePath, png);

                if (f == 3)
                {
                    File.WriteAllBytes(Path.Combine(reviewDir, "attack_01_spotted_panic.png"), png);
                }
                else if (f == 14)
                {
                    File.WriteAllBytes(Path.Combine(reviewDir, "attack_02_march_over_rocks.png"), png);
                }
                else if (f == 28)
                {
                    File.WriteAllBytes(Path.Combine(reviewDir, "attack_03_strike_impact.png"), png);
                }
            }

            if (hudCanvas != null)
            {
                hudCanvas.renderMode = prevRenderMode;
                hudCanvas.worldCamera = null;
            }

            if (uiCam != null)
            {
                uiCam.targetTexture = null;
                Object.DestroyImmediate(uiCam.gameObject);
            }

            uiRt.Release();
            Object.DestroyImmediate(uiRt);
            Object.DestroyImmediate(uiTex);

            void SetLayerRecursively(GameObject root, int layer)
            {
                root.layer = layer;
                foreach (Transform child in root.transform)
                {
                    SetLayerRecursively(child.gameObject, layer);
                }
            }

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log($"COCKROACH_ATTACK_REVIEW_OK: {Path.GetFullPath(reviewDir)} ({frameCount} frames, finalPhase={sim.Phase}, strikes={sim.CockroachStrikeCount})");
        }

        [MenuItem("YunaLegend/Fase 6 - DreamWorld/Capturar Revisao Cinematica Final e Camera", false, 41)]
        public static void CaptureEndingCinematicReviewBatch()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                BuildDreamWorldScene();
            }

            string reviewDir = Path.Combine(EvidenceDir, "EndingCinematicReview");
            string framesDir = Path.Combine(reviewDir, "frames");
            Directory.CreateDirectory(reviewDir);
            Directory.CreateDirectory(framesDir);

            Camera cam = Camera.main;
            var worldPresenter = Object.FindFirstObjectByType<DreamWorldWorldPresenter>();
            var playerCtrl = Object.FindFirstObjectByType<DreamWorldPlayerController>();
            var cameraCtrl = Object.FindFirstObjectByType<DreamWorldCameraController>();
            var hudCtrl = Object.FindFirstObjectByType<DreamWorldHudController>();

            var sim = new DreamWorldSimulation(
                easyMode: true,
                skipOpening: true,
                initialCheckpointIndex: DreamWorldConfig.MudEscapeCheckpointIndex);

            const float simDt = 1f / 60f;
            // 1. Capture tight claustrophobic gameplay camera right beside rock 0 facing the first mud puddle.
            float previewX = sim.Layout.CoverRocks[0].Right - 10f;
            for (int i = 0; i < 600 && sim.X < previewX && sim.Phase == DreamWorldPhase.Grounded; i++)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), simDt);
            }

            worldPresenter?.UpdateWorld(sim);
            playerCtrl?.UpdatePlayer(sim, simDt, worldPresenter);
            cameraCtrl?.SnapTo(sim);

            const int width = 960;
            const int height = 540;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(reviewDir, "tight_camera_check.png"), tex.EncodeToPNG());

            // 2. Advance with QA pilot until Yuna passes the final cover rock and triggers NightmareFinalCapture.
            for (int i = 0; i < 60 * 90 && sim.Phase != DreamWorldPhase.NightmareFinalCapture; i++)
            {
                DreamWorldInput inp = DreamWorldQaPilot.ComputeInput(sim);
                sim.Step(inp, simDt);
            }

            if (sim.Phase != DreamWorldPhase.NightmareFinalCapture)
            {
                throw new System.InvalidOperationException($"Expected NightmareFinalCapture, got {sim.Phase} at X={sim.X}.");
            }

            // Switch HUD Canvas to ScreenSpaceCamera on cam (with post-processing disabled on cam during 2D cinematic)
            Canvas hudCanvas = null;
            RenderMode prevMode = RenderMode.ScreenSpaceOverlay;
            UniversalAdditionalCameraData camUrp = cam.GetUniversalAdditionalCameraData();
            bool prevPost = camUrp != null && camUrp.renderPostProcessing;
            if (camUrp != null)
            {
                camUrp.renderPostProcessing = false;
            }

            if (hudCtrl != null)
            {
                hudCtrl.UpdateHud(sim, simDt);
                hudCanvas = hudCtrl.GetComponent<Canvas>();
                if (hudCanvas != null)
                {
                    prevMode = hudCanvas.renderMode;
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = cam;
                    hudCanvas.planeDistance = 2f;
                }
            }

            // Capture 15 FPS sequence: 3.2s NightmareFinalCapture + ~7.6s NightmareWake (advancing beats cleanly for preview) = 162 frames (10.8s)
            const int frameCount = 162;
            const int subStepsPerFrame = 4;
            bool savedTrapped = false;
            bool savedLunge = false;
            bool savedWakeScream = false;
            bool savedWakeRelief = false;
            bool advancedBeat0 = false;
            bool advancedBeat1 = false;

            for (int f = 0; f < frameCount; f++)
            {
                for (int s = 0; s < subStepsPerFrame; s++)
                {
                    DreamWorldInput stepInp = DreamWorldInput.None;
                    if (sim.Phase == DreamWorldPhase.NightmareWake)
                    {
                        if (!advancedBeat0 && sim.NightmareWake.BeatIndex == 0 && sim.NightmareWake.BeatElapsed >= 2.5f)
                        {
                            stepInp = new DreamWorldInput(0f, 0f, true);
                            advancedBeat0 = true;
                        }
                        else if (!advancedBeat1 && sim.NightmareWake.BeatIndex == 1 && sim.NightmareWake.BeatElapsed >= 2.4f)
                        {
                            stepInp = new DreamWorldInput(0f, 0f, true);
                            advancedBeat1 = true;
                        }
                    }

                    sim.Step(stepInp, simDt);
                }

                worldPresenter?.UpdateWorld(sim);
                hudCtrl?.UpdateHud(sim, subStepsPerFrame * simDt);
                Canvas.ForceUpdateCanvases();

                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                byte[] png = tex.EncodeToPNG();

                File.WriteAllBytes(Path.Combine(framesDir, $"frame_{f:000}.png"), png);

                if (!savedTrapped && sim.Phase == DreamWorldPhase.NightmareFinalCapture && sim.NightmareFinalCaptureProgress >= 0.45f)
                {
                    File.WriteAllBytes(Path.Combine(reviewDir, "ending_01_trapped_panic.png"), png);
                    savedTrapped = true;
                }
                else if (!savedLunge && sim.Phase == DreamWorldPhase.NightmareFinalCapture && sim.NightmareFinalCaptureProgress >= 0.88f)
                {
                    File.WriteAllBytes(Path.Combine(reviewDir, "ending_02_final_lunge.png"), png);
                    savedLunge = true;
                }
                else if (!savedWakeScream && sim.Phase == DreamWorldPhase.NightmareWake && sim.NightmareWake.BeatIndex == 0 && sim.NightmareWake.BeatElapsed >= 0.75f)
                {
                    File.WriteAllBytes(Path.Combine(reviewDir, "ending_03_wake_scream.png"), png);
                    savedWakeScream = true;
                }
                else if (!savedWakeRelief && sim.Phase == DreamWorldPhase.NightmareWake && sim.NightmareWake.BeatIndex == 1 && sim.NightmareWake.BeatElapsed >= 1.1f)
                {
                    File.WriteAllBytes(Path.Combine(reviewDir, "ending_04_wake_relief.png"), png);
                    savedWakeRelief = true;
                }
            }

            if (hudCanvas != null)
            {
                hudCanvas.renderMode = prevMode;
                hudCanvas.worldCamera = null;
            }

            if (camUrp != null)
            {
                camUrp.renderPostProcessing = prevPost;
            }

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log($"ENDING_CINEMATIC_REVIEW_OK: {Path.GetFullPath(reviewDir)} ({frameCount} frames, finalPhase={sim.Phase}, screams={sim.WakeScreamCount})");
        }

        private static void EnsureDirectory(string assetRelativePath)
        {
            if (!Directory.Exists(assetRelativePath))
            {
                Directory.CreateDirectory(assetRelativePath);
            }
        }
    }
}
