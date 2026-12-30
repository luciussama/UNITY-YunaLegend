using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YunaLegend.Picnic.Runtime;
using YunaLegend.Presentation;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.Theatre.Tests
{
    [TestFixture]
    public sealed class TheatreSceneTests
    {
        private const string ScenePath = "Assets/Scenes/Theatre_Gameplay.unity";
        private const string ThemeResourcePath = "TheatreAudio/a-grande-peca-tema-loop";
        private const string CanonicalYunaRigPrefabPath = "Assets/Art/Illustrated25D/Yuna/Rig2D/DarkRoom_YunaRig2D.prefab";

        [Test]
        public void V411FairyKeepsTheNormalOffsetDuringTheFastCurtainRide()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                var act = UnityEngine.Object.FindFirstObjectByType<TheatreActOneController>();
                var fairy = UnityEngine.Object.FindFirstObjectByType<TheatreFairyView>();
                act.EnsureInitialized();
                fairy.Bind(player.transform, act);
                act.Machine.TryStartMusic();
                act.Machine.TryBeginTraversal();
                var clock = new BeatClock(BeatGrid.Official);
                for (int i = 1; i <= TheatreCurtainSlide.EntryIndex; i++)
                {
                    act.Machine.ReportJumpInput(clock.TimeOfBeat(i * 2));
                    act.Machine.ReportJumpLanded();
                }
                var sample = TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds * 0.5f);
                player.transform.position = new Vector3(sample.X, sample.Y - 0.55f, 0f);
                typeof(TheatreFairyView).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Instance).Invoke(fairy, null);
                Assert.AreEqual(player.transform.position + new Vector3(-0.7f, 1.05f, 0f), fairy.transform.position);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void V410AllSupportsHangFromFixedRiggingAndHaveNoLandingRings()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                Transform platforms = GameObject.Find("Platforms").transform;
                Assert.AreEqual(TheatreCurtainSlide.EntryIndex, platforms.childCount);
                for (int i = 0; i < platforms.childCount; i++)
                {
                    Transform platform = platforms.GetChild(i);
                    var cables = platform.GetComponentsInChildren<TheatreSuspensionView>();
                    int expected = TheatreRhythmRoute.Kind(i) == TheatreSupportKind.Spotlight ? 1 : 2;
                    Assert.AreEqual(expected, cables.Length, "support " + i);
                    foreach (var cable in cables)
                    {
                        Assert.AreEqual(44f, cable.RiggingTopY);
                        var renderer = cable.GetComponent<SpriteRenderer>();
                        Assert.AreEqual(44f, renderer.bounds.max.y, 0.001f);
                        Assert.AreEqual(cable.Attachment.y, renderer.bounds.min.y, 0.001f);
                        if (TheatreRhythmRoute.IsMoving(i))
                        {
                            foreach (float offset in new[] { -0.4f, 0.4f, 0f })
                            {
                                Vector3 position = platform.position;
                                position.y = TheatreRhythmRoute.Top(i) - 0.14f + offset;
                                platform.position = position;
                                cable.Refresh();
                                Assert.AreEqual(44f, renderer.bounds.max.y, 0.001f);
                                Assert.AreEqual(cable.Attachment.y, renderer.bounds.min.y, 0.001f);
                            }
                        }
                    }
                    Assert.AreEqual(new Vector2(TheatreRhythmRoute.SupportWidth(i), 0.28f),
                        platform.GetComponent<BoxCollider2D>().size);
                }
                var transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
                Assert.IsFalse(Array.Exists(transforms, t => t.name.StartsWith("RoutePulse_")));
                Assert.IsNotNull(GameObject.Find("HerSpot_Ring"));
                Assert.AreEqual(0, Array.FindAll(transforms, t => t.name == "SlideRope").Length);
                var lighting = UnityEngine.Object.FindFirstObjectByType<TheatreRhythmLighting>();
                Assert.AreEqual(0, new SerializedObject(lighting).FindProperty("platformRings").arraySize);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void V411CurtainUsesApprovedTextureAndExactTopCurveWithFixedSuspensions()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                var curtain = UnityEngine.Object.FindFirstObjectByType<TheatreCurtainView>();
                Assert.IsNotNull(curtain);
                Assert.AreEqual("Assets/Art/Theatre/Sprites/theatre_curtain_velvet.png",
                    AssetDatabase.GetAssetPath(curtain.VelvetTexture));
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(curtain.VelvetTexture));
                Assert.AreEqual(TextureWrapMode.Repeat, importer.wrapModeU);
                Vector3[] vertices = curtain.ClothMesh.vertices;
                for (int i = 0; i <= TheatreCurtainView.Segments; i++)
                {
                    var sample = TheatreCurtainSlide.AtParameter(i / (float)TheatreCurtainView.Segments);
                    Assert.AreEqual(sample.X, vertices[i * (TheatreCurtainView.Rows + 1)].x, 0.0001f);
                    Assert.AreEqual(sample.Y, vertices[i * (TheatreCurtainView.Rows + 1)].y, 0.0001f);
                }
                var cables = curtain.GetComponentsInChildren<TheatreSuspensionView>();
                Assert.Greater(cables.Length, 10);
                foreach (var cable in cables)
                {
                    Assert.AreEqual(44f, cable.GetComponent<SpriteRenderer>().bounds.max.y, 0.001f);
                }
                var end = TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds);
                Assert.AreEqual(new Vector3(end.X + 0.5f, TheatreCurtainSlide.StageFloorY, 0f), GameObject.Find("HerSpot").transform.position);
                Assert.AreEqual(new Vector3(end.X + 0.5f, TheatreCurtainSlide.StageFloorY + 1.3f, 0f), GameObject.Find("ExitZone").transform.position);
                Assert.AreEqual(72, GameObject.Find("Platforms").transform.childCount);
                Assert.IsNull(GameObject.Find("RunPose"));
                Assert.IsNull(GameObject.Find("ScaffoldPlaceholder_90"));
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void V411HangingPoseUsesHandsOnCurveAndBodyHeightInsteadOfFullCanvas()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                var view = player.GetComponent<TheatreCurtainPoseView>();
                Assert.IsNotNull(view);
                Assert.AreEqual("7b5401a044264151ae5f81e5264d42fb",
                    AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(view.PoseSprite)));
                Assert.IsTrue(player.EnsureRigReady());
                player.UpdateRigPose(0f);
                view.Present(false, true, Vector2.zero, Vector2.right);
                float height = view.DisplayBodyHeight;
                Assert.Greater(height, 0.5f);
                foreach (float t in new[] { 0f, 0.5f, 1f })
                {
                    var sample = TheatreCurtainSlide.AtParameter(t);
                    var grip = new Vector2(sample.X, sample.Y);
                    view.Present(true, false, grip, new Vector2(sample.TangentX, sample.TangentY));
                    Assert.AreEqual(grip.x, view.HandPosition.x, 0.0001f);
                    Assert.AreEqual(grip.y, view.HandPosition.y, 0.0001f);
                    var renderer = player.transform.Find("CurtainHangingPose").GetComponent<SpriteRenderer>();
                    Assert.AreEqual(height, renderer.sprite.bounds.size.y * renderer.transform.lossyScale.y
                        * TheatreCurtainPoseView.HeadToFeetFraction, 0.001f);
                    Assert.Greater(renderer.sortingOrder, UnityEngine.Object.FindFirstObjectByType<TheatreCurtainView>().GetComponent<MeshRenderer>().sortingOrder);
                    Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(0f, renderer.transform.eulerAngles.z)), 30.001f);
                    Assert.IsFalse(player.RigView.gameObject.activeSelf);
                }
                view.Present(false, false, Vector2.zero, Vector2.right);
                Assert.IsTrue(player.RigView.gameObject.activeSelf);
                Assert.AreEqual("PULAR", TheatreRouteMechanics.ActionLabelFor(71));
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void V48HasFourApprovedDrumsWithLandingFeedbackBindingsAndExactMetrics()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                const string spritePath = "Assets/Art/Theatre/Sprites/support_drum.png";
                Assert.AreEqual("a7f83bd28d0b4e62827ef9641a884dd9", AssetDatabase.AssetPathToGUID(spritePath));
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                var views = UnityEngine.Object.FindObjectsByType<TheatreDrumView>(FindObjectsSortMode.None);
                Assert.AreEqual(4, views.Length);
                var indices = new System.Collections.Generic.HashSet<int>();
                var transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
                foreach (TheatreDrumView view in views)
                {
                    int index = view.SupportIndex;
                    Assert.IsTrue(TheatreRhythmRoute.IsDrum(index));
                    Assert.IsTrue(indices.Add(index));
                    var renderer = view.GetComponent<SpriteRenderer>();
                    Assert.AreEqual(sprite, renderer.sprite);
                    Assert.AreEqual(1.85f, sprite.bounds.size.y * Mathf.Abs(view.transform.lossyScale.y), 0.001f);
                    Assert.AreEqual(1.48f, sprite.bounds.size.x * Mathf.Abs(view.transform.lossyScale.x), 0.001f);
                    Assert.AreEqual(TheatreSupportVisualSpec.ForKind(TheatreSupportKind.Drum).ResolveVisualCenterY(TheatreRhythmRoute.Top(index)),
                        view.transform.position.y, 0.001f);
                    var box = view.transform.parent.GetComponent<BoxCollider2D>();
                    Assert.AreEqual(new Vector2(TheatreRhythmRoute.SupportWidth(index), 0.28f), box.size);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float ropeX = TheatreRhythmRoute.X(index) + side * 1.48f * 0.24f;
                        Assert.IsTrue(Array.Exists(transforms, t => t.name == "SuspensionRopePlaceholder"
                            && Mathf.Abs(t.position.x - ropeX) < 0.001f
                            && Mathf.Abs(t.position.y - ((TheatreRhythmRoute.Top(index) + 44f) * 0.5f)) < 0.001f));
                    }
                }
                var director = UnityEngine.Object.FindFirstObjectByType<TheatreStageDirector>();
                var array = new SerializedObject(director).FindProperty("drums");
                Assert.AreEqual(4, array.arraySize);
                for (int i = 0; i < array.arraySize; i++)
                {
                    Assert.IsNotNull(array.GetArrayElementAtIndex(i).objectReferenceValue);
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void MaestrinaFacepalmKeepsTheNormalActorsWorldHeight()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                Transform actor = GameObject.Find("Maestrina").transform;
                var normal = actor.GetComponent<SpriteRenderer>();
                var pose = actor.Find("FacepalmPose").GetComponent<SpriteRenderer>();
                float normalHeight = normal.sprite.bounds.size.y * Mathf.Abs(normal.transform.lossyScale.y);
                float poseHeight = pose.sprite.bounds.size.y * Mathf.Abs(pose.transform.lossyScale.y);
                Assert.AreEqual(2.6f, normalHeight, 0.001f);
                Assert.AreEqual(normalHeight, poseHeight, 0.001f,
                    "Replacing the normal actor must not apply its parent scale twice");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }

        private static readonly string[] RequiredTheatreRigParts =
        {
            "yuna_torso_dress",
            "yuna_arm_front",
            "yuna_arm_back",
            "yuna_pigtail_back",
            "yuna_leg_front",
            "yuna_leg_back",
            "yuna_head_happy",
            "yuna_head_panic",
            "yuna_head_scared"
        };

        private static readonly string[] DecorativeFlatNames =
        {
            "Cottage",
            "Actress_Blue",
            "Actress_Green",
            "Maestrina",
            "EntranceDoor",
            "HerSpot",
            "FrontSweepBeam"
        };

        [Test]
        public void V48AcceptedJumpFromMovingSupportSurvivesTransientContactLoss()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                var act = UnityEngine.Object.FindFirstObjectByType<TheatreActOneController>();
                act.EnsureInitialized();
                act.Machine.TryStartMusic();
                act.Machine.TryBeginTraversal();
                var clock = new BeatClock(BeatGrid.Official);
                for (int i = 1; i <= 48; i++)
                {
                    Assert.AreEqual(TheatreLandingResult.OnBeat, act.Machine.ReportJumpInput(clock.TimeOfBeat(i * 2)));
                    act.Machine.ReportJumpLanded();
                }
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                typeof(TheatrePlayerController).GetMethod("Awake", flags).Invoke(player, null);
                player.TeleportToCheckpoint(new Vector3(TheatreRhythmRoute.X(48), TheatreRhythmRoute.Top(48) + 0.7f, 0f));
                Assert.AreEqual(TheatreLandingResult.OnBeat, act.Machine.ReportJumpInput(clock.TimeOfBeat(98)));
                player.ExecuteRhythmJump();
                // No simulated contacts exist in EditMode: this represents
                // the transient manifold gap when the moving collider shifts.
                typeof(TheatrePlayerController).GetMethod("FixedUpdate", flags).Invoke(player, null);
                Assert.Greater(player.GetComponent<Rigidbody2D>().linearVelocity.y, TheatreRhythmRules.JumpVelocity);
                Assert.IsFalse(player.HasPendingJump);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void UsesOneStageAndBindsMovingSupportsWithoutSlideRopes()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                var transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
                Assert.AreEqual(1, Array.FindAll(transforms, t => t.name.StartsWith("StageFloor")).Length);
                Assert.AreEqual(1, Array.FindAll(transforms, t => t.name == "Backdrop" || t.name.StartsWith("Backdrop_")).Length);
                Assert.AreEqual(1, Array.FindAll(transforms, t => t.name.StartsWith("BackdropTop")).Length);
                Assert.AreEqual(0, Array.FindAll(transforms, t => t.name == "SlideRope").Length);
                var views = UnityEngine.Object.FindObjectsByType<TheatreMovingSupportView>(FindObjectsSortMode.None);
                Assert.AreEqual(15, views.Length);
                foreach (var view in views)
                {
                    Assert.IsTrue(TheatreRhythmRoute.IsMoving(view.SupportIndex));
                    Assert.IsNotNull(view.GetComponent<BoxCollider2D>());
                    var serialized = new SerializedObject(view);
                    Assert.IsNotNull(serialized.FindProperty("actOne").objectReferenceValue);
                }
                var floor = GameObject.Find("StageFloor").GetComponent<BoxCollider2D>();
                Assert.AreEqual(new Vector2(24f, 1.2f), floor.size);
                Assert.AreEqual(new Vector3(0f, -0.6f, 0f), floor.transform.position);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void V48StageFallTeleportAllowsTheRealFloorLanding()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                player.TeleportToStageFall(new Vector3(TheatreStageDirector.StageFallX, TheatreStageDirector.StageFallY, 0f));
                var type = typeof(TheatrePlayerController);
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                Assert.IsFalse((bool)type.GetField("suppressCheckpointLanding", flags).GetValue(player));
                Assert.IsFalse((bool)type.GetField("wasGrounded", flags).GetValue(player));
                Assert.AreEqual(TheatreStageDirector.StageFallX, player.transform.position.x);
                Assert.AreEqual(TheatreStageDirector.StageFallY, player.transform.position.y);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void TheatreRigResources_ContainAllNineStreetClothesParts()
        {
            for (int i = 0; i < RequiredTheatreRigParts.Length; i++)
            {
                string resourcePath = "Theatre/YunaRig2D/" + RequiredTheatreRigParts[i];
                var tex = Resources.Load<Texture2D>(resourcePath);
                Assert.IsNotNull(tex, "Peca obrigatoria do rig do Teatro ausente em Resources: " + resourcePath);
            }
        }

        [Test]
        public void MobileDirectionalPad_FullRegionDominantAxis_IsOptInAndCoversCornersAndSides()
        {
            var canvasGo = new GameObject("TestCanvas", typeof(Canvas));
            try
            {
                var pad = MobileDirectionalPad.Create(canvasGo.transform, null, analog: false);
                var padRect = pad.GetComponent<RectTransform>();
                padRect.sizeDelta = new Vector2(200f, 200f);

                Assert.IsFalse(pad.FullRegionDominantAxis, "FullRegionDominantAxis deve iniciar desligado por padrao");

                pad.SetFullRegionDominantAxis(true);
                Assert.IsTrue(pad.FullRegionDominantAxis, "FullRegionDominantAxis deve ativar quando solicitado pelo Teatro");

                Transform hitbox = pad.transform.Find("TouchHitbox");
                Assert.IsNotNull(hitbox, "Camada transparente TouchHitbox deve existir quando a regiao expandida esta ativa");
                var hitboxImg = hitbox.GetComponent<Image>();
                Assert.IsNotNull(hitboxImg);
                Assert.IsTrue(hitboxImg.raycastTarget, "TouchHitbox deve interceptar toques dos cantos e lateral");

                Assert.AreEqual(-1f, pad.EvaluateLocalOffset(new Vector2(-130f, 0f)).x, 0.001f);
                Assert.AreEqual(-1f, pad.EvaluateLocalOffset(new Vector2(-65f, 110f)).x, 0.001f);
                Assert.AreEqual(-1f, pad.EvaluateLocalOffset(new Vector2(-65f, -110f)).x, 0.001f);

                Assert.AreEqual(1f, pad.EvaluateLocalOffset(new Vector2(140f, 0f)).x, 0.001f);
                Assert.AreEqual(1f, pad.EvaluateLocalOffset(new Vector2(65f, 110f)).x, 0.001f);
                Assert.AreEqual(1f, pad.EvaluateLocalOffset(new Vector2(65f, -110f)).x, 0.001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void TheatreScene_HasRhythmRouteDisturbanceLightingAndSharedControls()
        {
            EditorSceneManager.OpenScene(ScenePath);
            try
            {
                var actOne = UnityEngine.Object.FindFirstObjectByType<TheatreActOneController>();
                Assert.IsNotNull(actOne, "TheatreActOneController ausente na cena Theatre_Gameplay");
                actOne.EnsureInitialized();

                // Faixa existente sem filtro; retorno ao checkpoint preserva a grade.
                Assert.IsNotNull(actOne.LowPassFilter, "AudioLowPassFilter deve estar ligado ao TheatreActOneController");
                Assert.IsTrue(actOne.StartMusic());
                Assert.IsTrue(actOne.BeginTraversal());
                Assert.AreEqual(TheatreActOneController.TraversalLowPassCutoffHz, actOne.LowPassFilter.cutoffFrequency, 1f);

                Assert.IsTrue(actOne.RestartFromMusicCheckpoint(), "RestartFromMusicCheckpoint deve retornar a ato1-musica sem game over");
                Assert.AreEqual(TheatreActOneState.Traversal, actOne.State);
                Assert.AreEqual(1, actOne.CheckpointResetCount);
                Assert.AreEqual(0, actOne.CurrentBar);
                Assert.AreEqual(TheatreActOneController.TraversalLowPassCutoffHz, actOne.LowPassFilter.cutoffFrequency, 1f);

                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                Assert.IsNotNull(player, "TheatrePlayerController ausente na cena Theatre_Gameplay");
                Assert.AreEqual(TheatreRhythmRoute.FirstJumpX, player.transform.position.x, 0.001f, "Saved checkpoint must align the first one-beat flight");
                Assert.AreEqual(TheatreCurtainSlide.EntryIndex, new SerializedObject(player).FindProperty("routeSupports").arraySize);
                Assert.AreEqual("Yuna", player.gameObject.name, "O GO raiz do player deve se chamar 'Yuna'");
                Assert.IsNull(player.GetComponent<SpriteRenderer>(), "O GO raiz 'Yuna' nao deve usar SpriteRenderer");
                StringAssert.StartsWith("Theatre/YunaRig2D", player.RigResourceRoot);

                var rigView = player.GetComponentInChildren<PicnicYunaRigView>();
                Assert.IsNotNull(rigView, "Yuna deve instanciar o rig 2D real (PicnicYunaRigView)");
                Assert.AreSame(rigView, player.RigView);

                GameObject prefabSource = PrefabUtility.GetCorrespondingObjectFromSource(rigView.gameObject);
                Assert.IsNotNull(prefabSource);
                Assert.AreEqual(CanonicalYunaRigPrefabPath, AssetDatabase.GetAssetPath(prefabSource));

                var director = UnityEngine.Object.FindFirstObjectByType<TheatreStageDirector>();
                Assert.IsNotNull(director, "TheatreStageDirector ausente na cena Theatre_Gameplay");
                Assert.AreSame(actOne, director.ActOne);
                Assert.AreSame(player, director.Player);
                Assert.IsNotNull(director.FrontSweepCone, "Facho frontal (FrontSweep_Cone) deve estar ligado ao diretor");
                Assert.IsNotNull(director.FrontSweepPool, "Halo de piso do facho frontal (FrontSweep_Pool) deve estar ligado ao diretor");

                Assert.IsFalse(actOne.LowPassFilter.enabled, "Ato I v3 nao usa lowpass");
                Assert.IsNotNull(GameObject.Find("FairyVisual"));
                var fairyView = GameObject.Find("FairyVisual").GetComponent<TheatreFairyView>();
                Assert.IsNotNull(fairyView, "FairyVisual precisa do TheatreFairyView");
                Assert.IsNotNull(fairyView.Player, "A fadinha precisa referenciar a Yuna em tempo de execucao");
                Assert.IsNotNull(GameObject.Find("StageDarkness"));
                Assert.IsNotNull(GameObject.Find("plof"));
                Assert.IsNotNull(GameObject.Find("vaia"));
                Assert.AreEqual(TheatreLandingResult.Ignored, actOne.ReportLanding(false));
                Assert.AreEqual(TheatreActOneState.Traversal, actOne.State);
                Assert.IsTrue(actOne.Machine.IsWaiting);
                Assert.IsFalse(actOne.Machine.AutoWalk);
                actOne.Machine.ReportJumpInput(actOne.Clock.TimeOfBeat(0) + 0.25); // v4.4: fora da janela de 200 ms
                Assert.AreEqual(TheatreActOneState.Falling, actOne.State);
                actOne.Machine.ReportStageFloor();
                Assert.AreEqual(TheatreActOneState.Disturbance, actOne.State);
                Assert.IsFalse(actOne.AdvanceDisturbance(2.4f));
                Assert.IsTrue(actOne.AdvanceDisturbance(0.1f));
                Assert.AreEqual(TheatreActOneState.Traversal, actOne.State);

                // Conclusao do ato abre o AudioLowPassFilter no maximo.
                Assert.IsTrue(actOne.CompleteAct());
                Assert.AreEqual(TheatreActOneController.OpenLowPassCutoffHz, actOne.LowPassFilter.cutoffFrequency, 1f);

                // Flats decorativos + facho presentes e SEM colisor nenhum.
                for (int i = 0; i < DecorativeFlatNames.Length; i++)
                {
                    string flatName = DecorativeFlatNames[i];
                    GameObject flatGo = GameObject.Find(flatName);
                    Assert.IsNotNull(flatGo, "Elemento visual ausente na cena: " + flatName);
                    Collider2D[] flatColliders = flatGo.GetComponentsInChildren<Collider2D>(true);
                    Assert.AreEqual(0, flatColliders.Length, "Elemento visual nao pode ter colisor: " + flatName);
                }

                // Mobilia de gameplay com PlatformEffector2D one-way.
                Transform platforms = GameObject.Find("Platforms").transform;
                var supports = platforms.GetComponentsInChildren<BoxCollider2D>();
                Assert.AreEqual(TheatreCurtainSlide.EntryIndex, supports.Length);
                Array.Sort(supports, (left, right) => left.bounds.center.x.CompareTo(right.bounds.center.x));
                for (int i = 0; i < supports.Length; i++)
                {
                    var box = supports[i];
                    Assert.IsTrue(box.usedByEffector);
                    Assert.AreEqual(TheatreRhythmRoute.SupportWidth(i), box.size.x, 0.001f);
                    Assert.AreEqual(TheatreRhythmRoute.Top(i), box.bounds.max.y, 0.01f);
                    Assert.Greater(box.bounds.max.y, 6f);
                    var effector = box.GetComponent<PlatformEffector2D>();
                    Assert.IsNotNull(effector);
                    Assert.IsTrue(effector.useOneWay);
                    Assert.IsFalse(effector.useSideFriction);
                }

                GameObject floorGo = GameObject.Find("StageFloor");
                Assert.IsNotNull(floorGo);
                var floorBox = floorGo.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(floorBox);
                Assert.IsFalse(floorBox.usedByEffector);
                Assert.IsNull(floorGo.GetComponent<PlatformEffector2D>());

                // Controles compartilhados §15 + D-PAD expandido + multitouch.
                var legacyButtons = UnityEngine.Object.FindObjectsByType<TheatreTouchButton>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                Assert.AreEqual(0, legacyButtons.Length);

                var hud = UnityEngine.Object.FindFirstObjectByType<TheatreHudController>();
                Assert.IsNotNull(hud);
                hud.RebuildControls();

                var dpad = UnityEngine.Object.FindFirstObjectByType<MobileDirectionalPad>();
                Assert.IsNotNull(dpad);
                Assert.IsTrue(dpad.FullRegionDominantAxis);
                Assert.IsFalse(dpad.enabled, "Decorative D-pad has no input handler");
                foreach (UnityEngine.UI.Graphic graphic in dpad.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                {
                    Assert.IsFalse(graphic.raycastTarget, "Decorative D-pad cannot intercept touches");
                }

                var holdButton = UnityEngine.Object.FindFirstObjectByType<MobileHoldButton>();
                Assert.IsNotNull(holdButton);

                player.SetMoveInput(1f);
                var jumpPointer = new PointerEventData(EventSystem.current)
                {
                    pointerId = 2,
                    button = PointerEventData.InputButton.Left
                };
                holdButton.OnPointerDown(jumpPointer);
                Assert.AreEqual(0f, player.ExternalMoveInput, 0.001f, "D-pad is decorative");
                Assert.IsFalse(player.HasPendingJump, "Input alone cannot bypass rhythm validation");
                player.ExecuteRhythmJump();
                Assert.IsTrue(player.HasPendingJump, "Accepted rhythm command buffers the physical jump");
                holdButton.OnPointerUp(jumpPointer);
                Assert.AreEqual(0f, player.ExternalMoveInput, 0.001f, "D-pad is decorative");

                var clip = Resources.Load<AudioClip>(ThemeResourcePath);
                Assert.IsNotNull(clip);

                bool registeredAndEnabled = Array.Exists(
                    EditorBuildSettings.scenes,
                    s => s.path == ScenePath && s.enabled);
                Assert.IsTrue(registeredAndEnabled);

                Assert.IsTrue(player.EnsureRigReady());
                Assert.IsTrue(rigView.IsBuilt);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
    }
}
