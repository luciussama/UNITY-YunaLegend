using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.EditorScripts
{
    /// <summary>
    /// Constroi a cena jogavel do Ato I da fase do Teatro ("A Grande Peça")
    /// com estetica de teatro de papel (recortes planos gerados por codigo em
    /// Assets/Art/Theatre/Sprites/), palco lateral de 24 unidades, Yuna 2D,
    /// musica automatica na grade oficial e controles teclado + touch.
    /// </summary>
    public static class TheatreSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Theatre_Gameplay.unity";
        private const string SpritesFolder = "Assets/Art/Theatre/Sprites";

        private static Font cachedFont;

        [MenuItem("YunaLegend/Fase 9 - Teatro/Reconstruir Cena (A Grande Peça)", false, 30)]
        public static void Build()
        {
            Directory.CreateDirectory(SpritesFolder);

            Sprite pixelSprite = SaveSprite("pixel.png", 4, 4, (x, y) => Color.white);
            Sprite curtainSprite = SaveSprite("curtain.png", 128, 256, DrawCurtainPixel);
            Sprite valanceSprite = SaveSprite("valance.png", 256, 64, DrawValancePixel);
            Sprite backdropSprite = EnsureBackdropSprite();
            Sprite floorSprite = SaveSprite("floor.png", 128, 64, DrawFloorPixel, TextureWrapMode.Repeat);
            Sprite audienceHeadSprite = SaveSprite("audience_head.png", 64, 64, DrawAudienceHeadPixel);
            Sprite tableSprite = SaveSprite("table.png", 128, 64, DrawTablePixel);
            Sprite bookRedSprite = SaveSprite("book.png", 64, 48, (x, y) => DrawBookPixel(x, y, 64, 48, Hex("#B03A2E")));
            Sprite bookBlueSprite = SaveSprite("book_blue.png", 64, 48, (x, y) => DrawBookPixel(x, y, 64, 48, Hex("#2E5FA3")));
            Sprite bookGreenSprite = SaveSprite("book_green.png", 64, 48, (x, y) => DrawBookPixel(x, y, 64, 48, Hex("#3F9E4D")));
            Sprite stepSprite = SaveSprite("step.png", 64, 64, DrawStepPixel);
            Sprite spotSprite = SaveSprite("spot.png", 128, 256, DrawSpotPixel);
            Sprite doorGlowSprite = SaveSprite("door_glow.png", 64, 128, DrawDoorGlowPixel);
            Sprite nandaSprite = SaveSprite("nanda.png", 32, 32, DrawNandaPixel);
            Sprite footlightSprite = SaveSprite("footlight.png", 16, 16, DrawFootlightPixel);
            Sprite yunaSprite = SaveSprite("yuna.png", 64, 96, DrawYunaPixel);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildCamera();
            BuildBackdropAndCurtains(backdropSprite, curtainSprite, valanceSprite, spotSprite, doorGlowSprite);
            BuildFloor(floorSprite);
            BuildPlatforms(tableSprite, bookRedSprite, bookBlueSprite, bookGreenSprite, stepSprite);

            Transform audienceRoot = BuildAudience(pixelSprite, audienceHeadSprite);
            Transform footlightsRoot = BuildFootlights(footlightSprite);

            TheatrePlayerController player = BuildYuna(yunaSprite);
            BuildNanda(nandaSprite);

            TheatreActOneController actOneController = BuildActOneController();

            BuildUi(
                pixelSprite,
                player,
                out GameObject titleCard,
                out GameObject completionPanel);

            TheatreStageDirector director = BuildStageDirector(
                actOneController,
                audienceRoot,
                footlightsRoot,
                completionPanel,
                titleCard);

            BuildExitZone(director);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log("THEATRE_SCENE_BUILT " + ScenePath);
        }

        public static void BuildAllAndRefreshTitle()
        {
            Build();
            TitleScreenBuilder.Build();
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

        private static void BuildBackdropAndCurtains(
            Sprite backdropSprite,
            Sprite curtainSprite,
            Sprite valanceSprite,
            Sprite spotSprite,
            Sprite doorGlowSprite)
        {
            var sceneryRoot = new GameObject("StageScenery").transform;

            var backdrop = CreateSpriteGo("Backdrop", sceneryRoot, backdropSprite, -10, new Vector3(0f, 4.4f, 0f));
            backdrop.transform.localScale = new Vector3(24f / 2.56f, 10f / 2.56f, 1f);

            var entranceDoor = CreateSpriteGo("EntranceDoorGlow", sceneryRoot, doorGlowSprite, -5, new Vector3(-11.0f, 1.3f, 0f));
            entranceDoor.transform.localScale = new Vector3(1.4f / 0.64f, 2.6f / 1.28f, 1f);

            var exitDoor = CreateSpriteGo("ExitDoorGlow", sceneryRoot, doorGlowSprite, -5, new Vector3(11.2f, 1.3f, 0f));
            exitDoor.transform.localScale = new Vector3(1.4f / 0.64f, 2.6f / 1.28f, 1f);

            var leftCurtain = CreateSpriteGo("Curtain_Left", sceneryRoot, curtainSprite, -2, new Vector3(-11.6f, 3.4f, 0f));
            leftCurtain.transform.localScale = new Vector3(1.25f, 7f / 2.56f, 1f);

            var rightCurtain = CreateSpriteGo("Curtain_Right", sceneryRoot, curtainSprite, -2, new Vector3(11.6f, 3.4f, 0f));
            rightCurtain.transform.localScale = new Vector3(-1.25f, 7f / 2.56f, 1f);

            var valance = CreateSpriteGo("Valance", sceneryRoot, valanceSprite, -2, new Vector3(0f, 6.9f, 0f));
            valance.transform.localScale = new Vector3(24f / 2.56f, 1.8f, 1f);

            var spotLeft = CreateSpriteGo("Spotlight_Left", sceneryRoot, spotSprite, 5, new Vector3(-6f, 6.4f, 0f));
            spotLeft.transform.localScale = new Vector3(2.2f, 2.8f, 1f);
            spotLeft.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);

            var spotRight = CreateSpriteGo("Spotlight_Right", sceneryRoot, spotSprite, 5, new Vector3(6f, 6.4f, 0f));
            spotRight.transform.localScale = new Vector3(2.2f, 2.8f, 1f);
            spotRight.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        }

        private static void BuildFloor(Sprite floorSprite)
        {
            var floorGo = CreateSpriteGo("StageFloor", null, floorSprite, 1, new Vector3(0f, -0.6f, 0f));
            var renderer = floorGo.GetComponent<SpriteRenderer>();
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(24f, 1.2f);

            var collider = floorGo.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(24f, 1.2f);
        }

        private static void BuildPlatforms(
            Sprite tableSprite,
            Sprite bookRedSprite,
            Sprite bookBlueSprite,
            Sprite bookGreenSprite,
            Sprite stepSprite)
        {
            var root = new GameObject("Platforms").transform;

            CreateTable("Table_Left", root, tableSprite, -7.5f, 1.1f);

            CreateSolidSlicedBox("Book_1", root, bookRedSprite, new Vector2(-2.5f, 0.225f), new Vector2(1.4f, 0.45f));
            CreateSolidSlicedBox("Book_2", root, bookBlueSprite, new Vector2(-2.5f, 0.675f), new Vector2(1.4f, 0.45f));
            CreateSolidSlicedBox("Book_3", root, bookGreenSprite, new Vector2(-2.5f, 1.125f), new Vector2(1.4f, 0.45f));

            CreateSolidSlicedBox("Step_1", root, stepSprite, new Vector2(2.3f, 0.3f), new Vector2(1.2f, 0.6f));
            CreateSolidSlicedBox("Step_2", root, stepSprite, new Vector2(3.5f, 0.6f), new Vector2(1.2f, 1.2f));
            CreateSolidSlicedBox("Step_3", root, stepSprite, new Vector2(4.7f, 0.9f), new Vector2(1.2f, 1.8f));

            CreateTable("Table_Right", root, tableSprite, 8.0f, 1.1f);
        }

        private static void CreateTable(string name, Transform parent, Sprite sprite, float centerX, float topY)
        {
            var go = CreateSpriteGo(name, parent, sprite, 0, new Vector3(centerX, topY * 0.5f, 0f));
            var sr = go.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(2.6f, topY);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(2.6f, 0.25f);
            box.offset = new Vector2(0f, (topY * 0.5f) - 0.125f);
        }

        private static void CreateSolidSlicedBox(string name, Transform parent, Sprite sprite, Vector2 center, Vector2 size)
        {
            var go = CreateSpriteGo(name, parent, sprite, 0, new Vector3(center.x, center.y, 0f));
            var sr = go.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;

            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
        }

        private static Transform BuildAudience(Sprite pixelSprite, Sprite audienceHeadSprite)
        {
            var strip = CreateSpriteGo("AudienceStrip", null, pixelSprite, 19, new Vector3(0f, -1.5f, 0f));
            var stripRenderer = strip.GetComponent<SpriteRenderer>();
            stripRenderer.color = Hex("#05050A");
            stripRenderer.drawMode = SpriteDrawMode.Sliced;
            stripRenderer.size = new Vector2(24f, 1.6f);

            var audienceRoot = new GameObject("AudienceRoot").transform;
            var rng = new System.Random(17);
            const int count = 9;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(-10.5f, 10.5f, i / (float)(count - 1));
                float scale = Mathf.Lerp(1.4f, 1.9f, (float)rng.NextDouble());
                var head = CreateSpriteGo("Audience_" + i, audienceRoot, audienceHeadSprite, 20, new Vector3(x, -1.05f, 0f));
                head.transform.localScale = new Vector3(scale, scale, 1f);
            }

            return audienceRoot;
        }

        private static Transform BuildFootlights(Sprite footlightSprite)
        {
            var footlightsRoot = new GameObject("FootlightsRoot").transform;
            const int count = 8;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(-10f, 10f, i / (float)(count - 1));
                var lightGo = CreateSpriteGo("Footlight_" + i, footlightsRoot, footlightSprite, 21, new Vector3(x, 0.12f, 0f));
                lightGo.transform.localScale = new Vector3(1.8f, 1.8f, 1f);
            }

            return footlightsRoot;
        }

        private static TheatrePlayerController BuildYuna(Sprite yunaSprite)
        {
            Vector3 startPos = new Vector3(-10.6f, 1.0f, 0f);
            var yunaGo = CreateSpriteGo("Yuna", null, yunaSprite, 10, startPos);
            var sr = yunaGo.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(1.0f, 1.5f);

            var rb = yunaGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var capsule = yunaGo.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.62f, 1.5f);
            capsule.offset = new Vector2(0f, 0.05f);

            var controller = yunaGo.AddComponent<TheatrePlayerController>();
            var so = new SerializedObject(controller);
            so.FindProperty("respawnPoint").vector3Value = startPos;
            so.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        private static void BuildNanda(Sprite nandaSprite)
        {
            var nandaGo = CreateSpriteGo("Nanda", null, nandaSprite, 11, new Vector3(-9.9f, 2.2f, 0f));
            nandaGo.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        }

        private static TheatreActOneController BuildActOneController()
        {
            var actGo = new GameObject("TheatreActOne");
            var audioSource = actGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            var controller = actGo.AddComponent<TheatreActOneController>();

            var serialized = new SerializedObject(controller);
            var musicSourceProp = serialized.FindProperty("musicSource");
            if (musicSourceProp != null)
            {
                musicSourceProp.objectReferenceValue = audioSource;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return controller;
        }

        private static TheatreStageDirector BuildStageDirector(
            TheatreActOneController actOne,
            Transform audienceRoot,
            Transform footlightsRoot,
            GameObject completionPanel,
            GameObject titleCard)
        {
            var go = new GameObject("StageDirector");
            var director = go.AddComponent<TheatreStageDirector>();

            var so = new SerializedObject(director);
            so.FindProperty("actOne").objectReferenceValue = actOne;
            so.FindProperty("audienceRoot").objectReferenceValue = audienceRoot;
            so.FindProperty("footlightsRoot").objectReferenceValue = footlightsRoot;
            so.FindProperty("completionPanel").objectReferenceValue = completionPanel;
            so.FindProperty("titleCard").objectReferenceValue = titleCard;
            so.ApplyModifiedPropertiesWithoutUndo();

            return director;
        }

        private static void BuildExitZone(TheatreStageDirector director)
        {
            var exitGo = new GameObject("ExitZone");
            exitGo.transform.position = new Vector3(11.2f, 1.3f, 0f);

            var box = exitGo.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.2f, 2.6f);

            var zone = exitGo.AddComponent<TheatreExitZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("director").objectReferenceValue = director;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildUi(
            Sprite pixelSprite,
            TheatrePlayerController player,
            out GameObject titleCardGo,
            out GameObject completionPanelGo)
        {
            var canvasGo = new GameObject("TheatreUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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

            CreateTouchButton(
                "BtnLeft",
                root,
                pixelSprite,
                "◀",
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(40f, 40f),
                player,
                TheatreTouchButton.Kind.MoveLeft);

            CreateTouchButton(
                "BtnRight",
                root,
                pixelSprite,
                "▶",
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(180f, 40f),
                player,
                TheatreTouchButton.Kind.MoveRight);

            CreateTouchButton(
                "BtnJump",
                root,
                pixelSprite,
                "▲",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-40f, 40f),
                player,
                TheatreTouchButton.Kind.Jump);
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

        private static void CreateTouchButton(
            string name,
            Transform parent,
            Sprite sprite,
            string glyph,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 anchoredPosition,
            TheatrePlayerController player,
            TheatreTouchButton.Kind kind)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TheatreTouchButton));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(120f, 120f);

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = new Color(1f, 0.94f, 0.85f, 0.24f);
            image.raycastTarget = true;

            CreateUiLabel("Label", go.transform, glyph, 44, Color.white);

            var touch = go.GetComponent<TheatreTouchButton>();
            var so = new SerializedObject(touch);
            so.FindProperty("player").objectReferenceValue = player;
            so.FindProperty("kind").enumValueIndex = (int)kind;
            so.ApplyModifiedPropertiesWithoutUndo();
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
            return go;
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

        private static Sprite SaveSprite(
            string fileName,
            int width,
            int height,
            Func<int, int, Color> pixelFunc,
            TextureWrapMode wrapMode = TextureWrapMode.Clamp)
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

            ConfigureSpriteImporter(assetPath, wrapMode);
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite EnsureBackdropSprite()
        {
            string assetPath = SpritesFolder + "/backdrop.png";
            if (!File.Exists(assetPath))
            {
                const int w = 256;
                const int h = 256;
                Color bottom = Hex("#2A2356");
                Color top = Hex("#141B3D");
                Color moon = new Color(0.98f, 0.95f, 0.78f, 1f);

                var pixels = new Color[w * h];
                for (int y = 0; y < h; y++)
                {
                    float t = y / (float)(h - 1);
                    Color sky = Color.Lerp(bottom, top, t);
                    int row = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        float dxOuter = x - 206f;
                        float dyOuter = y - 208f;
                        float dxInner = x - 196f;
                        float dyInner = y - 213f;
                        bool inMoon = (dxOuter * dxOuter + dyOuter * dyOuter <= 22f * 22f)
                            && (dxInner * dxInner + dyInner * dyInner > 19f * 19f);
                        pixels[row + x] = inMoon ? moon : sky;
                    }
                }

                var rng = new System.Random(7);
                for (int s = 0; s < 55; s++)
                {
                    int sx = rng.Next(4, w - 6);
                    int sy = rng.Next(36, h - 6);
                    float b = 0.75f + 0.25f * (float)rng.NextDouble();
                    Color starColor = new Color(1f, 0.99f, 0.92f, b);
                    for (int oy = 0; oy < 2; oy++)
                    {
                        for (int ox = 0; ox < 2; ox++)
                        {
                            pixels[(sy + oy) * w + (sx + ox)] = starColor;
                        }
                    }
                }

                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(assetPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            ConfigureSpriteImporter(assetPath, TextureWrapMode.Clamp);
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void ConfigureSpriteImporter(string assetPath, TextureWrapMode wrapMode)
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

        private static Color DrawCurtainPixel(int x, int y)
        {
            Color baseRed = Hex("#8E1F2F");
            float fold = 0.5f + 0.5f * Mathf.Sin((x / 128f) * Mathf.PI * 8f);
            float shade = 1f - 0.25f * fold;
            if (y < 18)
            {
                shade *= 0.72f;
            }

            return new Color(baseRed.r * shade, baseRed.g * shade, baseRed.b * shade, 1f);
        }

        private static Color DrawValancePixel(int x, int y)
        {
            float wave = 16f + 10f * Mathf.Sin((x / 256f) * Mathf.PI * 10f);
            if (y < wave)
            {
                return Color.clear;
            }

            Color baseRed = Hex("#8E1F2F");
            float fold = 0.5f + 0.5f * Mathf.Sin((x / 256f) * Mathf.PI * 16f);
            float shade = 1f - 0.22f * fold;
            if (y < wave + 4f)
            {
                return Hex("#D4A44A");
            }

            return new Color(baseRed.r * shade, baseRed.g * shade, baseRed.b * shade, 1f);
        }

        private static Color DrawFloorPixel(int x, int y)
        {
            Color wood = Hex("#9A6A3F");
            if (y % 16 == 0 || y == 63)
            {
                return new Color(wood.r * 0.52f, wood.g * 0.48f, wood.b * 0.42f, 1f);
            }

            float grain = 0.5f + 0.5f * Mathf.Sin((x * 0.14f) + Mathf.Sin(y * 0.45f) * 2.2f);
            float factor = 0.86f + 0.18f * grain;
            return new Color(wood.r * factor, wood.g * factor, wood.b * factor, 1f);
        }

        private static Color DrawAudienceHeadPixel(int x, int y)
        {
            Color silhouette = Hex("#0B0B12");
            float dx = x - 32f;
            float dyHead = y - 41f;
            if (dx * dx + dyHead * dyHead <= 14f * 14f)
            {
                return silhouette;
            }

            if (y <= 28)
            {
                float t = y / 28f;
                float halfWidth = Mathf.Lerp(26f, 13f, t);
                if (Mathf.Abs(dx) <= halfWidth)
                {
                    return silhouette;
                }
            }

            return Color.clear;
        }

        private static Color DrawTablePixel(int x, int y)
        {
            Color brown = Hex("#7A4A26");
            if (y >= 52)
            {
                float topHighlight = y >= 60 ? 1.12f : 1f;
                return new Color(
                    Mathf.Clamp01(brown.r * topHighlight),
                    Mathf.Clamp01(brown.g * topHighlight),
                    Mathf.Clamp01(brown.b * topHighlight),
                    1f);
            }

            bool inLeftLeg = x >= 14 && x <= 26;
            bool inRightLeg = x >= 101 && x <= 113;
            if (inLeftLeg || inRightLeg)
            {
                return new Color(brown.r * 0.85f, brown.g * 0.85f, brown.b * 0.85f, 1f);
            }

            return Color.clear;
        }

        private static Color DrawBookPixel(int x, int y, int w, int h, Color cover)
        {
            if (x < 2 || x >= w - 2 || y < 2 || y >= h - 2)
            {
                return Color.clear;
            }

            if (x < 11)
            {
                return Color.Lerp(cover, Color.white, 0.24f);
            }

            if (y < 8 || y >= h - 8)
            {
                return cover;
            }

            Color pages = Hex("#E8DCC0");
            float stripe = (y % 4 == 0) ? 0.92f : 1f;
            return new Color(pages.r * stripe, pages.g * stripe, pages.b * stripe, 1f);
        }

        private static Color DrawStepPixel(int x, int y)
        {
            Color lightWood = Hex("#B08A57");
            if (y >= 56)
            {
                return Color.Lerp(lightWood, Color.white, 0.22f);
            }

            if (x <= 2 || x >= 61 || y <= 2)
            {
                return new Color(lightWood.r * 0.78f, lightWood.g * 0.78f, lightWood.b * 0.78f, 1f);
            }

            return lightWood;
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

        private static Color DrawDoorGlowPixel(int x, int y)
        {
            float nx = Mathf.Abs((x - 31.5f) / 31.5f);
            float ny = Mathf.Abs((y - 63.5f) / 63.5f);
            float edge = Mathf.Max(nx, ny);
            float alpha = (220f / 255f) * (1f - Mathf.SmoothStep(0.15f, 1f, edge));
            Color warm = Hex("#FFD98A");
            return new Color(warm.r, warm.g, warm.b, alpha);
        }

        private static Color DrawNandaPixel(int x, int y)
        {
            float cx = x - 15.5f;
            float cy = y - 14.5f;
            float dist = Mathf.Sqrt(cx * cx + cy * cy);

            float leftWing = (((x - 8.5f) * (x - 8.5f)) / 25f) + (((y - 19f) * (y - 19f)) / 10f);
            float rightWing = (((x - 22.5f) * (x - 22.5f)) / 25f) + (((y - 19f) * (y - 19f)) / 10f);

            float alpha = 0f;
            Color rgb = new Color(1f, 0.96f, 0.75f);

            if (leftWing <= 1f || rightWing <= 1f)
            {
                alpha = Mathf.Max(alpha, 0.55f);
                rgb = new Color(0.86f, 0.95f, 1f);
            }

            if (dist <= 13f)
            {
                float halo = Mathf.Pow(1f - (dist / 13f), 1.7f);
                alpha = Mathf.Max(alpha, halo);
                if (dist <= 4.5f)
                {
                    rgb = new Color(1f, 0.99f, 0.88f);
                    alpha = 1f;
                }
            }

            return alpha > 0.01f ? new Color(rgb.r, rgb.g, rgb.b, alpha) : Color.clear;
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

        private static Color DrawYunaPixel(int x, int y)
        {
            Color hair = Hex("#3A2318");
            Color skin = Hex("#F2C9A0");
            Color dress = Hex("#1F6F7A");
            Color shoes = Hex("#B03A2E");

            Color result = Color.clear;

            // 1. Cabelo atras da cabeca (topo ate 60% da altura => y em 38..93, largura 70% centrada => x em 10..54).
            if (InRoundedRect(x, y, 10f, 38f, 54f, 93f, 10f))
            {
                result = hair;
            }

            // 2. Pernas + sapatilhas vermelhas.
            bool leftLeg = x >= 22 && x <= 27 && y >= 5 && y <= 24;
            bool rightLeg = x >= 36 && x <= 41 && y >= 5 && y <= 24;
            if (leftLeg || rightLeg)
            {
                result = skin;
            }

            bool leftShoe = x >= 20 && x <= 28 && y >= 1 && y <= 6;
            bool rightShoe = x >= 35 && x <= 43 && y >= 1 && y <= 6;
            if (leftShoe || rightShoe)
            {
                result = shoes;
            }

            // 3. Vestido azul-petroleo (trapezio do pescoco y=62 ate 78% da altura => y=21).
            if (y >= 21 && y <= 62)
            {
                float t = (62f - y) / (62f - 21f);
                float halfW = Mathf.Lerp(8f, 20f, t);
                if (Mathf.Abs(x - 32f) <= halfW)
                {
                    result = dress;
                }
            }

            // 4. Bracos finos nas laterais do vestido.
            if (y >= 35 && y <= 59)
            {
                float t = (59f - y) / 24f;
                float armOffset = Mathf.Lerp(10f, 18f, t);
                if (Mathf.Abs(Mathf.Abs(x - 32f) - armOffset) <= 2.4f)
                {
                    result = skin;
                }
            }

            // 5. Rosto circular no terco superior (por cima do cabelo na frente).
            float fdx = x - 32f;
            float fdy = y - 74f;
            if (fdx * fdx + fdy * fdy <= 12f * 12f)
            {
                result = skin;
            }

            return result;
        }

        private static bool InRoundedRect(float x, float y, float xMin, float yMin, float xMax, float yMax, float radius)
        {
            if (x < xMin || x > xMax || y < yMin || y > yMax)
            {
                return false;
            }

            float cx = Mathf.Clamp(x, xMin + radius, xMax - radius);
            float cy = Mathf.Clamp(y, yMin + radius, yMax - radius);
            float dx = x - cx;
            float dy = y - cy;
            return (dx * dx + dy * dy) <= (radius * radius);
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
