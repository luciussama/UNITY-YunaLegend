using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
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
        public void TheatreScene_HasRecomposedStageTheatreRigAndSharedSection15MobileControls()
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

                // Flats novos da recomposicao do Ato I: casinha, 2 atrizes, maestrina e porta entreaberta.
                GameObject cottageGo = GameObject.Find("Cottage");
                Assert.IsNotNull(cottageGo, "Casinha (Cottage) ausente na cena");
                Assert.IsNull(cottageGo.GetComponent<Collider2D>(), "Casinha nao deve ter colisor");
                StringAssert.EndsWith("/cottage.png", AssetDatabase.GetAssetPath(cottageGo.GetComponent<SpriteRenderer>().sprite));

                Assert.IsNotNull(director.ActressBlue, "Actress_Blue deve estar ligada ao TheatreStageDirector");
                Assert.IsNotNull(director.ActressGreen, "Actress_Green deve estar ligada ao TheatreStageDirector");
                var blueSr = director.ActressBlue.GetComponentInChildren<SpriteRenderer>();
                var greenSr = director.ActressGreen.GetComponentInChildren<SpriteRenderer>();
                Assert.IsNotNull(blueSr);
                Assert.IsNotNull(greenSr);
                StringAssert.EndsWith("/actress_blue.png", AssetDatabase.GetAssetPath(blueSr.sprite));
                StringAssert.EndsWith("/actress_green.png", AssetDatabase.GetAssetPath(greenSr.sprite));

                Assert.IsNotNull(director.Maestrina, "Maestrina deve estar ligada ao TheatreStageDirector");
                var maestrinaSr = director.Maestrina.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(maestrinaSr);
                StringAssert.EndsWith("/maestrina.png", AssetDatabase.GetAssetPath(maestrinaSr.sprite));

                GameObject entranceDoorGo = GameObject.Find("EntranceDoor");
                Assert.IsNotNull(entranceDoorGo, "Porta entreaberta (EntranceDoor) ausente na cena");
                Assert.GreaterOrEqual(entranceDoorGo.GetComponentsInChildren<SpriteRenderer>().Length, 3, "Porta deve ter batente, folha e cunha de luz");

                // O lugar dela na zona de saida (cone + anel).
                var exitZone = UnityEngine.Object.FindFirstObjectByType<TheatreExitZone>();
                Assert.IsNotNull(exitZone, "TheatreExitZone ausente na cena Theatre_Gameplay");
                Assert.IsNotNull(director.HerSpotCone, "Cone de luz do lugar dela deve estar ligado ao diretor");
                Assert.IsNotNull(director.HerSpotRing, "Anel de luz do lugar dela deve estar ligado ao diretor");
                Assert.LessOrEqual(
                    Mathf.Abs(director.HerSpotRing.transform.position.x - exitZone.transform.position.x),
                    0.5f,
                    "O lugar iluminado dela deve estar junto a zona de saida");

                // Controles compartilhados §15: MobileDirectionalPad + MobileHoldButton, zero TheatreTouchButton.
                var legacyButtons = UnityEngine.Object.FindObjectsByType<TheatreTouchButton>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                Assert.AreEqual(0, legacyButtons.Length, "Nao deve existir TheatreTouchButton na cena");

                var hud = UnityEngine.Object.FindFirstObjectByType<TheatreHudController>();
                Assert.IsNotNull(hud, "TheatreHudController ausente na cena");
                hud.RebuildControls();

                var dpad = UnityEngine.Object.FindFirstObjectByType<MobileDirectionalPad>();
                Assert.IsNotNull(dpad, "MobileDirectionalPad compartilhado (§15) ausente na cena");

                var holdButton = UnityEngine.Object.FindFirstObjectByType<MobileHoldButton>();
                Assert.IsNotNull(holdButton, "Botao arredondado compartilhado de pulo (MobileHoldButton) ausente na cena");

                // Multitouch: tocar o pulo com outro ponteiro nao cancela o movimento horizontal ativo.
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
