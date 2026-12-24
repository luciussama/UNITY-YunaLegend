using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YunaLegend.Picnic.Runtime;
using YunaLegend.Presentation;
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
            "HerSpot"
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

                // Por padrao, permanece desligado para nao alterar outras fases.
                Assert.IsFalse(pad.FullRegionDominantAxis, "FullRegionDominantAxis deve iniciar desligado por padrao");

                pad.SetFullRegionDominantAxis(true);
                Assert.IsTrue(pad.FullRegionDominantAxis, "FullRegionDominantAxis deve ativar quando solicitado pelo Teatro");

                Transform hitbox = pad.transform.Find("TouchHitbox");
                Assert.IsNotNull(hitbox, "Camada transparente TouchHitbox deve existir quando a regiao expandida esta ativa");
                var hitboxImg = hitbox.GetComponent<Image>();
                Assert.IsNotNull(hitboxImg);
                Assert.IsTrue(hitboxImg.raycastTarget, "TouchHitbox deve interceptar toques dos cantos e lateral");

                // Lateral esquerda, canto superior esquerdo e canto inferior esquerdo => esquerda (-1).
                Assert.AreEqual(-1f, pad.EvaluateLocalOffset(new Vector2(-130f, 0f)).x, 0.001f);
                Assert.AreEqual(-1f, pad.EvaluateLocalOffset(new Vector2(-65f, 110f)).x, 0.001f);
                Assert.AreEqual(-1f, pad.EvaluateLocalOffset(new Vector2(-65f, -110f)).x, 0.001f);

                // Lateral direita, canto superior direito e canto inferior direito => direita (+1).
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
        public void TheatreScene_HasRecomposedStageOneWayFurnitureExpandedDPadAndNoFlatColliders()
        {
            EditorSceneManager.OpenScene(ScenePath);
            try
            {
                var actOne = UnityEngine.Object.FindFirstObjectByType<TheatreActOneController>();
                Assert.IsNotNull(actOne, "TheatreActOneController ausente na cena Theatre_Gameplay");

                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                Assert.IsNotNull(player, "TheatrePlayerController ausente na cena Theatre_Gameplay");
                Assert.AreEqual("Yuna", player.gameObject.name, "O GO raiz do player deve se chamar 'Yuna'");
                Assert.IsNull(player.GetComponent<SpriteRenderer>(), "O GO raiz 'Yuna' nao deve usar SpriteRenderer");
                StringAssert.StartsWith(
                    "Theatre/YunaRig2D",
                    player.RigResourceRoot,
                    "O rig da Yuna no Teatro deve carregar de Theatre/YunaRig2D");

                var rigView = player.GetComponentInChildren<PicnicYunaRigView>();
                Assert.IsNotNull(rigView, "Yuna deve instanciar o rig 2D real (PicnicYunaRigView)");
                Assert.AreSame(rigView, player.RigView, "TheatrePlayerController deve referenciar o PicnicYunaRigView");

                GameObject prefabSource = PrefabUtility.GetCorrespondingObjectFromSource(rigView.gameObject);
                Assert.IsNotNull(prefabSource, "O visual da Yuna deve ser instancia de prefab");
                Assert.AreEqual(CanonicalYunaRigPrefabPath, AssetDatabase.GetAssetPath(prefabSource));

                var director = UnityEngine.Object.FindFirstObjectByType<TheatreStageDirector>();
                Assert.IsNotNull(director, "TheatreStageDirector ausente na cena Theatre_Gameplay");
                Assert.AreSame(actOne, director.ActOne, "TheatreStageDirector deve apontar para o TheatreActOneController da cena");

                // Plateia em faixa unica.
                Assert.IsNotNull(director.AudienceRoot, "TheatreStageDirector deve apontar para a faixa da plateia");
                Assert.AreEqual(0, director.AudienceRoot.childCount, "A plateia deve ser uma faixa unica");
                var audienceRenderer = director.AudienceRoot.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(audienceRenderer);
                Assert.AreEqual(6, audienceRenderer.sortingOrder);
                StringAssert.EndsWith("/audience.png", AssetDatabase.GetAssetPath(audienceRenderer.sprite));

                // Flats decorativos presentes e SEM colisor nenhum.
                for (int i = 0; i < DecorativeFlatNames.Length; i++)
                {
                    string flatName = DecorativeFlatNames[i];
                    GameObject flatGo = GameObject.Find(flatName);
                    Assert.IsNotNull(flatGo, "Flat decorativo ausente na cena: " + flatName);
                    Collider2D[] flatColliders = flatGo.GetComponentsInChildren<Collider2D>(true);
                    Assert.AreEqual(0, flatColliders.Length, "Flat decorativo nao pode ter colisor: " + flatName);
                }

                // Mobilia de gameplay com PlatformEffector2D one-way (nao trava pulo lateral/por baixo).
                for (int i = 0; i < OneWayFurnitureNames.Length; i++)
                {
                    string furnitureName = OneWayFurnitureNames[i];
                    GameObject furnitureGo = GameObject.Find(furnitureName);
                    Assert.IsNotNull(furnitureGo, "Mobilia de gameplay ausente na cena: " + furnitureName);

                    var box = furnitureGo.GetComponent<BoxCollider2D>();
                    Assert.IsNotNull(box, "BoxCollider2D ausente em " + furnitureName);
                    Assert.IsTrue(box.usedByEffector, furnitureName + " deve ter usedByEffector=true");

                    var effector = furnitureGo.GetComponent<PlatformEffector2D>();
                    Assert.IsNotNull(effector, "PlatformEffector2D ausente em " + furnitureName);
                    Assert.IsTrue(effector.useOneWay, furnitureName + " deve ter PlatformEffector2D one-way ativo");
                    Assert.IsFalse(effector.useSideFriction, furnitureName + " nao deve ter atrito lateral");
                }

                // Chao do palco permanece solido (sem PlatformEffector2D).
                GameObject floorGo = GameObject.Find("StageFloor");
                Assert.IsNotNull(floorGo, "StageFloor ausente na cena");
                var floorBox = floorGo.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(floorBox, "StageFloor deve ter BoxCollider2D solido");
                Assert.IsFalse(floorBox.usedByEffector, "StageFloor deve permanecer solido (usedByEffector=false)");
                Assert.IsNull(floorGo.GetComponent<PlatformEffector2D>(), "StageFloor nao deve usar PlatformEffector2D");

                // O lugar dela na zona de saida (cone + anel).
                var exitZone = UnityEngine.Object.FindFirstObjectByType<TheatreExitZone>();
                Assert.IsNotNull(exitZone, "TheatreExitZone ausente na cena Theatre_Gameplay");
                Assert.IsNotNull(director.HerSpotCone, "Cone de luz do lugar dela deve estar ligado ao diretor");
                Assert.IsNotNull(director.HerSpotRing, "Anel de luz do lugar dela deve estar ligado ao diretor");
                Assert.LessOrEqual(
                    Mathf.Abs(director.HerSpotRing.transform.position.x - exitZone.transform.position.x),
                    0.5f,
                    "O lugar iluminado dela deve estar junto a zona de saida");

                // Controles compartilhados §15 com area expandida ativa no Teatro + multitouch.
                var legacyButtons = UnityEngine.Object.FindObjectsByType<TheatreTouchButton>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                Assert.AreEqual(0, legacyButtons.Length, "Nao deve existir TheatreTouchButton na cena");

                var hud = UnityEngine.Object.FindFirstObjectByType<TheatreHudController>();
                Assert.IsNotNull(hud, "TheatreHudController ausente na cena");
                hud.RebuildControls();

                var dpad = UnityEngine.Object.FindFirstObjectByType<MobileDirectionalPad>();
                Assert.IsNotNull(dpad, "MobileDirectionalPad compartilhado (§15) ausente na cena");
                Assert.IsTrue(dpad.FullRegionDominantAxis, "A area de toque expandida do D-PAD deve estar ativa na cena do Teatro");

                var holdButton = UnityEngine.Object.FindFirstObjectByType<MobileHoldButton>();
                Assert.IsNotNull(holdButton, "Botao arredondado compartilhado de pulo (MobileHoldButton) ausente na cena");

                player.SetMoveInput(1f);
                var jumpPointer = new PointerEventData(EventSystem.current)
                {
                    pointerId = 2,
                    button = PointerEventData.InputButton.Left
                };
                holdButton.OnPointerDown(jumpPointer);
                Assert.AreEqual(1f, player.ExternalMoveInput, 0.001f, "Tocar o pulo em multitouch nao pode zerar o movimento horizontal");
                Assert.IsTrue(player.HasPendingJump, "Tocar o botao de pulo deve acionar o buffer de pulo");
                holdButton.OnPointerUp(jumpPointer);
                Assert.AreEqual(1f, player.ExternalMoveInput, 0.001f, "Soltar o pulo em multitouch nao pode cancelar o direcional segurado");

                var clip = Resources.Load<AudioClip>(ThemeResourcePath);
                Assert.IsNotNull(clip, "AudioClip de Resources TheatreAudio/a-grande-peca-tema-loop nao carregou");

                bool registeredAndEnabled = Array.Exists(
                    EditorBuildSettings.scenes,
                    s => s.path == ScenePath && s.enabled);
                Assert.IsTrue(registeredAndEnabled, "Assets/Scenes/Theatre_Gameplay.unity deve estar habilitada nas Build Settings");

                Assert.IsTrue(player.EnsureRigReady(), "TheatrePlayerController deve inicializar o rig Theatre/YunaRig2D");
                Assert.IsTrue(rigView.IsBuilt, "PicnicYunaRigView deve construir as malhas articuladas com a roupa da rua");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
    }
}
