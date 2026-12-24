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

        private static readonly string[] OneWayFurnitureNames =
        {
            "Table_Left",
            "Table_Right",
            "Book_1",
            "Book_2",
            "Book_3",
            "Step_1",
            "Step_2",
            "Step_3"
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
        public void TheatreScene_HasActOneV2ClockSweepBeamMuffledLowPassOneWayFurnitureAndExpandedDPad()
        {
            EditorSceneManager.OpenScene(ScenePath);
            try
            {
                var actOne = UnityEngine.Object.FindFirstObjectByType<TheatreActOneController>();
                Assert.IsNotNull(actOne, "TheatreActOneController ausente na cena Theatre_Gameplay");
                actOne.EnsureInitialized();

                // Recompensa musical: AudioLowPassFilter ~1200 Hz no Traversal, abrindo completo no ActComplete,
                // e retorno sem game over ao checkpoint ato1-musica (barra 0).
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

                // Reacao de Vista!: atrizes ficam em alerta por 1 compasso e player volta ao checkpoint (-10.6, 1.0).
                player.transform.position = new Vector3(-3.0f, 0.70f, 0f);
                director.TriggerSpottedReturn();
                Assert.AreEqual(-10.6f, player.transform.position.x, 0.01f);
                Assert.Greater(director.ActressAlertRemainingSeconds, 2.0f);

                // Timeout: apaga a luz do lugar dela brevemente e retorna ao checkpoint sem game over.
                player.transform.position = new Vector3(4.0f, 1.50f, 0f);
                director.TriggerTimeoutReturn();
                Assert.AreEqual(-10.6f, player.transform.position.x, 0.01f);
                Assert.Greater(director.SpotBlackoutRemainingSeconds, 0.4f);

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
                for (int i = 0; i < OneWayFurnitureNames.Length; i++)
                {
                    string furnitureName = OneWayFurnitureNames[i];
                    GameObject furnitureGo = GameObject.Find(furnitureName);
                    Assert.IsNotNull(furnitureGo, "Mobilia de gameplay ausente na cena: " + furnitureName);

                    var box = furnitureGo.GetComponent<BoxCollider2D>();
                    Assert.IsNotNull(box);
                    Assert.IsTrue(box.usedByEffector);

                    var effector = furnitureGo.GetComponent<PlatformEffector2D>();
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

                var holdButton = UnityEngine.Object.FindFirstObjectByType<MobileHoldButton>();
                Assert.IsNotNull(holdButton);

                player.SetMoveInput(1f);
                var jumpPointer = new PointerEventData(EventSystem.current)
                {
                    pointerId = 2,
                    button = PointerEventData.InputButton.Left
                };
                holdButton.OnPointerDown(jumpPointer);
                Assert.AreEqual(1f, player.ExternalMoveInput, 0.001f);
                Assert.IsTrue(player.HasPendingJump);
                holdButton.OnPointerUp(jumpPointer);
                Assert.AreEqual(1f, player.ExternalMoveInput, 0.001f);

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
