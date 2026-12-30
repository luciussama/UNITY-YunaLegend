using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using YunaLegend.Picnic.Runtime;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.EditorScripts
{
    /// <summary>
    /// Builder v3: ritmo no pouso, palco escuro e placeholders substituiveis.
    /// </summary>
    public static class TheatreSceneBuilder
    {
        public const float RiggingTopY = 44.0f;
        public const string ScenePath = "Assets/Scenes/Theatre_Gameplay.unity";
        public const string YunaRigPrefabPath = "Assets/Art/Illustrated25D/Yuna/Rig2D/DarkRoom_YunaRig2D.prefab";
        public const string TheatreRigPartsFolder = "Assets/Art/Theatre/Resources/Theatre/YunaRig2D";
        private const string SpritesFolder = "Assets/Art/Theatre/Sprites";
        private const string MaterialsFolder = "Assets/Art/Theatre/Materials";

        private const float TableSurfaceNormalizedY = 0.65f;
        private const float BookTopNormalizedY = 0.96f;
        private const float BookBottomNormalizedY = 0.15f;

        private static readonly Color UpstageFurnitureTint = new Color(0.82f, 0.88f, 1.0f, 1.0f);
        private static readonly Vector3 CanonicalSpawnPosition = new Vector3(TheatreRhythmRoute.FirstJumpX, 7.90f, 0f);

        private static Font cachedFont;

        [MenuItem("YunaLegend/Fase 9 - Teatro/Reconstruir Cena (A Grande Peça)", false, 30)]
        public static void Build()
        {
            Directory.CreateDirectory(SpritesFolder);
            Directory.CreateDirectory(MaterialsFolder);
            ConfigureTheatreRigPartImporters();

            // Sprites pintados do banco de arte (carregados como estao, sem geracao procedural).
            Sprite backdropSprite = LoadRequiredPaintedSprite("backdrop.png");
            Sprite curtainSprite = LoadRequiredPaintedSprite("curtain.png");
            Sprite valanceSprite = LoadRequiredPaintedSprite("valance.png");
            Sprite floorSprite = LoadRequiredPaintedSprite("floor.png");
            Sprite audienceSprite = LoadRequiredPaintedSprite("audience.png");
            Sprite tableSprite = LoadRequiredPaintedSprite("table.png");
            Sprite bookSprite = LoadRequiredPaintedSprite("book.png");
            Sprite stepSprite = LoadRequiredPaintedSprite("step.png");
            Sprite cottageSprite = LoadRequiredPaintedSprite("cottage.png");
            Sprite actressBlueSprite = LoadRequiredPaintedSprite("actress_blue.png");
            Sprite actressGreenSprite = LoadRequiredPaintedSprite("actress_green.png");
            Sprite maestrinaSprite = LoadRequiredPaintedSprite("maestrina.png");

            // Apoios pintados da rota (v4.4 / v4.16): base por tipo + camada frontal de corrimao nos tipos com guarda-corpo.
            var supportSprites = new System.Collections.Generic.Dictionary<TheatreSupportKind, Sprite>();
            var supportRailingSprites = new System.Collections.Generic.Dictionary<TheatreSupportKind, Sprite>();
            foreach (TheatreSupportKind supportKind in new[]
            {
                TheatreSupportKind.Scaffold,
                TheatreSupportKind.Lantern,
                TheatreSupportKind.LightBox,
                TheatreSupportKind.SceneryBar,
                TheatreSupportKind.Spotlight,
                TheatreSupportKind.GridWalkway,
                TheatreSupportKind.GridDeck,
                TheatreSupportKind.RopeBar,
                TheatreSupportKind.Drum,
            })
            {
                TheatreSupportVisualSpec visualSpec = TheatreSupportVisualSpec.ForKind(supportKind);
                supportSprites[supportKind] = LoadRequiredPaintedSprite(visualSpec.BaseSpriteFileName);
                if (visualSpec.HasRailing)
                {
                    supportRailingSprites[supportKind] = LoadRequiredPaintedSprite(visualSpec.RailingSpriteFileName);
                }
            }
            Sprite actressBlueFacepalmSprite = LoadRequiredPaintedSprite("actress_blue_facepalm.png");
            Sprite actressGreenFacepalmSprite = LoadRequiredPaintedSprite("actress_green_facepalm.png");
            Sprite maestrinaFacepalmSprite = LoadRequiredPaintedSprite("maestrina_facepalm.png");

            // Efeitos de luz / utilitarios leves procedurais.
            Sprite pixelSprite = EnsureLightSprite("pixel.png", 4, 4, (x, y) => Color.white);
            Sprite spotSprite = EnsureLightSprite("spot.png", 128, 256, DrawSpotPixel);
            Sprite footlightSprite = EnsureLightSprite("footlight.png", 16, 16, DrawFootlightPixel);
            Sprite doorWedgeSprite = EnsureLightSprite("door_wedge.png", 128, 128, DrawDoorWedgePixel);
            Sprite herSpotConeSprite = EnsureLightSprite("her_spot_cone.png", 128, 256, DrawHerSpotConePixel);
            Sprite herSpotRingSprite = EnsureLightSprite("her_spot_ring.png", 128, 64, DrawHerSpotRingPixel);
            Sprite nandaSprite = LoadOptionalSprite("nanda.png");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildCamera();
            BuildSceneryAndStoryLayer(
                backdropSprite,
                curtainSprite,
                valanceSprite,
                spotSprite,
                pixelSprite,
                doorWedgeSprite,
                cottageSprite,
                actressBlueSprite,
                actressGreenSprite,
                maestrinaSprite,
                herSpotConeSprite,
                herSpotRingSprite,
                out Transform actressBluePivot,
                out Transform actressGreenPivot,
                out Transform maestrinaTransform,
                out SpriteRenderer herSpotConeRenderer,
                out SpriteRenderer herSpotRingRenderer,
                out SpriteRenderer frontSweepConeRenderer,
                out SpriteRenderer frontSweepPoolRenderer);

            BuildFloor(floorSprite);
            TheatreActOneController actOneController = BuildActOneController();
            BuildPlatforms(tableSprite, bookSprite, stepSprite, supportSprites, supportRailingSprites, actOneController, out TheatreDrumView[] drums);

            Transform audienceBand = BuildAudience(audienceSprite);
            Transform footlightsRoot = BuildFootlights(footlightSprite);

            TheatrePlayerController player = BuildYuna(actOneController);


            BuildUi(
                pixelSprite,
                player,
                out GameObject titleCard,
                out GameObject completionPanel);

            TheatreStageDirector director = BuildStageDirector(
                actOneController,
                player,
                audienceBand,
                footlightsRoot,
                completionPanel,
                titleCard,
                actressBluePivot,
                actressGreenPivot,
                maestrinaTransform,
                herSpotConeRenderer,
                herSpotRingRenderer,
                frontSweepConeRenderer,
                frontSweepPoolRenderer,
                drums);

            Camera.main.gameObject.AddComponent<TheatreMobileCamera>().Bind(player.transform);
            BuildExitZone(director);
            BuildRhythmPresentation(actOneController, player, director, pixelSprite, footlightSprite, herSpotRingSprite,
                actressBluePivot, actressGreenPivot, maestrinaTransform, audienceBand,
                actressBlueFacepalmSprite, actressGreenFacepalmSprite, maestrinaFacepalmSprite);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log("THEATRE_SCENE_BUILT " + ScenePath);
        }

        public static void BuildAllAndRefreshTitle()
        {
            Build();
            TitleScreenBuilder.Build();
        }

        public static void CaptureStageScreenshot()
        {
            string outPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "teatro-captura.png");

            EditorSceneManager.OpenScene(ScenePath);
            try
            {
                var cam = Camera.main ?? UnityEngine.Object.FindFirstObjectByType<Camera>();
                if (cam == null)
                {
                    throw new InvalidOperationException("Main Camera ausente em Theatre_Gameplay");
                }

                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                if (player != null)
                {
                    Vector3 groundedPos = player.transform.position;
                    groundedPos.y = 0.70f;
                    player.transform.position = groundedPos;
                    player.EnsureRigReady();
                    player.UpdateRigPose(0f);
                }

                var hud = UnityEngine.Object.FindFirstObjectByType<TheatreHudController>();
                if (hud != null)
                {
                    hud.RebuildControls();
                    if (hud.DirectionalPad != null)
                    {
                        TheatreHudController.ApplyFallbackReferencePlacement(
                            hud.DirectionalPad.GetComponent<RectTransform>(),
                            rightSide: false);
                    }

                    if (hud.JumpButton != null)
                    {
                        TheatreHudController.ApplyFallbackReferencePlacement(
                            hud.JumpButton.GetComponent<RectTransform>(),
                            rightSide: true);
                    }
                }

                var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
                if (canvas != null)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = cam;
                    canvas.planeDistance = 1f;
                    canvas.sortingOrder = 100;
                    Canvas.ForceUpdateCanvases();
                }

                const int width = 1920;
                const int height = 1080;
                var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                RenderTexture prevActive = RenderTexture.active;
                RenderTexture prevTarget = cam.targetTexture;
                try
                {
                    cam.targetTexture = rt;
                    cam.Render();

                    RenderTexture.active = rt;
                    var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(outPath, tex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(tex);
                }
                finally
                {
                    cam.targetTexture = prevTarget;
                    RenderTexture.active = prevActive;
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }

                Debug.Log("THEATRE_CAPTURE_OK " + outPath);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        public static void CaptureAllSupportLandingProofs()
        {
            string outDir = Path.GetFullPath("Evidence/teatro-ato1-v416/supports");
            Directory.CreateDirectory(outDir);

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                var cam = Camera.main ?? UnityEngine.Object.FindFirstObjectByType<Camera>();
                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                var darkness = GameObject.Find("StageDarkness");
                if (cam == null || player == null)
                {
                    throw new InvalidOperationException("Main Camera ou TheatrePlayerController ausente em Theatre_Gameplay");
                }

                // Disable darkness overlay only during temporary static contact inspection so every painted surface edge is 100% legible.
                if (darkness != null)
                {
                    darkness.SetActive(false);
                }

                var samples = new (int index, string slug)[]
                {
                    (0, "01-scaffold-0"),
                    (2, "01b-scaffold-2"),
                    (1, "02-lantern-1"),
                    (10, "03a-spotlight-10-neg29deg"),
                    (11, "03b-spotlight-11-0deg"),
                    (12, "03c-spotlight-12-pos29deg"),
                    (22, "03d-spotlight-22-pos35deg"),
                    (25, "04-lightbox-25"),
                    (26, "05-scenerybar-26"),
                    (45, "06-gridwalkway-45"),
                    (46, "07-griddeck-46"),
                    (60, "08-drum-60"),
                    (70, "09-ropebar-70"),
                };

                float savedOrtho = cam.orthographicSize;
                cam.orthographicSize = 2.15f;

                const int width = 1280;
                const int height = 960;
                var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                RenderTexture prevActive = RenderTexture.active;
                RenderTexture prevTarget = cam.targetTexture;

                try
                {
                    cam.targetTexture = rt;
                    for (int s = 0; s < samples.Length; s++)
                    {
                        int idx = samples[s].index;
                        float x = TheatreRhythmRoute.X(idx);
                        float top = TheatreRhythmRoute.Top(idx);

                        player.TeleportToCheckpoint(new Vector3(x, top + 0.70f, -0.10f));
                        typeof(TheatrePlayerController)
                            .GetProperty("IsGrounded")
                            ?.SetValue(player, true);
                        player.EnsureRigReady();
                        player.UpdateRigPose(0f);

                        Transform platform = GameObject.Find("Platforms").transform.GetChild(idx);
                        Transform railing = platform.Find("RailingVisual");
                        if (railing != null)
                        {
                            Vector3 rp = railing.position;
                            rp.z = -0.20f;
                            railing.position = rp;
                        }

                        cam.transform.position = new Vector3(x, top + 0.30f, -10f);
                        cam.Render();

                        RenderTexture.active = rt;
                        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                        tex.Apply();
                        File.WriteAllBytes(Path.Combine(outDir, samples[s].slug + ".png"), tex.EncodeToPNG());
                        UnityEngine.Object.DestroyImmediate(tex);
                    }
                }
                finally
                {
                    cam.orthographicSize = savedOrtho;
                    cam.targetTexture = prevTarget;
                    RenderTexture.active = prevActive;
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }

                Debug.Log("THEATRE_SUPPORT_PROOFS_OK " + outDir);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static void ConfigureTheatreRigPartImporters()
        {
            if (!Directory.Exists(TheatreRigPartsFolder))
            {
                throw new DirectoryNotFoundException("Pasta de pecas do rig do Teatro ausente: " + TheatreRigPartsFolder);
            }

            string[] pngFiles = Directory.GetFiles(TheatreRigPartsFolder, "*.png");
            for (int i = 0; i < pngFiles.Length; i++)
            {
                string assetPath = pngFiles[i].Replace("\\", "/");
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }

                if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    dirty = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }

                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }

                if (importer.npotScale != TextureImporterNPOTScale.None)
                {
                    importer.npotScale = TextureImporterNPOTScale.None;
                    dirty = true;
                }

                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void BuildCamera()
        {
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.02f, 0.05f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            cameraGo.transform.position = new Vector3(0f, 2.0f, -10f);
            cameraGo.AddComponent<AudioListener>();
        }

        private static void BuildSceneryAndStoryLayer(
            Sprite backdropSprite,
            Sprite curtainSprite,
            Sprite valanceSprite,
            Sprite spotSprite,
            Sprite pixelSprite,
            Sprite doorWedgeSprite,
            Sprite cottageSprite,
            Sprite actressBlueSprite,
            Sprite actressGreenSprite,
            Sprite maestrinaSprite,
            Sprite herSpotConeSprite,
            Sprite herSpotRingSprite,
            out Transform actressBluePivot,
            out Transform actressGreenPivot,
            out Transform maestrinaTransform,
            out SpriteRenderer herSpotConeRenderer,
            out SpriteRenderer herSpotRingRenderer,
            out SpriteRenderer frontSweepConeRenderer,
            out SpriteRenderer frontSweepPoolRenderer)
        {
            var sceneryRoot = new GameObject("StageScenery").transform;

            // The illuminated play exists only beneath the initial rigging.
            var backdrop = CreateSpriteGo("Backdrop", sceneryRoot, backdropSprite, -10, new Vector3(0f, 2.3f, 0f));
            FitSpriteWorldSize(backdrop, backdropSprite, 24f, 12.8f);
            var backdropTop = CreateSpriteGo("BackdropTop", sceneryRoot, backdropSprite, -10, new Vector3(0f, 15.1f, 0f));
            FitSpriteWorldSize(backdropTop, backdropSprite, 24f, 12.8f);
            backdropTop.GetComponent<SpriteRenderer>().color = new Color(0.45f, 0.43f, 0.52f, 1f);

            const float cottageHeight = 5.6f;
            float cottageWidth = FitAspectWidth(cottageSprite, cottageHeight);
            var cottage = CreateSpriteGo("Cottage", sceneryRoot, cottageSprite, -6, new Vector3(-5.6f, cottageHeight * 0.5f, 0f));
            FitSpriteWorldSize(cottage, cottageSprite, cottageWidth, cottageHeight);

            BuildAjarEntranceDoor(sceneryRoot, pixelSprite, doorWedgeSprite);

            var leftCurtain = CreateSpriteGo("Curtain_Left", sceneryRoot, curtainSprite, -2, new Vector3(-11f, 2.3f, 0f));
            FitSpriteWorldSize(leftCurtain, curtainSprite, 2.6f, 12.8f);

            var rightCurtain = CreateSpriteGo("Curtain_Right", sceneryRoot, curtainSprite, -2, new Vector3(11f, 2.3f, 0f));
            FitSpriteWorldSize(rightCurtain, curtainSprite, 2.6f, 12.8f, flipX: true);

            var valance = CreateSpriteGo("Valance", sceneryRoot, valanceSprite, -1, new Vector3(0f, 7.4f, 0f));
            FitSpriteWorldSize(valance, valanceSprite, 24f, 2.4f);

            actressBluePivot = CreateFootPivotedActor("Actress_Blue", sceneryRoot, actressBlueSprite, x: -2.1f, height: 1.55f, sortingOrder: 4);
            actressGreenPivot = CreateFootPivotedActor("Actress_Green", sceneryRoot, actressGreenSprite, x: 0.7f, height: 1.55f, sortingOrder: 4);

            var spotLeft = CreateSpriteGo("Spotlight_Left", sceneryRoot, spotSprite, 5, new Vector3(-5.0f, 6.4f, 0f));
            FitSpriteWorldSize(spotLeft, spotSprite, 2.8f, 7.2f);
            spotLeft.transform.localRotation = Quaternion.Euler(0f, 0f, 16f);

            var spotRight = CreateSpriteGo("Spotlight_Right", sceneryRoot, spotSprite, 5, new Vector3(2.8f, 6.4f, 0f));
            FitSpriteWorldSize(spotRight, spotSprite, 2.8f, 7.2f);
            spotRight.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);

            // O lugar dela na zona de saida (cone + anel pulsando a cada batida).
            // v4.2: o lugar dela é a última plataforma da rota longa, junto à
            // zona de saída — não mais o canto do palco.
            float herSpotX = TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds).X + 0.5f;
            float herSpotTop = TheatreCurtainSlide.StageFloorY;
            var herSpotRoot = new GameObject("HerSpot").transform;
            herSpotRoot.SetParent(sceneryRoot, false);
            herSpotRoot.position = new Vector3(herSpotX, herSpotTop, 0f);

            var coneGo = CreateSpriteGo("HerSpot_Cone", herSpotRoot, herSpotConeSprite, TheatreStageLightSpec.LightOrder, new Vector3(herSpotX, herSpotTop + 3.10f, 0f));
            FitSpriteWorldSize(coneGo, herSpotConeSprite, 2.4f * TheatreStageLightSpec.HerSpotRadiusMultiplier, 6.2f);
            herSpotConeRenderer = coneGo.GetComponent<SpriteRenderer>();
            herSpotConeRenderer.color = new Color(TheatreStageLightSpec.WarmRed, TheatreStageLightSpec.WarmGreen, TheatreStageLightSpec.WarmBlue, 0.94f);

            var ringGo = CreateSpriteGo("HerSpot_Ring", herSpotRoot, herSpotRingSprite, TheatreStageLightSpec.LightOrder, new Vector3(herSpotX, herSpotTop + 0.05f, 0f));
            FitSpriteWorldSize(ringGo, herSpotRingSprite, 1.95f * TheatreStageLightSpec.HerSpotRadiusMultiplier, 0.50f * TheatreStageLightSpec.HerSpotRadiusMultiplier);
            herSpotRingRenderer = ringGo.GetComponent<SpriteRenderer>();
            herSpotRingRenderer.color = new Color(TheatreStageLightSpec.WarmRed, TheatreStageLightSpec.WarmGreen, TheatreStageLightSpec.WarmBlue, 1f);

            // Facho de luz frontal varrendo o chao diante da casinha a cada 8 batidas (reaproveita spot.png + anel de piso quente, sem colisor).
            var sweepRoot = new GameObject("FrontSweepBeam").transform;
            sweepRoot.SetParent(sceneryRoot, false);
            sweepRoot.position = new Vector3(TheatreActOneClockRules.DefaultSweepStartX, 0f, 0f);

            float beamWidth = TheatreActOneClockRules.DefaultSweepHalfWidth * 2f;
            var sweepConeGo = CreateSpriteGo(
                "FrontSweep_Cone",
                sweepRoot,
                spotSprite,
                8,
                new Vector3(TheatreActOneClockRules.DefaultSweepStartX, 3.20f, 0f));
            FitSpriteWorldSize(sweepConeGo, spotSprite, beamWidth * 1.15f, 6.6f);
            frontSweepConeRenderer = sweepConeGo.GetComponent<SpriteRenderer>();
            frontSweepConeRenderer.color = new Color(1f, 0.89f, 0.58f, 0f);

            var sweepPoolGo = CreateSpriteGo(
                "FrontSweep_Pool",
                sweepRoot,
                herSpotRingSprite,
                8,
                new Vector3(TheatreActOneClockRules.DefaultSweepStartX, -0.04f, 0f));
            FitSpriteWorldSize(sweepPoolGo, herSpotRingSprite, beamWidth, 0.52f);
            frontSweepPoolRenderer = sweepPoolGo.GetComponent<SpriteRenderer>();
            frontSweepPoolRenderer.color = new Color(1f, 0.91f, 0.62f, 0f);

            // Maestrina na beira frontal do palco.
            const float maestrinaHeight = 2.6f;
            const float maestrinaBaseY = -0.55f;
            float maestrinaWidth = FitAspectWidth(maestrinaSprite, maestrinaHeight);
            var maestrinaGo = CreateSpriteGo(
                "Maestrina",
                sceneryRoot,
                maestrinaSprite,
                15,
                new Vector3(10.5f, maestrinaBaseY + (maestrinaHeight * 0.5f), 0f));
            FitSpriteWorldSize(maestrinaGo, maestrinaSprite, maestrinaWidth, maestrinaHeight);
            maestrinaTransform = maestrinaGo.transform;
        }

        private static void BuildAjarEntranceDoor(Transform parent, Sprite pixelSprite, Sprite doorWedgeSprite)
        {
            var doorRoot = new GameObject("EntranceDoor").transform;
            doorRoot.SetParent(parent, false);
            doorRoot.position = new Vector3(-11.35f, 0f, 0f);

            var frameGo = CreateSpriteGo("EntranceDoor_Frame", doorRoot, pixelSprite, -1, new Vector3(-11.32f, 1.38f, 0f));
            frameGo.GetComponent<SpriteRenderer>().color = new Color(0.08f, 0.05f, 0.10f, 1f);
            FitSpriteWorldSize(frameGo, pixelSprite, 0.96f, 2.76f);

            var slitGlowGo = CreateSpriteGo("EntranceDoor_Slit", doorRoot, pixelSprite, 0, new Vector3(-10.96f, 1.33f, 0f));
            slitGlowGo.GetComponent<SpriteRenderer>().color = new Color(1f, 0.90f, 0.62f, 0.96f);
            FitSpriteWorldSize(slitGlowGo, pixelSprite, 0.22f, 2.58f);

            var leafGo = CreateSpriteGo("EntranceDoor_Leaf", doorRoot, pixelSprite, 0, new Vector3(-11.42f, 1.35f, 0f));
            leafGo.GetComponent<SpriteRenderer>().color = new Color(0.18f, 0.11f, 0.14f, 1f);
            FitSpriteWorldSize(leafGo, pixelSprite, 0.68f, 2.66f);

            var wedgeGo = CreateSpriteGo("EntranceDoor_LightWedge", doorRoot, doorWedgeSprite, 1, new Vector3(-9.75f, 1.30f, 0f));
            FitSpriteWorldSize(wedgeGo, doorWedgeSprite, 2.30f, 2.60f);
        }

        private static Transform CreateFootPivotedActor(
            string name,
            Transform parent,
            Sprite sprite,
            float x,
            float height,
            int sortingOrder)
        {
            var pivotGo = new GameObject(name);
            pivotGo.transform.SetParent(parent, false);
            pivotGo.transform.position = new Vector3(x, 0f, 0f);

            float width = FitAspectWidth(sprite, height);
            var visualGo = CreateSpriteGo(name + "_Visual", pivotGo.transform, sprite, sortingOrder, new Vector3(x, height * 0.5f, 0f));
            FitSpriteWorldSize(visualGo, sprite, width, height);

            return pivotGo.transform;
        }

        private static float FitAspectWidth(Sprite sprite, float targetHeight)
        {
            if (sprite == null || sprite.bounds.size.y <= 0.0001f)
            {
                return targetHeight;
            }

            return targetHeight * (sprite.bounds.size.x / sprite.bounds.size.y);
        }

        private static void BuildFloor(Sprite floorSprite)
        {
            var floorGo = new GameObject("StageFloor");
            floorGo.transform.position = new Vector3(0f, -0.6f, 0f);
            var collider = floorGo.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(24f, 1.2f);
            const float floorVisualHeight = 1.6f;
            var visualGo = CreateSpriteGo("Floor_Visual", floorGo.transform, floorSprite, 0,
                new Vector3(0f, -floorVisualHeight * 0.5f, 0f));
            FitSpriteWorldSize(visualGo, floorSprite, 24f, floorVisualHeight);
            var arrival = new GameObject("CurtainArrivalStage");
            arrival.transform.position = new Vector3(TheatreCurtainSlide.EndX, TheatreCurtainSlide.StageFloorY - 0.6f, 0f);
            var arrivalCollider = arrival.AddComponent<BoxCollider2D>();
            arrivalCollider.size = collider.size;
            var arrivalVisual = CreateSpriteGo("ArrivalFloorVisual", arrival.transform, floorSprite, 15,
                new Vector3(TheatreCurtainSlide.EndX, TheatreCurtainSlide.StageFloorY - floorVisualHeight * 0.5f, 0f));
            FitSpriteWorldSize(arrivalVisual, floorSprite, 24f, floorVisualHeight);
        }

        private static void BuildPlatforms(
            Sprite tableSprite,
            Sprite bookSprite,
            Sprite stepSprite,
            System.Collections.Generic.IDictionary<TheatreSupportKind, Sprite> supportSprites,
            System.Collections.Generic.IDictionary<TheatreSupportKind, Sprite> supportRailingSprites,
            TheatreActOneController actOne,
            out TheatreDrumView[] drums)
        {
            var drumViews = new System.Collections.Generic.List<TheatreDrumView>();
            var root = new GameObject("Platforms").transform;

            Sprite pixel = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesFolder + "/pixel.png");
            for (int i = 0; i < TheatreRhythmRoute.Count; i++)
            {
                TheatreSupportKind kind = TheatreRhythmRoute.Kind(i);
                float x = TheatreRhythmRoute.X(i);
                float top = TheatreRhythmRoute.Top(i);
                float width = TheatreRhythmRoute.SupportWidth(i);
                var platform = new GameObject(kind + "Placeholder_" + i);
                platform.transform.SetParent(root, false);
                platform.transform.position = new Vector3(x, top - 0.14f, 0f);
                supportRailingSprites.TryGetValue(kind, out Sprite railingSprite);
                BuildSupportVisual(kind, platform.transform, platform.transform,
                    pixel, x, top, width, supportSprites[kind], railingSprite);
                if (kind == TheatreSupportKind.Spotlight)
                {
                    TheatreStageLightInstaller.Install(platform.transform, i, actOne, pixel);
                }
                if (TheatreRhythmRoute.IsDrum(i))
                {
                    var drum = platform.transform.Find("Visual").gameObject.AddComponent<TheatreDrumView>();
                    drum.Bind(i);
                    drumViews.Add(drum);
                }
                var box = platform.AddComponent<BoxCollider2D>();
                box.size = new Vector2(width, 0.28f);
                AttachOneWayPlatformEffector(platform, box);
                if (TheatreRhythmRoute.IsMoving(i))
                {
                    platform.AddComponent<TheatreMovingSupportView>().Bind(i, actOne);
                }
            }
            TheatreStageLightInstaller.InstallRigLights(actOne, pixel, supportSprites[TheatreSupportKind.Spotlight]);
            BuildCurtain(pixel);
            drums = drumViews.ToArray();
        }

        private static void BuildCurtain(Sprite pixel)
        {
            const string texturePath = SpritesFolder + "/theatre_curtain_velvet.png";
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.textureType = TextureImporterType.Default;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            const string materialPath = MaterialsFolder + "/TheatreCurtainVelvet.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            const string meshPath = MaterialsFolder + "/TheatreCurtainCloth.asset";
            Mesh generated = TheatreCurtainView.CreateClothMesh();
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = generated;
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            else
            {
                EditorUtility.CopySerialized(generated, mesh);
                UnityEngine.Object.DestroyImmediate(generated);
                EditorUtility.SetDirty(mesh);
            }
            var root = new GameObject("CurtainSlide");
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 13;
            root.AddComponent<TheatreCurtainView>();
            Sprite topSprite = LoadRequiredPaintedSprite("theatre_curtain_top_rope.png");
            var topImporter = (TextureImporter)AssetImporter.GetAtPath(SpritesFolder + "/theatre_curtain_top_rope.png");
            topImporter.wrapModeU = TextureWrapMode.Repeat;
            topImporter.SaveAndReimport();
            const string topMaterialPath = MaterialsFolder + "/TheatreCurtainFoldedRope.mat";
            Material topMaterial = AssetDatabase.LoadAssetAtPath<Material>(topMaterialPath);
            if (topMaterial == null)
            {
                topMaterial = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(topMaterial, topMaterialPath);
            }
            topMaterial.mainTexture = topSprite.texture;
            EditorUtility.SetDirty(topMaterial);
            const string topMeshPath = MaterialsFolder + "/TheatreCurtainFoldedRope.asset";
            Mesh topGenerated = TheatreCurtainView.CreateTopMesh();
            Mesh topMesh = AssetDatabase.LoadAssetAtPath<Mesh>(topMeshPath);
            if (topMesh == null)
            {
                topMesh = topGenerated;
                AssetDatabase.CreateAsset(topMesh, topMeshPath);
            }
            else
            {
                EditorUtility.CopySerialized(topGenerated, topMesh);
                UnityEngine.Object.DestroyImmediate(topGenerated);
                EditorUtility.SetDirty(topMesh);
            }
            var border = new GameObject("FoldedGoldenRope", typeof(MeshFilter), typeof(MeshRenderer));
            border.transform.SetParent(root.transform, false);
            border.GetComponent<MeshFilter>().sharedMesh = topMesh;
            border.GetComponent<MeshRenderer>().sharedMaterial = topMaterial;
            border.GetComponent<MeshRenderer>().sortingOrder = 14;
            var start = TheatreCurtainSlide.AtParameter(0f);
            var end = TheatreCurtainSlide.AtParameter(1f);
            int cables = Mathf.CeilToInt((end.X - start.X) / 4f);
            for (int i = 0; i <= cables; i++)
            {
                var sample = TheatreCurtainSlide.AtParameter(i / (float)cables);
                AddSupportRope(root.transform, pixel, sample.X, sample.Y);
            }
            AssetDatabase.SaveAssets();
        }

        private static void AddSlab(Transform parent, string name, Sprite pixel, int sorting, float centerX, float centerY, float width, float height, Color color, float rotationZ = 0f)
        {
            var go = CreateSpriteGo(name, parent, pixel, sorting, new Vector3(centerX, centerY, 0f));
            FitSpriteWorldSize(go, pixel, width, height);
            go.GetComponent<SpriteRenderer>().color = color;
            if (rotationZ != 0f)
            {
                go.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            }
        }

        private static void AddSupportRope(Transform root, Sprite pixel, float x, float top)
        {
            float length = RiggingTopY - top;
            var rope = CreateSpriteGo("SuspensionRopePlaceholder", root, pixel, 11, new Vector3(x, top + length * 0.5f, 0f));
            FitSpriteWorldSize(rope, pixel, .035f, length);
            rope.GetComponent<SpriteRenderer>().color = new Color(.45f, .39f, .26f);
            rope.AddComponent<TheatreSuspensionView>().Bind(root, new Vector3(x, top, 0f), RiggingTopY);
        }

        // Visuais pintados por tipo de apoio (v4.4 / v4.16): apoios com corrimao
        // desenham estrutura+tampo atras da Yuna (sortingOrder=9) e o corrimao em
        // camada frontal separada (sortingOrder=12), com o tampo alinhado a top.
        private static void BuildSupportVisual(
            TheatreSupportKind kind,
            Transform platform,
            Transform root,
            Sprite pixel,
            float x,
            float top,
            float width,
            Sprite sprite,
            Sprite railingSprite)
        {
            TheatreSupportVisualSpec spec = TheatreSupportVisualSpec.ForKind(kind);
            float visualWidth = Mathf.Min(width, spec.WidthCap);
            Vector3 visualCenter = new Vector3(x, spec.ResolveVisualCenterY(top), 0f);
            var go = CreateSpriteGo("Visual", platform, sprite, spec.BaseSortingOrder, visualCenter);
            FitSpriteWorldSize(go, sprite, visualWidth, spec.Height);
            if (spec.HasRailing && railingSprite != null)
            {
                var railingGo = CreateSpriteGo("RailingVisual", platform, railingSprite, spec.RailingSortingOrder, visualCenter);
                FitSpriteWorldSize(railingGo, railingSprite, visualWidth, spec.Height);
            }

            if (kind == TheatreSupportKind.Spotlight)
            {
                AddSupportRope(root, pixel, x, top + (spec.TopInset * spec.Height));
                return;
            }

            AddSupportRope(root, pixel, x - (visualWidth * spec.RopeSpread), top);
            AddSupportRope(root, pixel, x + (visualWidth * spec.RopeSpread), top);
        }

        private static void CreateTable(string name, Transform parent, Sprite sprite, float centerX, float topY)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(centerX, topY * 0.5f, 0f);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(2.6f, 0.22f);
            box.offset = new Vector2(0f, (topY * 0.5f) - 0.11f);
            AttachOneWayPlatformEffector(go, box);

            float visualHeight = topY / TableSurfaceNormalizedY;
            var visualGo = CreateSpriteGo(name + "_Visual", go.transform, sprite, 1, new Vector3(centerX, visualHeight * 0.5f, 0f));
            visualGo.GetComponent<SpriteRenderer>().color = UpstageFurnitureTint;
            FitSpriteWorldSize(visualGo, sprite, 2.6f, visualHeight);
        }

        private static void CreateBookStackStage(
            string name,
            Transform parent,
            Sprite bookSprite,
            Vector2 colliderCenter,
            Vector2 colliderSize,
            int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(colliderCenter.x, colliderCenter.y, 0f);

            float colliderTop = colliderCenter.y + (colliderSize.y * 0.5f);
            const float slabThickness = 0.18f;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(colliderSize.x, slabThickness);
            box.offset = new Vector2(0f, (colliderSize.y * 0.5f) - (slabThickness * 0.5f));
            AttachOneWayPlatformEffector(go, box);

            float bodySpanNorm = BookTopNormalizedY - BookBottomNormalizedY;
            float visualHeight = colliderSize.y / bodySpanNorm;
            float visualCenterY = colliderTop - ((BookTopNormalizedY - 0.5f) * visualHeight);

            var visualGo = CreateSpriteGo(name + "_Visual", go.transform, bookSprite, sortingOrder, new Vector3(colliderCenter.x, visualCenterY, 0f));
            visualGo.GetComponent<SpriteRenderer>().color = UpstageFurnitureTint;
            FitSpriteWorldSize(visualGo, bookSprite, colliderSize.x, visualHeight);
        }

        private static void CreateStepCollider(string name, Transform parent, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);

            const float slabThickness = 0.20f;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(size.x, slabThickness);
            box.offset = new Vector2(0f, (size.y * 0.5f) - (slabThickness * 0.5f));
            AttachOneWayPlatformEffector(go, box);
        }

        private static void AttachOneWayPlatformEffector(GameObject go, BoxCollider2D box)
        {
            box.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.useOneWayGrouping = true;
            effector.surfaceArc = 160f;
            effector.useSideFriction = false;
            effector.useSideBounce = false;
        }

        private static Transform BuildAudience(Sprite audienceSprite)
        {
            const float audienceWidth = 24f;
            const float audienceHeight = 3.4f;
            var audienceGo = CreateSpriteGo("Audience", null, audienceSprite, 6, new Vector3(0f, -3.0f, 0f));
            FitSpriteWorldSize(audienceGo, audienceSprite, audienceWidth, audienceHeight);
            return audienceGo.transform;
        }

        private static Transform BuildFootlights(Sprite footlightSprite)
        {
            var footlightsRoot = new GameObject("FootlightsRoot").transform;
            const int count = 8;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(-10f, 10f, i / (float)(count - 1));
                var lightGo = CreateSpriteGo("Footlight_" + i, footlightsRoot, footlightSprite, 21, new Vector3(x, 0.12f, 0f));
                FitSpriteWorldSize(lightGo, footlightSprite, 0.29f, 0.29f);
            }

            return footlightsRoot;
        }

        private static TheatrePlayerController BuildYuna(TheatreActOneController actOneController)
        {
            GameObject rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(YunaRigPrefabPath);
            if (rigPrefab == null)
            {
                throw new InvalidOperationException("Rig 2D da Yuna nao encontrado em " + YunaRigPrefabPath);
            }

            var yunaGo = new GameObject("Yuna");
            yunaGo.transform.position = CanonicalSpawnPosition;

            var rb = yunaGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var capsule = yunaGo.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.62f, 1.5f);
            capsule.offset = new Vector2(0f, 0.05f);

            var rigInstance = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, yunaGo.transform);
            rigInstance.transform.localPosition = new Vector3(0f, -0.70f, 0f);
            rigInstance.transform.localRotation = Quaternion.identity;
            rigInstance.transform.localScale = Vector3.one * 1.28f;

            var rigView = rigInstance.GetComponent<PicnicYunaRigView>();

            var hangingVisual = CreateSpriteGo("CurtainHangingPose", yunaGo.transform,
                LoadRequiredPaintedSprite("yuna_slide_hanging.png", preserveImportSettings: true), 20, CanonicalSpawnPosition);
            hangingVisual.GetComponent<SpriteRenderer>().enabled = false;
            var curtainPose = yunaGo.AddComponent<TheatreCurtainPoseView>();
            curtainPose.Bind(rigView, hangingVisual.GetComponent<SpriteRenderer>());

            var controller = yunaGo.AddComponent<TheatrePlayerController>();
            var so = new SerializedObject(controller);
            so.FindProperty("respawnPoint").vector3Value = CanonicalSpawnPosition;
            Collider2D[] supports = GameObject.Find("Platforms").GetComponentsInChildren<Collider2D>();
            var supportArray = so.FindProperty("routeSupports");
            supportArray.arraySize = supports.Length;
            for (int i = 0; i < supports.Length; i++)
            {
                supportArray.GetArrayElementAtIndex(i).objectReferenceValue = supports[i];
            }
            so.FindProperty("rigView").objectReferenceValue = rigView;
            so.FindProperty("curtainPose").objectReferenceValue = curtainPose;
            so.FindProperty("rigResourceRoot").stringValue = TheatrePlayerController.TheatreRigResourceRoot;
            so.FindProperty("actOne").objectReferenceValue = actOneController;
            so.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        private static void BuildNanda(Sprite nandaSprite)
        {
            var nandaGo = CreateSpriteGo("Nanda", null, nandaSprite, 11, new Vector3(-9.9f, 2.2f, 0f));
            FitSpriteWorldSize(nandaGo, nandaSprite, 0.48f, 0.48f);
        }

        private static TheatreActOneController BuildActOneController()
        {
            var actGo = new GameObject("TheatreActOne");
            var audioSource = actGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;

            var lowPass = actGo.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = TheatreActOneController.OpenLowPassCutoffHz;
            lowPass.enabled = false;
            lowPass.lowpassResonanceQ = 1f;

            var controller = actGo.AddComponent<TheatreActOneController>();

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("musicSource").objectReferenceValue = audioSource;
            serialized.FindProperty("lowPassFilter").objectReferenceValue = lowPass;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        private static TheatreStageDirector BuildStageDirector(
            TheatreActOneController actOne,
            TheatrePlayerController player,
            Transform audienceRoot,
            Transform footlightsRoot,
            GameObject completionPanel,
            GameObject titleCard,
            Transform actressBlue,
            Transform actressGreen,
            Transform maestrina,
            SpriteRenderer herSpotCone,
            SpriteRenderer herSpotRing,
            SpriteRenderer frontSweepCone,
            SpriteRenderer frontSweepPool,
            TheatreDrumView[] drums)
        {
            var go = new GameObject("StageDirector");
            var director = go.AddComponent<TheatreStageDirector>();

            var so = new SerializedObject(director);
            so.FindProperty("actOne").objectReferenceValue = actOne;
            so.FindProperty("player").objectReferenceValue = player;
            so.FindProperty("audienceRoot").objectReferenceValue = audienceRoot;
            so.FindProperty("footlightsRoot").objectReferenceValue = footlightsRoot;
            so.FindProperty("completionPanel").objectReferenceValue = completionPanel;
            so.FindProperty("titleCard").objectReferenceValue = titleCard;
            so.FindProperty("actressBlue").objectReferenceValue = actressBlue;
            so.FindProperty("actressGreen").objectReferenceValue = actressGreen;
            so.FindProperty("maestrina").objectReferenceValue = maestrina;
            so.FindProperty("herSpotCone").objectReferenceValue = herSpotCone;
            so.FindProperty("herSpotRing").objectReferenceValue = herSpotRing;
            so.FindProperty("frontSweepCone").objectReferenceValue = frontSweepCone;
            so.FindProperty("frontSweepPool").objectReferenceValue = frontSweepPool;
            var drumArray = so.FindProperty("drums");
            drumArray.arraySize = drums.Length;
            for (int i = 0; i < drums.Length; i++)
            {
                drumArray.GetArrayElementAtIndex(i).objectReferenceValue = drums[i];
            }
            so.FindProperty("musicCheckpointPosition").vector3Value = CanonicalSpawnPosition;
            so.ApplyModifiedPropertiesWithoutUndo();

            return director;
        }

        private static void BuildExitZone(TheatreStageDirector director)
        {
            var exitGo = new GameObject("ExitZone");
            var end = TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds);
            exitGo.transform.position = new Vector3(end.X + 0.5f, TheatreCurtainSlide.StageFloorY + 1.3f, 0f);

            var box = exitGo.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.2f, 2.6f);

            var zone = exitGo.AddComponent<TheatreExitZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("director").objectReferenceValue = director;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildRhythmPresentation(
            TheatreActOneController act, TheatrePlayerController player, TheatreStageDirector director,
            Sprite pixel, Sprite orb, Sprite ring, Transform blue, Transform green, Transform conductor, Transform audience,
            Sprite blueFacepalm, Sprite greenFacepalm, Sprite conductorFacepalm)
        {
            var root = new GameObject("RhythmPresentation");
            var fairy = CreateSpriteGo("FairyVisual", root.transform, orb, 95, CanonicalSpawnPosition + Vector3.up);
            FitSpriteWorldSize(fairy, orb, 0.28f, 0.28f);
            fairy.AddComponent<TheatreFairyView>().Bind(player.transform, act);
            var halo = CreateSpriteGo("FairyHalo", fairy.transform, orb, 89, fairy.transform.position);
            FitSpriteWorldSize(halo, orb, 3.4f, 3.4f);
            halo.GetComponent<SpriteRenderer>().color = new Color(0.2f, 0.55f, 1f, 0.12f);
            // v4.2: a penumbra cobre a rota longa inteira, não só o palco inicial.
            float darknessCenterX = (TheatreRhythmRoute.X(0) + TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds).X) * 0.5f;
            float darknessWidth = TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds).X - TheatreRhythmRoute.X(0) + 40f;
            var overlay = CreateSpriteGo("StageDarkness", root.transform, pixel, TheatreStageLightSpec.DarknessOrder, new Vector3(darknessCenterX, 4f, 0f));
            FitSpriteWorldSize(overlay, pixel, darknessWidth, 34f);
            Shader shader = Shader.Find("YunaLegend/TheatreDarkness");
            if (shader == null || ShaderUtil.ShaderHasError(shader))
            {
                throw new InvalidOperationException("TheatreDarkness shader missing or invalid");
            }
            string materialPath = MaterialsFolder + "/TheatreDarkness.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            overlay.GetComponent<SpriteRenderer>().sharedMaterial = material;
            var rings = Array.Empty<SpriteRenderer>();
            root.AddComponent<TheatreRhythmLighting>().Bind(act, player.transform, fairy.transform,
                overlay.GetComponent<SpriteRenderer>(), rings);

            var actors = new[] { blue, green, conductor };
            // v4.3: sprites dedicados de facepalm (arte aprovada pelo
            // Sérgio), montados exatamente sobre o sprite normal de cada
            // ator — mesma posição do visual e mesma altura. Na interrupção
            // o normal some e o facepalm aparece.
            var actorHeights = new[] { 1.55f, 1.55f, 2.6f };
            var facepalmSprites = new[] { blueFacepalm, greenFacepalm, conductorFacepalm };
            // Direção da reverência: azul olha para a direita (-1); verde e
            // maestrina olham para a esquerda (+1).
            var bowDirections = new[] { -1f, 1f, 1f };
            var reactions = new TheatreFacepalmView[actors.Length];
            for (int i = 0; i < actors.Length; i++)
            {
                SpriteRenderer actorRenderer = actors[i].GetComponentInChildren<SpriteRenderer>();
                var poseGo = CreateSpriteGo("FacepalmPose", actors[i], facepalmSprites[i], 20,
                    actorRenderer.transform.position);
                FitSpriteWorldSize(poseGo, facepalmSprites[i],
                    FitAspectWidth(facepalmSprites[i], actorHeights[i]), actorHeights[i]);
                // Maestrina's parent already carries the normal sprite's scale.
                // Preserve the intended world size of its replacement pose.
                Vector3 parentScale = actors[i].lossyScale;
                Vector3 poseScale = poseGo.transform.localScale;
                poseGo.transform.localScale = new Vector3(
                    poseScale.x / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                    poseScale.y / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
                    poseScale.z);
                var pose = poseGo.GetComponent<SpriteRenderer>();
                pose.enabled = false;
                reactions[i] = actors[i].gameObject.AddComponent<TheatreFacepalmView>();
                reactions[i].Bind(actors[i], pose, actorRenderer, bowDirections[i]);
            }
            var so = new SerializedObject(director);
            var array = so.FindProperty("reactions");
            array.arraySize = reactions.Length;
            for (int i = 0; i < reactions.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = reactions[i];
            }
            foreach (string slot in new[] { "plof", "vaia" })
            {
                var sound = new GameObject(slot);
                sound.transform.SetParent(root.transform, false);
                var source = sound.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.volume = 1f;
                source.clip = Resources.Load<AudioClip>("TheatreAudio/" + slot + "-placeholder");
                so.FindProperty(slot).objectReferenceValue = source;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildUi(
            Sprite pixelSprite,
            TheatrePlayerController player,
            out GameObject titleCardGo,
            out GameObject completionPanelGo)
        {
            var canvasGo = new GameObject("TheatreUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(TheatreHudController));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            Transform root = canvasGo.transform;

            titleCardGo = CreateUiPanel(
                "TitleCard",
                root,
                pixelSprite,
                new Color(0.08f, 0.03f, 0.06f, 0.84f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -36f),
                new Vector2(820f, 96f));
            CreateUiLabel("TitleText", titleCardGo.transform, "Ato I — Chegada Atrasada", 42, Color.white);
            titleCardGo.SetActive(true);

            completionPanelGo = CreateUiPanel(
                "CompletionPanel",
                root,
                pixelSprite,
                new Color(0.06f, 0.02f, 0.05f, 0.90f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(860f, 140f));
            CreateUiLabel("CompletionText", completionPanelGo.transform, "Fim do Ato I — ela chegou!", 40, Color.white);
            completionPanelGo.SetActive(false);

            var hud = canvasGo.GetComponent<TheatreHudController>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("player").objectReferenceValue = player;
            hudSo.ApplyModifiedPropertiesWithoutUndo();
            hud.RebuildControls();
        }

        private static GameObject CreateUiPanel(
            string name,
            Transform parent,
            Sprite sprite,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;

            return go;
        }

        private static Text CreateUiLabel(string name, Transform parent, string content, int fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(16f, 8f);
            rect.offsetMax = new Vector2(-16f, -8f);

            var text = go.GetComponent<Text>();
            text.font = GetUiFont();
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;

            return text;
        }

        private static GameObject CreateSpriteGo(string name, Transform parent, Sprite sprite, int sortingOrder, Vector3 position)
        {
            var go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            Material dedicatedMat = GetOrCreateSpriteMaterial(sprite);
            if (dedicatedMat != null)
            {
                sr.sharedMaterial = dedicatedMat;
            }

            return go;
        }

        private static Material GetOrCreateSpriteMaterial(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null)
            {
                return null;
            }

            string spritePath = AssetDatabase.GetAssetPath(sprite);
            string baseName = string.IsNullOrEmpty(spritePath)
                ? sprite.name
                : Path.GetFileNameWithoutExtension(spritePath);
            string matPath = MaterialsFolder + "/Theatre_" + baseName + ".mat";

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                return null;
            }

            if (mat == null)
            {
                mat = new Material(shader)
                {
                    name = "Theatre_" + baseName,
                    mainTexture = sprite.texture
                };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                bool dirty = false;
                if (mat.shader != shader)
                {
                    mat.shader = shader;
                    dirty = true;
                }

                if (mat.mainTexture != sprite.texture)
                {
                    mat.mainTexture = sprite.texture;
                    dirty = true;
                }

                if (dirty)
                {
                    EditorUtility.SetDirty(mat);
                }
            }

            return mat;
        }

        private static void FitSpriteWorldSize(GameObject go, Sprite sprite, float targetWidth, float targetHeight, bool flipX = false)
        {
            if (go == null || sprite == null)
            {
                return;
            }

            Vector3 bounds = sprite.bounds.size;
            float sx = bounds.x > 0.0001f ? targetWidth / bounds.x : 1f;
            float sy = bounds.y > 0.0001f ? targetHeight / bounds.y : 1f;
            if (flipX)
            {
                sx = -sx;
            }

            go.transform.localScale = new Vector3(sx, sy, 1f);
        }

        private static Font GetUiFont()
        {
            if (cachedFont != null)
            {
                return cachedFont;
            }

            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (cachedFont == null)
            {
                cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
            }

            return cachedFont;
        }

        private static Sprite LoadRequiredPaintedSprite(string fileName, bool preserveImportSettings = false)
        {
            string assetPath = SpritesFolder + "/" + fileName;
            if (!File.Exists(assetPath))
            {
                throw new FileNotFoundException("Sprite pintado obrigatorio do Teatro nao encontrado: " + assetPath, assetPath);
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            if (!preserveImportSettings)
            {
                ConfigureSpriteImporter(assetPath, TextureWrapMode.Clamp, minMaxSize: 2048);
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                throw new InvalidOperationException("Falha ao carregar Sprite importado em: " + assetPath);
            }

            return sprite;
        }

        private static Sprite LoadOptionalSprite(string fileName)
        {
            string assetPath = SpritesFolder + "/" + fileName;
            if (!File.Exists(assetPath))
            {
                return null;
            }

            ConfigureSpriteImporter(assetPath, TextureWrapMode.Clamp, minMaxSize: 512);
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite EnsureLightSprite(
            string fileName,
            int width,
            int height,
            Func<int, int, Color> pixelFunc)
        {
            string assetPath = SpritesFolder + "/" + fileName;

            if (!File.Exists(assetPath))
            {
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var pixels = new Color[width * height];
                for (int y = 0; y < height; y++)
                {
                    int row = y * width;
                    for (int x = 0; x < width; x++)
                    {
                        pixels[row + x] = pixelFunc(x, y);
                    }
                }

                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(assetPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            ConfigureSpriteImporter(assetPath, TextureWrapMode.Clamp, minMaxSize: 512);
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void ConfigureSpriteImporter(string assetPath, TextureWrapMode wrapMode, int minMaxSize)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool dirty = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }

            if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f)
            {
                importer.spritePixelsPerUnit = 100f;
                dirty = true;
            }

            if (importer.maxTextureSize < minMaxSize)
            {
                importer.maxTextureSize = minMaxSize;
                dirty = true;
            }

            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                dirty = true;
            }

            if (importer.wrapMode != wrapMode)
            {
                importer.wrapMode = wrapMode;
                dirty = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static Color DrawSpotPixel(int x, int y)
        {
            float v = y / 255f;
            float halfWidth = Mathf.Lerp(62f, 18f, v);
            float dist = Mathf.Abs(x - 64f);
            if (dist >= halfWidth)
            {
                return Color.clear;
            }

            float lateral = 1f - Mathf.SmoothStep(0.35f, 1f, dist / halfWidth);
            float alpha = (70f / 255f) * v * lateral;
            Color beam = Hex("#FFF2B0");
            return new Color(beam.r, beam.g, beam.b, alpha);
        }

        private static Color DrawDoorWedgePixel(int x, int y)
        {
            float u = x / 127f;
            float v = y / 127f;
            float topEdge = Mathf.Lerp(0.98f, 0.42f, u);
            if (v > topEdge)
            {
                return Color.clear;
            }

            float verticalSoft = 1f - Mathf.SmoothStep(topEdge * 0.65f, topEdge, v);
            float horizontalFade = Mathf.Pow(1f - u, 1.35f);
            float alpha = 0.72f * horizontalFade * verticalSoft;
            Color warm = Hex("#FFE29A");
            return new Color(warm.r, warm.g, warm.b, alpha);
        }

        private static Color DrawHerSpotConePixel(int x, int y)
        {
            float v = y / 255f;
            float halfWidth = Mathf.Lerp(54f, 18f, v);
            float dist = Mathf.Abs(x - 63.5f);
            if (dist >= halfWidth)
            {
                return Color.clear;
            }

            float lateral = 1f - Mathf.SmoothStep(0.15f, 1f, dist / halfWidth);
            float vertical = Mathf.Lerp(0.95f, 0.50f, v);
            float alpha = 0.76f * lateral * vertical;
            Color warm = Hex("#FFF2BE");
            return new Color(warm.r, warm.g, warm.b, alpha);
        }

        private static Color DrawHerSpotRingPixel(int x, int y)
        {
            float nx = (x - 63.5f) / 60f;
            float ny = (y - 31.5f) / 28f;
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            if (r > 1f)
            {
                return Color.clear;
            }

            float ring = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.13f, 2f));
            float innerPool = 0.38f * (1f - Mathf.SmoothStep(0f, 0.85f, r));
            float alpha = Mathf.Clamp01(ring * 0.92f + innerPool);
            Color warm = Color.Lerp(Hex("#FFD97D"), Hex("#FFFBE0"), ring);
            return new Color(warm.r, warm.g, warm.b, alpha);
        }

        private static Color DrawFootlightPixel(int x, int y)
        {
            float dx = x - 7.5f;
            float dy = y - 7.5f;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            if (dist > 7.5f)
            {
                return Color.clear;
            }

            Color c = Hex("#FFE9A8");
            float alpha = dist <= 3.5f ? 1f : Mathf.Pow(1f - ((dist - 3.5f) / 4f), 1.4f);
            return new Color(c.r, c.g, c.b, alpha);
        }

        private static Color Hex(string html)
        {
            if (ColorUtility.TryParseHtmlString(html, out Color c))
            {
                return c;
            }

            return Color.magenta;
        }
    }
}
