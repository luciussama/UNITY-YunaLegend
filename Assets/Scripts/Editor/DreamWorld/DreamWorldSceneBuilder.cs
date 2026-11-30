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
            BuildBeetles(envRoot.transform, layout, meshCache, matCache, beetleBindings);
            BuildBees(envRoot.transform, layout, meshCache, matCache, beeBindings);
            BuildSpiders(envRoot.transform, layout, meshCache, matCache, spiderBindings);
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

            var bootstrapGo = new GameObject("DreamWorld_Bootstrap");
            var bootstrap = bootstrapGo.AddComponent<DreamWorldStageBootstrap>();
            bootstrap.Configure(inputAdapter, playerCtrl, presenter, camCtrl, hudCtrl);

            var previewSim = new DreamWorldSimulation(false, false);
            playerCtrl.UpdatePlayer(previewSim, 0f);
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

            var spores = cam.transform.Find("Camera_BioluminescentSpores")?.GetComponent<ParticleSystem>();
            var wind = cam.transform.Find("Camera_WindRibbons")?.GetComponent<ParticleSystem>();

            // 1. Opening clearing with Yuna + human-scale sleeping Nanda with folded wings
            var simOpening = new DreamWorldSimulation(false, false);
            player.UpdatePlayer(simOpening, 0f);
            cam.transform.position = new Vector3(1.1f, 1.55f, -9.6f);
            cam.transform.rotation = Quaternion.Euler(4f, 1.5f, 0f);
            presenter.UpdateWorld(simOpening);
            SimulateParticlesForShot(spores, 4.0f);
            if (wind != null) { wind.Clear(); }
            CaptureShot(cam, "01_clearing_opening.png");

            // 2. Section 1: Giant swaying grass stalks + Yuna in climbing pose in front of stalk
            var simGrass = new DreamWorldSimulation(false, true);
            simGrass.Step(new DreamWorldInput(0f, 0f, false), 1.4f);
            player.SetPreviewPose(DreamWorldPhase.Climbing);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(1510f, 415f, -0.45f);
            cam.transform.position = new Vector3(17.2f, 2.2f, -12.0f);
            cam.transform.rotation = Quaternion.Euler(3f, 2f, 0f);
            presenter.UpdateWorld(simGrass);
            SimulateParticlesForShot(spores, 3.0f);
            CaptureShot(cam, "02_grass_stalks.png");

            // 3. Section 3: Flying transport beetles with translucent wings + Yuna standing flush on shell
            player.SetPreviewPose(DreamWorldPhase.Grounded);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(14094f, 590f, -0.18f);
            cam.transform.position = new Vector3(143.4f, 1.25f, -12.2f);
            cam.transform.rotation = Quaternion.Euler(3f, 2f, 0f);
            presenter.UpdateWorld(simGrass);
            SimulateParticlesForShot(spores, 3.0f);
            CaptureShot(cam, "03_beetles_drift.png");

            // 4. Section 4: Friendly bees with unmistakable cotton swab + wings + Yuna standing flush on fuzzy back
            DreamWorldBeeSpec firstBee = simGrass.Layout.Bees[0];
            float beeTopY = firstBee.TopAt(simGrass.Time);
            player.SetPreviewPose(DreamWorldPhase.Grounded);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(firstBee.X, beeTopY, -0.18f);
            cam.transform.position = new Vector3(DreamWorldCoordinates.ToWorldX(firstBee.X) + 2.4f, DreamWorldCoordinates.ToWorldY(beeTopY) + 1.1f, -11.4f);
            cam.transform.rotation = Quaternion.Euler(3f, 2f, 0f);
            presenter.UpdateWorld(simGrass);
            SimulateParticlesForShot(spores, 3.0f);
            CaptureShot(cam, "04_friendly_bees.png");

            // 5. Section 5: Delicate silk webs + glowing-eyed spiders + Yuna climbing
            player.SetPreviewPose(DreamWorldPhase.Climbing);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(26390f, 355f, -0.45f);
            cam.transform.position = new Vector3(267.4f, 2.5f, -12.0f);
            cam.transform.rotation = Quaternion.Euler(3f, 2f, 0f);
            presenter.UpdateWorld(simGrass);
            SimulateParticlesForShot(spores, 3.0f);
            CaptureShot(cam, "05_spider_webs.png");

            // 6. Section 6: Leaf Glider corridor with continuous thorny branches + wind ribbons + Yuna holding leaf
            player.SetPreviewPose(DreamWorldPhase.Gliding);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(29320f, 385f, -0.18f);
            Transform gliderLeaf = player.transform.Find("GliderLeaf_3D");
            if (gliderLeaf != null)
            {
                gliderLeaf.gameObject.SetActive(true);
                gliderLeaf.localPosition = new Vector3(0.06f, 1.48f, 0.08f);
                gliderLeaf.localRotation = Quaternion.Euler(14f, 90f, 8f);
            }

            cam.transform.position = new Vector3(297.2f, 2.4f, -13.5f);
            cam.transform.rotation = Quaternion.Euler(3f, 3f, 0f);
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
            const int width = 1280;
            const int height = 720;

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
            var root = new GameObject("DreamWorld_SkyBackdrop").transform;
            Material skyMat = CreateUnlitQuadMaterial(matCache, "M_DreamSkyBackdrop", "T_DreamSky_Gradient.png", Color.white, false, false);
            GameObject quad = CreateNoShadowQuad("SkyQuad", root, Vector3.zero, new Vector3(110f, 58f, 1f), skyMat);
            quad.transform.localPosition = Vector3.zero;
            return root;
        }

        private static Transform CreatePaintedMoonAndHalo(Dictionary<string, Material> matCache)
        {
            var root = new GameObject("DreamWorld_PaintedMoon").transform;

            Material haloMat = CreateUnlitQuadMaterial(matCache, "M_DreamMoonHalo_Soft", "T_DreamMoonHalo.png", new Color(0.75f, 0.90f, 1f, 0.85f), true, true);
            CreateNoShadowQuad("MoonHalo_Additive", root, new Vector3(0f, 0f, 0.8f), new Vector3(26f, 26f, 1f), haloMat);

            Material moonMat = CreateUnlitQuadMaterial(matCache, "M_DreamMoon_Painted", "T_DreamMoon_Painted.png", new Color(0.96f, 0.98f, 1f, 1f), true, false);
            CreateNoShadowQuad("MoonDisc_Painted", root, Vector3.zero, new Vector3(11.5f, 11.5f, 1f), moonMat);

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
            go.transform.localPosition = new Vector3(9f, 0f, 11.5f);
            go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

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

                string assetName = p.Kind == DreamWorldPlatformKind.Ground
                    ? "dw_clearing_ground"
                    : (p.Kind == DreamWorldPlatformKind.TakeoffBranch ? "dw_thorn_branch" : "dw_rest_leaf");

                GameObject go = InstantiateHunyuanAsset(assetName, p.Id, group, meshCache, matCache);
                if (p.Kind == DreamWorldPlatformKind.Ground)
                {
                    go.transform.position = new Vector3(centerX, topY - 1.55f, 0f);
                    go.transform.localScale = new Vector3(widthM * 1.15f, 2.25f, 5.2f);
                }
                else if (p.Kind == DreamWorldPlatformKind.TakeoffBranch)
                {
                    go.transform.position = new Vector3(centerX, topY - 0.85f, 0f);
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = new Vector3(widthM * 1.15f, 2.2f, 2.2f);
                }
                else
                {
                    // Tilt rest leaf 14 degrees toward camera so painted surface reads clearly
                    go.transform.position = new Vector3(centerX, topY - 0.68f, 0f);
                    go.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                    go.transform.localScale = new Vector3(widthM * 1.08f, 1.45f, 2.8f);

                    // Supporting stem descending into the abyss fog
                    GameObject stem = InstantiateHunyuanAsset("dw_grass_stalk", p.Id + "_Stem", group, meshCache, matCache);
                    stem.transform.position = new Vector3(centerX - (widthM * 0.35f), topY - 8.2f, 0.45f);
                    stem.transform.localScale = new Vector3(5.2f, 8.2f, 5.2f);
                    stem.transform.localRotation = Quaternion.Euler(0f, 45f, -6f);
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
                    stalk.transform.localPosition = Vector3.zero;
                    stalk.transform.localScale = new Vector3(heightM * 0.92f * widthVar, heightM * heightVar, heightM * 0.92f * widthVar);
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
                        anchor.transform.localPosition = new Vector3(a * 0.9f, heightM * 0.62f, 0.05f);
                        anchor.transform.localRotation = Quaternion.Euler(0f, 0f, a * -28f);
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
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache,
            List<DreamWorldWorldPresenter.BeetleBinding> bindings)
        {
            var group = new GameObject("Transport_Beetles").transform;
            group.SetParent(parent, false);
            Material wingMat = CreateUnlitQuadMaterial(matCache, "M_DreamWing_Translucent", "T_DreamWing_Translucent.png", new Color(0.84f, 0.96f, 1f, 0.78f), true, false);

            for (int i = 0; i < layout.Beetles.Count; i++)
            {
                DreamWorldBeetleSpec b = layout.Beetles[i];
                GameObject go = InstantiateHunyuanAsset("dw_beetle", b.Id, group, meshCache, matCache);
                go.transform.position = DreamWorldCoordinates.ToWorldPoint(b.StartX, b.StartY, 0f);
                // Scaled up to match the 196x84 platform spec comfortably
                go.transform.localScale = new Vector3(3.05f, 2.35f, 2.65f);
                go.transform.localRotation = Quaternion.Euler(0f, 82f, 0f);

                // Attach 2 pairs of iridescent translucent wings
                Transform wingL = CreateWingPivot("Wing_L", go.transform, new Vector3(-0.18f, 0.36f, -0.05f), new Vector3(0.46f, 0.24f, 1f), wingMat);
                Transform wingR = CreateWingPivot("Wing_R", go.transform, new Vector3(0.18f, 0.36f, -0.05f), new Vector3(0.46f, 0.24f, 1f), wingMat);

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
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache,
            List<DreamWorldWorldPresenter.BeeBinding> bindings)
        {
            var group = new GameObject("Friendly_Bees").transform;
            group.SetParent(parent, false);
            Material wingMat = CreateUnlitQuadMaterial(matCache, "M_DreamWing_Translucent", "T_DreamWing_Translucent.png", new Color(0.92f, 0.98f, 1f, 0.82f), true, false);
            Material swabStickMat = GetOrCreateEmissiveMaterial(matCache, "M_DreamSwabStick", new Color(0.74f, 0.90f, 1f, 1f), new Color(0.32f, 0.56f, 0.78f, 1f) * 0.45f);
            Material swabCottonMat = GetOrCreateEmissiveMaterial(matCache, "M_DreamSwabCotton", new Color(0.98f, 0.99f, 1f, 1f), new Color(0.86f, 0.94f, 1f, 1f) * 0.85f);

            for (int i = 0; i < layout.Bees.Count; i++)
            {
                DreamWorldBeeSpec b = layout.Bees[i];
                GameObject go = InstantiateHunyuanAsset("dw_bee", b.Id, group, meshCache, matCache);
                go.transform.position = DreamWorldCoordinates.ToWorldPoint(b.X, b.BaseY, 0f);
                go.transform.localScale = new Vector3(2.35f, 2.20f, 2.20f);
                // 3/4 view toward camera so the bee's friendly smiling face & cotton swab both read clearly
                go.transform.localRotation = Quaternion.Euler(0f, 68f, 0f);

                // Clean, unmistakable cotton swab in place of the stinger (Doc 06 §2.2 critical visual detail!)
                var swabRoot = new GameObject("CottonSwab_Stinger").transform;
                swabRoot.SetParent(go.transform, false);
                swabRoot.localPosition = new Vector3(0f, 0.20f, -0.44f);
                swabRoot.localRotation = Quaternion.Euler(-78f, 0f, 0f);

                var stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stick.name = "SwabStick";
                stick.transform.SetParent(swabRoot, false);
                stick.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                stick.transform.localScale = new Vector3(0.036f, 0.16f, 0.036f);
                Object.DestroyImmediate(stick.GetComponent<Collider>());
                stick.GetComponent<Renderer>().sharedMaterial = swabStickMat;

                var cottonTip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cottonTip.name = "SwabCottonTip";
                cottonTip.transform.SetParent(swabRoot, false);
                cottonTip.transform.localPosition = new Vector3(0f, 0.30f, 0f);
                cottonTip.transform.localScale = new Vector3(0.115f, 0.155f, 0.115f);
                Object.DestroyImmediate(cottonTip.GetComponent<Collider>());
                cottonTip.GetComponent<Renderer>().sharedMaterial = swabCottonMat;

                // Translucent animated bee wings
                Transform wingL = CreateWingPivot("BeeWing_L", go.transform, new Vector3(-0.14f, 0.44f, 0.04f), new Vector3(0.42f, 0.24f, 1f), wingMat);
                Transform wingR = CreateWingPivot("BeeWing_R", go.transform, new Vector3(0.14f, 0.44f, 0.04f), new Vector3(0.42f, 0.24f, 1f), wingMat);

                bindings.Add(new DreamWorldWorldPresenter.BeeBinding
                {
                    BeeIndex = i,
                    Root = go.transform,
                    WingLeft = wingL,
                    WingRight = wingR
                });
            }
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
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache,
            List<DreamWorldWorldPresenter.SpiderBinding> bindings)
        {
            var group = new GameObject("Web_Spiders").transform;
            group.SetParent(parent, false);
            Material eyeMat = GetOrCreateEmissiveMaterial(matCache, "M_DreamSpiderEyes", new Color(0.55f, 0.98f, 1f, 1f), new Color(0.38f, 0.95f, 1f, 1f) * 3.4f);

            for (int i = 0; i < layout.Spiders.Count; i++)
            {
                DreamWorldSpiderSpec s = layout.Spiders[i];
                DreamWorldClimberSpec web = layout.Climbers[s.ClimberIndex];
                GameObject go = InstantiateHunyuanAsset("dw_spider", s.Id, group, meshCache, matCache);
                go.transform.position = DreamWorldCoordinates.ToWorldPoint(web.BaseX, 320f, -0.12f);
                go.transform.localScale = new Vector3(1.48f, 1.48f, 1.48f);
                // 3/4 facing the camera so silhouette and glowing cyan eyes read immediately
                go.transform.localRotation = Quaternion.Euler(12f, 165f, 0f);

                // Two glowing cyan eyes (Doc 06 §2.2)
                for (int e = -1; e <= 1; e += 2)
                {
                    var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    eye.name = "GlowingEye_" + (e < 0 ? "L" : "R");
                    eye.transform.SetParent(go.transform, false);
                    eye.transform.localPosition = new Vector3(e * 0.085f, 0.30f, 0.34f);
                    eye.transform.localScale = Vector3.one * 0.075f;
                    Object.DestroyImmediate(eye.GetComponent<Collider>());
                    eye.GetComponent<Renderer>().sharedMaterial = eyeMat;
                }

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
                float worldX = DreamWorldCoordinates.ToWorldX(t.X);
                float upperBottomY = DreamWorldCoordinates.ToWorldY(t.CenterY - (t.Gap * 0.5f));
                float lowerTopY = DreamWorldCoordinates.ToWorldY(t.CenterY + (t.Gap * 0.5f));

                // Extended continuous upper branch reaching well past top camera edge
                GameObject upper = InstantiateHunyuanAsset("dw_thorn_branch", t.Id + "_Upper", group, meshCache, matCache);
                upper.transform.position = new Vector3(worldX, upperBottomY + 5.6f, 0f);
                upper.transform.localRotation = Quaternion.Euler(0f, (i % 2 == 0) ? 12f : 192f, -90f);
                upper.transform.localScale = new Vector3(11.4f, 3.3f, 3.0f);

                // Extended continuous lower branch reaching well into lower abyss fog
                GameObject lower = InstantiateHunyuanAsset("dw_thorn_branch", t.Id + "_Lower", group, meshCache, matCache);
                lower.transform.position = new Vector3(worldX, lowerTopY - 5.6f, 0f);
                lower.transform.localRotation = Quaternion.Euler(0f, (i % 2 == 0) ? 168f : -12f, 90f);
                lower.transform.localScale = new Vector3(11.4f, 3.3f, 3.0f);
            }
        }

        private static void BuildParallaxForestDecor(
            Transform parent,
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache)
        {
            var bgGroup = new GameObject("Background_Dream_Forest").transform;
            bgGroup.SetParent(parent, false);
            Material dandCardMat = CreateUnlitQuadMaterial(matCache, "M_DreamDandelion_Card", "T_DreamDandelion_Card.png", new Color(0.86f, 0.94f, 1f, 0.92f), true, false);
            Material fgDarkMat = CreateForegroundSilhouetteMaterial(matCache);

            // Clearing framing: grounded glowing mushrooms + 2.5D illustrated dandelion card
            PlaceBackgroundMesh(bgGroup, "dw_mushroom", "BG_Clearing_Mushroom_L", new Vector3(-2.6f, -0.55f, 3.4f), new Vector3(4.0f, 4.3f, 4.0f), 25f, meshCache, matCache);
            PlaceBackgroundMesh(bgGroup, "dw_mushroom", "BG_Clearing_Mushroom_R", new Vector3(3.3f, -0.45f, 2.9f), new Vector3(2.3f, 2.5f, 2.3f), -40f, meshCache, matCache);
            CreateNoShadowQuad("BG_Clearing_Dandelion_25D", bgGroup, new Vector3(5.8f, 3.2f, 8.5f), new Vector3(6.8f, 11.2f, 1f), dandCardMat);

            // Repeating deep background silhouettes grounded into the abyss fog (receiveShadows = false!)
            for (int x = 18; x <= 396; x += 18)
            {
                int kind = (x / 18) % 3;
                float z = 11f + ((x * 7) % 12);
                if (kind == 0)
                {
                    CreateNoShadowQuad($"BG_Dandelion25D_{x}", bgGroup, new Vector3(x, -0.4f, z), new Vector3(7.6f, 14.5f, 1f), dandCardMat);
                }
                else if (kind == 1)
                {
                    // Tall stem rooted well below the abyss fog line (-8.2m) so it never floats cut off in midair
                    PlaceBackgroundMesh(bgGroup, "dw_mushroom", $"BG_Mushroom_{x}", new Vector3(x, -8.2f, z), new Vector3(6.8f, 10.2f, 6.8f), (x * 29) % 360, meshCache, matCache);
                }
                else
                {
                    PlaceBackgroundMesh(bgGroup, "dw_floating_island", $"BG_Island_{x}", new Vector3(x, 3.4f + ((x * 3) % 4), z + 4f), new Vector3(8.0f, 7.2f, 6.5f), (x * 19) % 360, meshCache, matCache);
                }
            }

            // Dark desaturated foreground silhouettes (Z = -3.4) for true 3-plane 2.5D depth
            for (int x = 4; x <= 390; x += 22)
            {
                GameObject fg = InstantiateHunyuanAsset("dw_grass_stalk", $"FG_Silhouette_{x}", bgGroup, meshCache, matCache);
                fg.transform.position = new Vector3(x, -4.8f, -3.4f);
                fg.transform.localScale = new Vector3(3.1f, 4.2f, 3.1f);
                fg.transform.localRotation = Quaternion.Euler(0f, (x * 17) % 360, 0f);
                Renderer r = fg.GetComponent<Renderer>();
                if (r != null)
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
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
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

            var yunaSpriteGo = new GameObject("Yuna_Sprite");
            yunaSpriteGo.transform.SetParent(visualPivot, false);
            var yunaSr = yunaSpriteGo.AddComponent<SpriteRenderer>();
            yunaSr.sharedMaterial = moonlitSpriteMat;
            yunaSr.sortingOrder = 10;

            // Soft contact shadow directly beneath Yuna's feet
            GameObject contactShadow = CreateNoShadowQuad("Yuna_ContactShadow", playerGo.transform, new Vector3(0f, 0.03f, 0.06f), new Vector3(0.88f, 0.42f, 1f), contactShadowMat);
            contactShadow.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);

            // 3D Hunyuan glider leaf aligned above Yuna's raised hands
            GameObject gliderLeaf = InstantiateHunyuanAsset("dw_glider_leaf", "GliderLeaf_3D", playerGo.transform, meshCache, matCache);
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

            var profileTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Yuna/Joint/Runtime/Yuna_Profile_Runtime_v1.png");
            var blinkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Yuna/Joint/Runtime/Yuna_Blink_Runtime_v1.png");
            var runTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Yuna/Joint/Runtime/Yuna_Run_Atlas_Runtime_v1.png");
            var jumpTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Yuna/Joint/Runtime/Yuna_Jump_Atlas_Runtime_v1.png");
            var stumbleTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Yuna/Joint/Runtime/Yuna_Stumble_Atlas_Runtime_v1.png");
            var climbTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SpritesDir + "/Yuna_Climb_Pose.png");
            var glideTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SpritesDir + "/Yuna_Glide_Pose.png");
            var nandaSleepTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SpritesDir + "/Nanda_Sleeping_HumanScale.png");
            var nandaFallbackTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Nanda/Flight/Nanda_Flight_Atlas_v1.png");

            var ctrl = playerGo.AddComponent<DreamWorldPlayerController>();
            ctrl.Configure(
                yunaSr,
                visualPivot,
                contactShadow.transform,
                gliderLeaf.transform,
                nandaSr,
                nandaRoot,
                profileTex,
                blinkTex,
                runTex,
                jumpTex,
                stumbleTex,
                climbTex,
                glideTex,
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
            Shader painterly = Shader.Find("YunaLegend/ToyRoom_Painterly3D") ?? Shader.Find("Universal Render Pipeline/Lit");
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
                mat.SetColor("_BaseColor", Color.white);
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
            Shader spriteShader = Shader.Find("YunaLegend/DreamWorld_SpriteMoonlit") ?? Shader.Find("Sprites/Default");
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
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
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

        private static void EnsureDirectory(string assetRelativePath)
        {
            if (!Directory.Exists(assetRelativePath))
            {
                Directory.CreateDirectory(assetRelativePath);
            }
        }
    }
}
