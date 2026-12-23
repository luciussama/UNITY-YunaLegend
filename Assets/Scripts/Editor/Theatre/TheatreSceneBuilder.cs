using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using YunaLegend.Picnic.Runtime;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.EditorScripts
{
    /// <summary>
    /// Constroi a cena jogavel do Ato I da fase do Teatro ("A Grande Peça"):
    /// carrega o banco de imagens pintadas em Assets/Art/Theatre/Sprites/
    /// (backdrop, curtain, valance, floor, audience, table, book, step), gera
    /// apenas os efeitos de luz (pixel, spot, door_glow, footlight), instancia
    /// o rig 2D real da Yuna (DarkRoom_YunaRig2D.prefab) e mantem colisores,
    /// musica automatica e controles teclado + touch.
    /// </summary>
    public static class TheatreSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Theatre_Gameplay.unity";
        public const string YunaRigPrefabPath = "Assets/Art/Illustrated25D/Yuna/Rig2D/DarkRoom_YunaRig2D.prefab";
        private const string SpritesFolder = "Assets/Art/Theatre/Sprites";

        // Fracao vertical (0=base, 1=topo) onde fica o plano do tampo de table.png (acima disso fica o vaso de flores).
        private const float TableSurfaceNormalizedY = 0.65f;
        // Fracao vertical onde fica a capa superior e a base do livro inferior em book.png (abaixo de 0.15 fica a fita).
        private const float BookTopNormalizedY = 0.96f;
        private const float BookBottomNormalizedY = 0.15f;

        private static Font cachedFont;

        [MenuItem("YunaLegend/Fase 9 - Teatro/Reconstruir Cena (A Grande Peça)", false, 30)]
        public static void Build()
        {
            Directory.CreateDirectory(SpritesFolder);

            // 8 sprites pintados do banco de arte (carregados como estao, sem geracao procedural).
            Sprite backdropSprite = LoadRequiredPaintedSprite("backdrop.png");
            Sprite curtainSprite = LoadRequiredPaintedSprite("curtain.png");
            Sprite valanceSprite = LoadRequiredPaintedSprite("valance.png");
            Sprite floorSprite = LoadRequiredPaintedSprite("floor.png");
            Sprite audienceSprite = LoadRequiredPaintedSprite("audience.png");
            Sprite tableSprite = LoadRequiredPaintedSprite("table.png");
            Sprite bookSprite = LoadRequiredPaintedSprite("book.png");
            Sprite stepSprite = LoadRequiredPaintedSprite("step.png");

            // Efeitos de luz / utilitarios leves gerados apenas se ausentes.
            Sprite pixelSprite = EnsureLightSprite("pixel.png", 4, 4, (x, y) => Color.white);
            Sprite spotSprite = EnsureLightSprite("spot.png", 128, 256, DrawSpotPixel);
            Sprite doorGlowSprite = EnsureLightSprite("door_glow.png", 64, 128, DrawDoorGlowPixel);
            Sprite footlightSprite = EnsureLightSprite("footlight.png", 16, 16, DrawFootlightPixel);
            Sprite nandaSprite = LoadOptionalSprite("nanda.png");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildCamera();
            BuildBackdropAndCurtains(backdropSprite, curtainSprite, valanceSprite, spotSprite, doorGlowSprite);
            BuildFloor(floorSprite);
            BuildPlatforms(tableSprite, bookSprite, stepSprite);

            Transform audienceBand = BuildAudience(audienceSprite);
            Transform footlightsRoot = BuildFootlights(footlightSprite);

            TheatrePlayerController player = BuildYuna();
            BuildNanda(nandaSprite ?? footlightSprite);

            TheatreActOneController actOneController = BuildActOneController();

            BuildUi(
                pixelSprite,
                player,
                out GameObject titleCard,
                out GameObject completionPanel);

            TheatreStageDirector director = BuildStageDirector(
                actOneController,
                audienceBand,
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

            // Fundo: 24 x 12,8 centrado em (0; 2,3).
            var backdrop = CreateSpriteGo("Backdrop", sceneryRoot, backdropSprite, -10, new Vector3(0f, 2.3f, 0f));
            FitSpriteWorldSize(backdrop, backdropSprite, 24f, 12.8f);

            var entranceDoor = CreateSpriteGo("EntranceDoorGlow", sceneryRoot, doorGlowSprite, -5, new Vector3(-11.0f, 1.3f, 0f));
            FitSpriteWorldSize(entranceDoor, doorGlowSprite, 1.4f, 2.6f);

            var exitDoor = CreateSpriteGo("ExitDoorGlow", sceneryRoot, doorGlowSprite, -5, new Vector3(11.2f, 1.3f, 0f));
            FitSpriteWorldSize(exitDoor, doorGlowSprite, 1.4f, 2.6f);

            // Cortinas laterais: 2,6 x 12,8 em x = +-11 (mesmo centro vertical 2,3 do fundo).
            var leftCurtain = CreateSpriteGo("Curtain_Left", sceneryRoot, curtainSprite, -2, new Vector3(-11f, 2.3f, 0f));
            FitSpriteWorldSize(leftCurtain, curtainSprite, 2.6f, 12.8f);

            var rightCurtain = CreateSpriteGo("Curtain_Right", sceneryRoot, curtainSprite, -2, new Vector3(11f, 2.3f, 0f));
            FitSpriteWorldSize(rightCurtain, curtainSprite, 2.6f, 12.8f, flipX: true);

            // Sanefa: 24 x 2,4 centrada em y = 7,4.
            var valance = CreateSpriteGo("Valance", sceneryRoot, valanceSprite, -1, new Vector3(0f, 7.4f, 0f));
            FitSpriteWorldSize(valance, valanceSprite, 24f, 2.4f);

            var spotLeft = CreateSpriteGo("Spotlight_Left", sceneryRoot, spotSprite, 5, new Vector3(-6f, 6.4f, 0f));
            FitSpriteWorldSize(spotLeft, spotSprite, 2.8f, 7.2f);
            spotLeft.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);

            var spotRight = CreateSpriteGo("Spotlight_Right", sceneryRoot, spotSprite, 5, new Vector3(6f, 6.4f, 0f));
            FitSpriteWorldSize(spotRight, spotSprite, 2.8f, 7.2f);
            spotRight.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        }

        private static void BuildFloor(Sprite floorSprite)
        {
            // Colisor do piso inalterado: centro (0, -0.6), tamanho (24, 1.2) => topo exato em y = 0.
            var floorGo = new GameObject("StageFloor");
            floorGo.transform.position = new Vector3(0f, -0.6f, 0f);

            var collider = floorGo.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(24f, 1.2f);

            // Visual do piso pintado com largura 24 e topo exato em y = 0 (altura 1.6 => centro em y = -0.8).
            const float floorVisualHeight = 1.6f;
            var visualGo = CreateSpriteGo("Floor_Visual", floorGo.transform, floorSprite, 1, new Vector3(0f, -floorVisualHeight * 0.5f, 0f));
            FitSpriteWorldSize(visualGo, floorSprite, 24f, floorVisualHeight);
        }

        private static void BuildPlatforms(
            Sprite tableSprite,
            Sprite bookSprite,
            Sprite stepSprite)
        {
            var root = new GameObject("Platforms").transform;

            CreateTable("Table_Left", root, tableSprite, -7.5f, 1.1f);

            CreateBookStackStage("Book_1", root, bookSprite, new Vector2(-2.5f, 0.225f), new Vector2(1.4f, 0.45f), sortingOrder: 2);
            CreateBookStackStage("Book_2", root, bookSprite, new Vector2(-2.5f, 0.675f), new Vector2(1.4f, 0.45f), sortingOrder: 3);
            CreateBookStackStage("Book_3", root, bookSprite, new Vector2(-2.5f, 1.125f), new Vector2(1.4f, 0.45f), sortingOrder: 4);

            CreateStepCollider("Step_1", root, new Vector2(2.3f, 0.3f), new Vector2(1.2f, 0.6f));
            CreateStepCollider("Step_2", root, new Vector2(3.5f, 0.6f), new Vector2(1.2f, 1.2f));
            CreateStepCollider("Step_3", root, new Vector2(4.7f, 0.9f), new Vector2(1.2f, 1.8f));

            // Escadinha como peca unica visual cobrindo os 3 colisores de degrau (x = 1.7..5.3 => largura 3.6, y = 0..1.88).
            const float stepsWidth = 3.6f;
            const float stepsHeight = 1.88f;
            var stepsVisual = CreateSpriteGo("Steps_Visual", root, stepSprite, 2, new Vector3(3.5f, stepsHeight * 0.5f, 0f));
            FitSpriteWorldSize(stepsVisual, stepSprite, stepsWidth, stepsHeight);

            CreateTable("Table_Right", root, tableSprite, 8.0f, 1.1f);
        }

        private static void CreateTable(string name, Transform parent, Sprite sprite, float centerX, float topY)
        {
            // Colisor original preservado: centro do GO em (centerX, topY * 0.5), BoxCollider2D size (2.6, 0.25), offset (0, topY*0.5 - 0.125) => topo = topY.
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(centerX, topY * 0.5f, 0f);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(2.6f, 0.25f);
            box.offset = new Vector2(0f, (topY * 0.5f) - 0.125f);

            // Visual com pes em y = 0 e superficie do tampo (TableSurfaceNormalizedY) alinhada a y = topY; o vaso fica acima de topY.
            float visualHeight = topY / TableSurfaceNormalizedY;
            var visualGo = CreateSpriteGo(name + "_Visual", go.transform, sprite, 2, new Vector3(centerX, visualHeight * 0.5f, 0f));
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
            // Colisor original preservado.
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(colliderCenter.x, colliderCenter.y, 0f);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = colliderSize;

            // Alinha o topo util da pilha pintada (BookTopNormalizedY) ao topo do colisor e a base dos livros a base do colisor.
            float colliderTop = colliderCenter.y + (colliderSize.y * 0.5f);
            float bodySpanNorm = BookTopNormalizedY - BookBottomNormalizedY;
            float visualHeight = colliderSize.y / bodySpanNorm;
            float visualCenterY = colliderTop - ((BookTopNormalizedY - 0.5f) * visualHeight);

            var visualGo = CreateSpriteGo(name + "_Visual", go.transform, bookSprite, sortingOrder, new Vector3(colliderCenter.x, visualCenterY, 0f));
            FitSpriteWorldSize(visualGo, bookSprite, colliderSize.x, visualHeight);
        }

        private static void CreateStepCollider(string name, Transform parent, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
        }

        private static Transform BuildAudience(Sprite audienceSprite)
        {
            // Faixa unica com audience.png cobrindo a frente do palco: largura 24, centro y = -3,0, sortingOrder 6.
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

        private static TheatrePlayerController BuildYuna()
        {
            GameObject rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(YunaRigPrefabPath);
            if (rigPrefab == null)
            {
                throw new InvalidOperationException("Rig 2D da Yuna nao encontrado em " + YunaRigPrefabPath);
            }

            Vector3 startPos = new Vector3(-10.6f, 1.0f, 0f);
            var yunaGo = new GameObject("Yuna");
            yunaGo.transform.position = startPos;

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

            var controller = yunaGo.AddComponent<TheatrePlayerController>();
            var so = new SerializedObject(controller);
            so.FindProperty("respawnPoint").vector3Value = startPos;
            so.FindProperty("rigView").objectReferenceValue = rigView;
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

        private static Sprite LoadRequiredPaintedSprite(string fileName)
        {
            string assetPath = SpritesFolder + "/" + fileName;
            if (!File.Exists(assetPath))
            {
                throw new FileNotFoundException("Sprite pintado obrigatorio do Teatro nao encontrado: " + assetPath, assetPath);
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            ConfigureSpriteImporter(assetPath, TextureWrapMode.Clamp, minMaxSize: 2048);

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

        private static Color DrawDoorGlowPixel(int x, int y)
        {
            float nx = Mathf.Abs((x - 31.5f) / 31.5f);
            float ny = Mathf.Abs((y - 63.5f) / 63.5f);
            float edge = Mathf.Max(nx, ny);
            float alpha = (220f / 255f) * (1f - Mathf.SmoothStep(0.15f, 1f, edge));
            Color warm = Hex("#FFD98A");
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
