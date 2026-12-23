using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YunaLegend.Picnic.Runtime;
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
        public void TheatreScene_HasPlayableActOneStageWithPaintedArtBankAndCanonicalYunaRig()
        {
            EditorSceneManager.OpenScene(ScenePath);
            try
            {
                var actOne = UnityEngine.Object.FindFirstObjectByType<TheatreActOneController>();
                Assert.IsNotNull(actOne, "TheatreActOneController ausente na cena Theatre_Gameplay");

                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                Assert.IsNotNull(player, "TheatrePlayerController ausente na cena Theatre_Gameplay");
                Assert.AreEqual("Yuna", player.gameObject.name, "O GO raiz do player deve se chamar 'Yuna'");
                Assert.IsNull(
                    player.GetComponent<SpriteRenderer>(),
                    "O GO raiz 'Yuna' nao deve usar SpriteRenderer (yuna.png procedural removido)");

                var rigView = player.GetComponentInChildren<PicnicYunaRigView>();
                Assert.IsNotNull(rigView, "Yuna deve instanciar o rig 2D real (PicnicYunaRigView)");
                Assert.AreSame(rigView, player.RigView, "TheatrePlayerController deve referenciar o PicnicYunaRigView");

                GameObject prefabSource = PrefabUtility.GetCorrespondingObjectFromSource(rigView.gameObject);
                Assert.IsNotNull(prefabSource, "O visual da Yuna deve ser instancia de prefab");
                Assert.AreEqual(
                    CanonicalYunaRigPrefabPath,
                    AssetDatabase.GetAssetPath(prefabSource),
                    "O visual da Yuna deve vir de DarkRoom_YunaRig2D.prefab");

                var director = UnityEngine.Object.FindFirstObjectByType<TheatreStageDirector>();
                Assert.IsNotNull(director, "TheatreStageDirector ausente na cena Theatre_Gameplay");
                Assert.IsNotNull(director.ActOne, "TheatreStageDirector deve ter actOne ligado");
                Assert.AreSame(actOne, director.ActOne, "TheatreStageDirector deve apontar para o TheatreActOneController da cena");

                Assert.IsNotNull(director.AudienceRoot, "TheatreStageDirector deve apontar para a faixa da plateia");
                Assert.AreEqual(0, director.AudienceRoot.childCount, "A plateia deve ser uma faixa unica sem cabecas filhas individuais");
                var audienceRenderer = director.AudienceRoot.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(audienceRenderer, "A faixa da plateia deve ter SpriteRenderer");
                Assert.AreEqual(6, audienceRenderer.sortingOrder, "A faixa da plateia deve ter sortingOrder 6");
                Assert.IsNotNull(audienceRenderer.sprite, "Sprite da faixa da plateia nao carregou");
                StringAssert.EndsWith("/audience.png", AssetDatabase.GetAssetPath(audienceRenderer.sprite));
                Assert.AreEqual(-3.0f, director.AudienceRoot.position.y, 0.01f, "Centro vertical da faixa da plateia deve ser y=-3.0");
                Assert.AreEqual(24.0f, audienceRenderer.bounds.size.x, 0.05f, "Largura de mundo da faixa da plateia deve ser 24");

                SpriteRenderer[] allSprites = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                for (int i = 0; i < allSprites.Length; i++)
                {
                    Sprite s = allSprites[i].sprite;
                    if (s != null)
                    {
                        string spritePath = AssetDatabase.GetAssetPath(s);
                        StringAssert.DoesNotEndWith("/yuna.png", spritePath, "Nenhum SpriteRenderer pode usar yuna.png");
                        StringAssert.DoesNotEndWith("/audience_head.png", spritePath, "Nenhum SpriteRenderer pode usar audience_head.png");
                    }
                }

                var exitZone = UnityEngine.Object.FindFirstObjectByType<TheatreExitZone>();
                Assert.IsNotNull(exitZone, "TheatreExitZone ausente na cena Theatre_Gameplay");

                var clip = Resources.Load<AudioClip>(ThemeResourcePath);
                Assert.IsNotNull(clip, "AudioClip de Resources TheatreAudio/a-grande-peca-tema-loop nao carregou");

                bool registeredAndEnabled = Array.Exists(
                    EditorBuildSettings.scenes,
                    s => s.path == ScenePath && s.enabled);
                Assert.IsTrue(registeredAndEnabled, "Assets/Scenes/Theatre_Gameplay.unity deve estar habilitada nas Build Settings");

                Assert.IsTrue(player.EnsureRigReady(), "TheatrePlayerController deve inicializar o rig esqueletal 2D da Yuna");
                Assert.IsTrue(rigView.IsBuilt, "PicnicYunaRigView deve estar construido com as malhas articuladas");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
    }
}
