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
    /// Construtor da cena DreamWorld_Gameplay.unity (Fase 5 - O Jardim dos Sonhos)
    /// com assets 3D gerados no Hunyuan3D e personagem 2D Yuna/Nanda animadas pela Unity.
    /// </summary>
    public static class DreamWorldSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/DreamWorld_Gameplay.unity";
        private const string MeshesDir = "Assets/Art/DreamWorld/Meshes";
        private const string TexturesDir = "Assets/Art/DreamWorld/Textures";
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

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var meshCache = new Dictionary<string, Mesh>();
            var matCache = new Dictionary<string, Material>();

            ConfigureNocturnalAtmosphere();
            CreateMoonlightAndFill();
            CreatePostProcessVolume();

            Camera mainCam = CreateMainCamera(out DreamWorldCameraController camCtrl);
            Transform moonRoot = CreateGiantMoonAndHalo(matCache);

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
            CreateBioluminescentSpores(envRoot.transform);

            DreamWorldPlayerController playerCtrl = CreatePlayerAndSleepingNanda(meshCache, matCache);

            var presenterGo = new GameObject("DreamWorld_WorldPresenter");
            var presenter = presenterGo.AddComponent<DreamWorldWorldPresenter>();
            presenter.Configure(
                climberBindings.ToArray(),
                beetleBindings.ToArray(),
                beeBindings.ToArray(),
                spiderBindings.ToArray(),
                glowBindings.ToArray(),
                moonRoot,
                mainCam.transform);

            var hudGo = new GameObject("DreamWorld_HUD");
            var hudCtrl = hudGo.AddComponent<DreamWorldHudController>();

            var inputGo = new GameObject("DreamWorld_Input");
            var inputAdapter = inputGo.AddComponent<DreamWorldInputAdapter>();

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var bootstrapGo = new GameObject("DreamWorld_Bootstrap");
            var bootstrap = bootstrapGo.AddComponent<DreamWorldStageBootstrap>();
            bootstrap.Configure(inputAdapter, playerCtrl, presenter, camCtrl, hudCtrl);

            // Position preview pose at clearing opening for Editor / capture readiness
            var previewSim = new DreamWorldSimulation(false, false);
            playerCtrl.UpdatePlayer(previewSim, 0f);
            presenter.UpdateWorld(previewSim);
            camCtrl.SnapTo(previewSim);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[DreamWorldSceneBuilder] Cena construida com sucesso em: " + ScenePath);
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

            // 1. Opening clearing with Yuna + human-scale sleeping Nanda
            var simOpening = new DreamWorldSimulation(false, false);
            player.UpdatePlayer(simOpening, 0f);
            presenter.UpdateWorld(simOpening);
            CaptureShot(cam, new Vector3(0.8f, 1.55f, -9.2f), Quaternion.Euler(4f, 1.5f, 0f), "01_clearing_opening.png");

            // 2. Section 1: Giant swaying grass stalks
            var simGrass = new DreamWorldSimulation(false, true);
            simGrass.Step(new DreamWorldInput(0f, 0f, false), 1.4f);
            presenter.UpdateWorld(simGrass);
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(1510f, 410f, 0f);
            CaptureShot(cam, new Vector3(17.5f, 2.2f, -12.0f), Quaternion.Euler(3f, 2f, 0f), "02_grass_stalks.png");

            // 3. Section 3: Flying transport beetles
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(14100f, 540f, 0f);
            CaptureShot(cam, new Vector3(143.5f, 1.4f, -12.5f), Quaternion.Euler(3f, 2f, 0f), "03_beetles_drift.png");

            // 4. Section 4: Friendly bees with cotton swabs
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(23510f, 500f, 0f);
            CaptureShot(cam, new Vector3(237.8f, 1.4f, -11.5f), Quaternion.Euler(3f, 2f, 0f), "04_friendly_bees.png");

            // 5. Section 5: Spider webs and patrolling spiders
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(26420f, 360f, 0f);
            CaptureShot(cam, new Vector3(267.5f, 2.4f, -12.0f), Quaternion.Euler(3f, 2f, 0f), "05_spider_webs.png");

            // 6. Section 6: Leaf Glider corridor between thorny branches
            player.transform.position = DreamWorldCoordinates.ToWorldPoint(29320f, 380f, 0f);
            Transform gliderLeaf = player.transform.Find("GliderLeaf_3D");
            if (gliderLeaf != null)
            {
                gliderLeaf.gameObject.SetActive(true);
                gliderLeaf.localPosition = new Vector3(0.08f, 1.55f, 0f);
                gliderLeaf.localRotation = Quaternion.Euler(0f, 90f, 8f);
            }

            CaptureShot(cam, new Vector3(297.2f, 2.4f, -13.5f), Quaternion.Euler(3f, 3f, 0f), "06_leaf_glider_thorns.png");
            Debug.Log("[DreamWorldSceneBuilder] 6 evidencias visuais salvas em " + EvidenceDir);
        }

        private static void CaptureShot(Camera cam, Vector3 pos, Quaternion rot, string fileName)
        {
            const int width = 1280;
            const int height = 720;

            cam.transform.position = pos;
            cam.transform.rotation = rot;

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

        private static void ConfigureNocturnalAtmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.25f, 0.44f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.19f, 0.30f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.08f, 0.14f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.09f, 0.19f, 1f);
            RenderSettings.fogDensity = 0.017f;
        }

        private static void CreateMoonlightAndFill()
        {
            var moonLightGo = new GameObject("Directional_Moonlight");
            var moonLight = moonLightGo.AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.color = new Color(0.68f, 0.82f, 1.0f, 1f);
            moonLight.intensity = 1.65f;
            moonLight.shadows = LightShadows.Soft;
            moonLightGo.transform.rotation = Quaternion.Euler(34f, -28f, 0f);

            var fillGo = new GameObject("Directional_BiolumFill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.32f, 0.78f, 0.74f, 1f);
            fill.intensity = 0.55f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(-18f, 145f, 0f);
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

            bloom.threshold.Override(0.88f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.68f);

            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }

            vignette.color.Override(new Color(0.02f, 0.04f, 0.10f, 1f));
            vignette.intensity.Override(0.28f);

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
            cam.backgroundColor = new Color(0.04f, 0.07f, 0.16f, 1f);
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

        private static Transform CreateGiantMoonAndHalo(Dictionary<string, Material> matCache)
        {
            var root = new GameObject("DreamWorld_GiantMoon").transform;
            root.position = new Vector3(8f, 8.5f, 36f);

            var moonSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moonSphere.name = "MoonDisc";
            moonSphere.transform.SetParent(root, false);
            moonSphere.transform.localScale = new Vector3(11.5f, 11.5f, 2.2f);
            Object.DestroyImmediate(moonSphere.GetComponent<Collider>());
            moonSphere.GetComponent<Renderer>().sharedMaterial = GetOrCreateEmissiveMaterial(
                matCache,
                "M_DreamMoon",
                new Color(0.84f, 0.92f, 1.0f, 1f),
                new Color(0.75f, 0.88f, 1.0f, 1f) * 1.9f);

            var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            halo.name = "MoonHalo";
            halo.transform.SetParent(root, false);
            halo.transform.localPosition = new Vector3(0f, 0f, 2.5f);
            halo.transform.localScale = new Vector3(19f, 19f, 1f);
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.GetComponent<Renderer>().sharedMaterial = GetOrCreateEmissiveMaterial(
                matCache,
                "M_DreamMoonHalo",
                new Color(0.24f, 0.42f, 0.72f, 0.35f),
                new Color(0.22f, 0.46f, 0.82f, 1f) * 0.7f);

            return root;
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
                    go.transform.position = new Vector3(centerX, topY - 1.4f, 0f);
                    go.transform.localScale = new Vector3(widthM * 1.15f, 2.2f, 5.5f);
                }
                else if (p.Kind == DreamWorldPlatformKind.TakeoffBranch)
                {
                    go.transform.position = new Vector3(centerX, topY - 0.85f, 0f);
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = new Vector3(widthM * 1.15f, 2.2f, 2.2f);
                }
                else
                {
                    go.transform.position = new Vector3(centerX, topY - 0.72f, 0f);
                    go.transform.localScale = new Vector3(widthM * 1.05f, 1.35f, 2.6f);
                }

                if (p.CheckpointIndex >= 0)
                {
                    var lightGo = new GameObject("CheckpointGlow_" + p.CheckpointIndex);
                    lightGo.transform.SetParent(go.transform, false);
                    lightGo.transform.position = new Vector3(centerX, topY + 0.7f, -0.8f);
                    var light = lightGo.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(0.42f, 0.90f, 1.0f, 1f);
                    light.range = 6.5f;
                    light.intensity = 0.55f;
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
            Material silkMat = GetOrCreateEmissiveMaterial(
                matCache,
                "M_DreamWebSilk",
                new Color(0.86f, 0.94f, 1f, 1f),
                new Color(0.65f, 0.85f, 1f, 1f) * 1.25f);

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
                    stalk.transform.localPosition = Vector3.zero;
                    stalk.transform.localScale = new Vector3(heightM * 0.95f, heightM * 1.05f, heightM * 0.95f);
                    stalk.transform.localRotation = Quaternion.Euler(0f, (i * 37f) % 360f, 0f);
                }
                else
                {
                    var strand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    strand.name = c.Id + "_Silk";
                    strand.transform.SetParent(pivot.transform, false);
                    strand.transform.localPosition = new Vector3(0f, heightM * 0.5f, 0f);
                    strand.transform.localScale = new Vector3(0.055f, heightM * 0.5f, 0.055f);
                    Object.DestroyImmediate(strand.GetComponent<Collider>());
                    strand.GetComponent<Renderer>().sharedMaterial = silkMat;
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

            for (int i = 0; i < layout.Beetles.Count; i++)
            {
                DreamWorldBeetleSpec b = layout.Beetles[i];
                GameObject go = InstantiateHunyuanAsset("dw_beetle", b.Id, group, meshCache, matCache);
                go.transform.position = DreamWorldCoordinates.ToWorldPoint(b.StartX, b.StartY, 0f);
                go.transform.localScale = new Vector3(2.25f, 1.95f, 2.15f);
                go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                bindings.Add(new DreamWorldWorldPresenter.BeetleBinding
                {
                    BeetleIndex = i,
                    Root = go.transform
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

            for (int i = 0; i < layout.Bees.Count; i++)
            {
                DreamWorldBeeSpec b = layout.Bees[i];
                GameObject go = InstantiateHunyuanAsset("dw_bee", b.Id, group, meshCache, matCache);
                go.transform.position = DreamWorldCoordinates.ToWorldPoint(b.X, b.BaseY, 0f);
                go.transform.localScale = new Vector3(2.1f, 2.0f, 2.0f);
                go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                bindings.Add(new DreamWorldWorldPresenter.BeeBinding
                {
                    BeeIndex = i,
                    Root = go.transform
                });
            }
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

            for (int i = 0; i < layout.Spiders.Count; i++)
            {
                DreamWorldSpiderSpec s = layout.Spiders[i];
                DreamWorldClimberSpec web = layout.Climbers[s.ClimberIndex];
                GameObject go = InstantiateHunyuanAsset("dw_spider", s.Id, group, meshCache, matCache);
                go.transform.position = DreamWorldCoordinates.ToWorldPoint(web.BaseX, 320f, -0.15f);
                go.transform.localScale = new Vector3(1.35f, 1.35f, 1.35f);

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

                // Upper branch hanging down from above (long axis of dw_thorn_branch is X)
                GameObject upper = InstantiateHunyuanAsset("dw_thorn_branch", t.Id + "_Upper", group, meshCache, matCache);
                upper.transform.position = new Vector3(worldX, upperBottomY + 3.4f, 0f);
                upper.transform.localRotation = Quaternion.Euler(0f, (i % 2 == 0) ? 10f : 190f, -90f);
                upper.transform.localScale = new Vector3(6.8f, 3.2f, 3.0f);

                // Lower branch rising from below
                GameObject lower = InstantiateHunyuanAsset("dw_thorn_branch", t.Id + "_Lower", group, meshCache, matCache);
                lower.transform.position = new Vector3(worldX, lowerTopY - 3.4f, 0f);
                lower.transform.localRotation = Quaternion.Euler(0f, (i % 2 == 0) ? 170f : -10f, 90f);
                lower.transform.localScale = new Vector3(6.8f, 3.2f, 3.0f);
            }
        }

        private static void BuildParallaxForestDecor(
            Transform parent,
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache)
        {
            var bgGroup = new GameObject("Background_Dream_Forest").transform;
            bgGroup.SetParent(parent, false);

            // Clearing hero framing: giant glowing mushrooms and dandelions around X = -4..28m
            PlaceDecor(bgGroup, "dw_mushroom", "BG_Clearing_Mushroom_L", new Vector3(-2.8f, -0.4f, 3.6f), new Vector3(4.2f, 4.5f, 4.2f), 25f, meshCache, matCache);
            PlaceDecor(bgGroup, "dw_dandelion", "BG_Clearing_Dandelion_R", new Vector3(5.6f, -1.2f, 5.2f), new Vector3(7.5f, 9.2f, 7.5f), -18f, meshCache, matCache);
            PlaceDecor(bgGroup, "dw_mushroom", "BG_Clearing_Mushroom_R", new Vector3(3.2f, -0.3f, 2.8f), new Vector3(2.4f, 2.6f, 2.4f), -40f, meshCache, matCache);
            PlaceDecor(bgGroup, "dw_floating_island", "BG_Clearing_Island", new Vector3(11.5f, 3.8f, 14f), new Vector3(8.5f, 7.5f, 7.0f), 12f, meshCache, matCache);

            // Repeating deep background silhouettes along the entire 400m journey
            for (int x = 14; x <= 395; x += 14)
            {
                int kind = (x / 14) % 3;
                float z = 6.5f + ((x * 7) % 14);
                float y = kind == 2 ? (1.8f + ((x * 3) % 5)) : -3.8f;
                string asset = kind == 0 ? "dw_dandelion" : (kind == 1 ? "dw_mushroom" : "dw_floating_island");
                float scale = kind == 0 ? 11.5f : (kind == 1 ? 6.8f : 9.2f);
                PlaceDecor(bgGroup, asset, $"BG_{asset}_{x}", new Vector3(x, y, z), new Vector3(scale, scale, scale), (x * 29) % 360, meshCache, matCache);
            }

            // Subtle dark foreground grass silhouettes for 2.5D depth
            for (int x = 2; x <= 390; x += 18)
            {
                PlaceDecor(bgGroup, "dw_grass_stalk", $"FG_Silhouette_{x}", new Vector3(x, -4.6f, -3.2f), new Vector3(3.2f, 4.4f, 3.2f), (x * 17) % 360, meshCache, matCache);
            }
        }

        private static void PlaceDecor(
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
        }

        private static void CreateBioluminescentSpores(Transform parent)
        {
            var go = new GameObject("DreamWorld_BioluminescentSpores");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(18f, 3f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.startLifetime = 8f;
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new Color(0.55f, 0.92f, 1.0f, 0.72f);
            main.maxParticles = 240;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 24f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(42f, 14f, 8f);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                string matPath = MaterialsDir + "/M_DreamSpore_Particle.mat";
                Material sporeMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (sporeMat == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Universal Render Pipeline/Unlit")
                        ?? Shader.Find("Sprites/Default");
                    sporeMat = new Material(shader);
                    sporeMat.SetColor("_BaseColor", new Color(0.62f, 0.95f, 1f, 0.85f));
                    AssetDatabase.CreateAsset(sporeMat, matPath);
                }

                psr.sharedMaterial = sporeMat;
            }
        }

        private static DreamWorldPlayerController CreatePlayerAndSleepingNanda(
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache)
        {
            var playerGo = new GameObject("Yuna_2D_Player");
            var visualPivot = new GameObject("Yuna_VisualPivot").transform;
            visualPivot.SetParent(playerGo.transform, false);

            var yunaSpriteGo = new GameObject("Yuna_Sprite");
            yunaSpriteGo.transform.SetParent(visualPivot, false);
            var yunaSr = yunaSpriteGo.AddComponent<SpriteRenderer>();
            yunaSr.sortingOrder = 10;

            // 3D Hunyuan glider leaf held above Yuna's head during Leaf Glider phase
            GameObject gliderLeaf = InstantiateHunyuanAsset("dw_glider_leaf", "GliderLeaf_3D", playerGo.transform, meshCache, matCache);
            gliderLeaf.transform.localPosition = new Vector3(0.08f, 1.55f, 0f);
            gliderLeaf.transform.localScale = new Vector3(2.2f, 1.5f, 1.7f);
            gliderLeaf.SetActive(false);

            // Human-scale 2D sleeping Nanda in the initial clearing (behind Yuna at X = 40 -> 0.4m)
            var nandaRoot = new GameObject("Nanda_2D_Sleeping_HumanScale").transform;
            nandaRoot.position = DreamWorldCoordinates.ToWorldPoint(40f, 592f, 0.22f);
            var nandaSpriteGo = new GameObject("Nanda_Sprite");
            nandaSpriteGo.transform.SetParent(nandaRoot, false);
            nandaSpriteGo.transform.localRotation = Quaternion.Euler(0f, 0f, 82f);
            nandaSpriteGo.transform.localPosition = new Vector3(0.45f, 0.22f, 0f);
            var nandaSr = nandaSpriteGo.AddComponent<SpriteRenderer>();
            nandaSr.sortingOrder = 9;

            var profileTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Yuna/Joint/Runtime/Yuna_Profile_Runtime_v1.png");
            var blinkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Yuna/Joint/Runtime/Yuna_Blink_Runtime_v1.png");
            var runTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Yuna/Joint/Runtime/Yuna_Run_Atlas_Runtime_v1.png");
            var jumpTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Yuna/Joint/Runtime/Yuna_Jump_Atlas_Runtime_v1.png");
            var stumbleTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Yuna/Joint/Runtime/Yuna_Stumble_Atlas_Runtime_v1.png");
            var nandaTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Illustrated25D/Nanda/Flight/Nanda_Flight_Atlas_v1.png");

            var ctrl = playerGo.AddComponent<DreamWorldPlayerController>();
            ctrl.Configure(
                yunaSr,
                visualPivot,
                gliderLeaf.transform,
                nandaSr,
                nandaRoot,
                profileTex,
                blinkTex,
                runTex,
                jumpTex,
                stumbleTex,
                nandaTex);

            return ctrl;
        }

        private static GameObject InstantiateHunyuanAsset(
            string assetName,
            string instanceName,
            Transform parent,
            Dictionary<string, Mesh> meshCache,
            Dictionary<string, Material> matCache)
        {
            Mesh mesh = LoadHunyuanMesh(assetName, meshCache);
            Material mat = LoadOrCreateHunyuanMaterial(assetName, matCache);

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

        private static Material LoadOrCreateHunyuanMaterial(string assetName, Dictionary<string, Material> cache)
        {
            if (cache.TryGetValue(assetName, out Material cached) && cached != null)
            {
                return cached;
            }

            string matPath = MaterialsDir + "/M_" + assetName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            string texPath = TexturesDir + "/T_" + assetName + "_Albedo.png";
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetColor("_BaseColor", Color.white);
            }

            mat.SetFloat("_Smoothness", 0.28f);
            mat.SetFloat("_Metallic", 0.04f);

            if (assetName == "dw_mushroom" || assetName == "dw_dandelion")
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.16f, 0.42f, 0.56f, 1f) * 0.55f);
            }

            EditorUtility.SetDirty(mat);
            cache[assetName] = mat;
            return mat;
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
