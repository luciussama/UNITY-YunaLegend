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
    /// Construtor v2 da cena DreamWorld_Gameplay.unity (Fase 5 - O Jardim dos Sonhos),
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

        [MenuItem("YunaLegend/Fase 5 - DreamWorld/Jogar (Play Direto)", false, 10)]
        public static void PlayDreamWorldDirectly()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorSceneManager.playModeStartScene = null;
            EditorApplication.isPlaying = true;
        }

        [MenuItem("YunaLegend/Fase 5 - DreamWorld/Reconstruir Cena", false, 20)]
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
                windRibbons);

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

        [MenuItem("YunaLegend/Fase 5 - DreamWorld/Capturar Galho e Folha Planadora", false, 32)]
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

        [MenuItem("YunaLegend/Fase 5 - DreamWorld/Capturar Folha-Paraquedas e Espinhos", false, 33)]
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

        [MenuItem("YunaLegend/Fase 5 - DreamWorld/Capturar Evidencia Apoio Besouro e Abelha", false, 34)]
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

        [MenuItem("YunaLegend/Fase 5 - DreamWorld/Capturar Evidencias Visuais", false, 30)]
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

        [MenuItem("YunaLegend/Fase 5 - DreamWorld/Capturar Folha e Queda", false, 31)]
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
                    var dew = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    dew.name = "CheckpointDew_" + p.CheckpointIndex;
                    dew.transform.SetParent(group, false);
                    dew.transform.position = new Vector3(centerX, topY + 0.18f, -0.35f);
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

        private static void EnsureDirectory(string assetRelativePath)
        {
            if (!Directory.Exists(assetRelativePath))
            {
                Directory.CreateDirectory(assetRelativePath);
            }
        }
    }
}
