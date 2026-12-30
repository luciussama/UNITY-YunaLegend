using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreDanceShortcutTests
    {
        [TestCase("Theatre_Gameplay", false, 0.45f)]
        [TestCase("TheatreDance_Gameplay", true, 0f)]
        public void EntryPolicySeparatesShortcutAndPreservesNormalWarmth(string scene, bool shortcut, float warmth)
        {
            Assert.That(TheatreDanceEntryPolicy.IsTheatre(scene));
            Assert.That(TheatreDanceEntryPolicy.IsShortcut(scene), Is.EqualTo(shortcut));
            Assert.That(TheatreDanceEntryPolicy.InitialWarmth(scene), Is.EqualTo(warmth));
            Assert.That(TheatreDanceEntryPolicy.IsTheatre("City_Gameplay"), Is.False);
            var chart = JsonUtility.FromJson<TheatreDanceChart>(Resources.Load<TextAsset>("TheatreDance/chart-inc1").text);
            var run = new TheatreDanceRun(chart, false, TheatreDanceEntryPolicy.InitialWarmth(scene));
            Assert.That(run.Warmth, Is.EqualTo(warmth));
            Assert.That(run.Hits, Is.Zero);
            Assert.That(run.Mistakes, Is.Zero);
            Assert.That(run.Resolved(0), Is.False);
            Assert.That(run.Phase, Is.EqualTo(TheatreDancePhase.Entrance));
        }

        [Test]
        public void ShortcutSceneReusesCanonicalSceneAndIsRegisteredWithoutChangingFirstStage()
        {
            const string path = "Assets/Scenes/TheatreDance_Gameplay.unity";
            CollectionAssert.AreEqual(File.ReadAllBytes("Assets/Scenes/Theatre_Gameplay.unity"), File.ReadAllBytes(path));
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.Not.EqualTo(AssetDatabase.AssetPathToGUID("Assets/Scenes/Theatre_Gameplay.unity")));
            Assert.That(EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == path));
            Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo("Assets/Scenes/TitleScreen.unity"));
            StringAssert.EndsWith("Fase-Jogavel-Completa.unity", EditorBuildSettings.scenes[1].path);
        }

        [Test]
        public void ShortcutBuildsFreshDanceBeforeActOneAndDoesNotWriteProgressOrCompletion()
        {
            string[] keys = { "YunaLegend.Checkpoint", "YunaLegend.Checkpoint.Backup" };
            bool[] existed = keys.Select(PlayerPrefs.HasKey).ToArray();
            string[] values = keys.Select(key => PlayerPrefs.GetString(key)).ToArray();
            bool completionExisted = PlayerPrefs.HasKey(TheatreDanceController.CompletedPrefKey);
            int completion = PlayerPrefs.GetInt(TheatreDanceController.CompletedPrefKey);
            try
            {
                PlayerPrefs.SetString(keys[0], "preserve-primary");
                PlayerPrefs.SetString(keys[1], "preserve-backup");
                PlayerPrefs.SetInt(TheatreDanceController.CompletedPrefKey, 17);
                EditorSceneManager.OpenScene("Assets/Scenes/TheatreDance_Gameplay.unity");
                var director = Object.FindFirstObjectByType<TheatreStageDirector>();
                var host = new GameObject("ShortcutFixture");
                var flow = host.AddComponent<TheatreDanceFlow>();
                flow.Begin();
                var controller = host.GetComponent<TheatreDanceController>();
                Assert.That(controller, Is.Not.Null);
                Assert.That(director.gameObject.activeSelf, Is.False);
                var run = (TheatreDanceRun)typeof(TheatreDanceController).GetField("run", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller);
                Assert.That(run.Warmth, Is.Zero);
                Assert.That(run.Hits, Is.Zero);
                Assert.That(run.Mistakes, Is.Zero);
                Assert.That(host.GetComponentsInChildren<YunaLegend.Picnic.Runtime.PicnicYunaRigView>(true).Length, Is.Zero);
                var cast = host.GetComponentInChildren<TheatreDanceCast>();
                Assert.That(cast, Is.Not.Null);
                Assert.That(cast.BackdropSprite != null && cast.BackdropSprite.name == "palco-vazio", Is.True);
                Assert.That(cast.DancerAnimator(TheatreDanceDancerId.Azul).avatar.isHuman, Is.True);
                Assert.That(cast.DancerAnimator(TheatreDanceDancerId.Yuna).avatar.isHuman, Is.True);
                Assert.That(cast.DancerAnimator(TheatreDanceDancerId.Amarela).avatar.isHuman, Is.True);
                Assert.That(cast.DancerRenderer(TheatreDanceDancerId.Azul).sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
                Assert.That(cast.DancerRenderer(TheatreDanceDancerId.Yuna).sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
                Assert.That(cast.DancerRenderer(TheatreDanceDancerId.Amarela).sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
                Assert.That(host.GetComponent<AudioSource>().time, Is.EqualTo(0f));
                Assert.That(PlayerPrefs.GetString(keys[0]), Is.EqualTo("preserve-primary"));
                Assert.That(PlayerPrefs.GetString(keys[1]), Is.EqualTo("preserve-backup"));
                Assert.That(PlayerPrefs.GetInt(TheatreDanceController.CompletedPrefKey), Is.EqualTo(17));
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                for (int i = 0; i < keys.Length; i++)
                {
                    if (existed[i])
                    {
                        PlayerPrefs.SetString(keys[i], values[i]);
                    }
                    else
                    {
                        PlayerPrefs.DeleteKey(keys[i]);
                    }
                }
                if (completionExisted)
                {
                    PlayerPrefs.SetInt(TheatreDanceController.CompletedPrefKey, completion);
                }
                else
                {
                    PlayerPrefs.DeleteKey(TheatreDanceController.CompletedPrefKey);
                }
            }
        }
    }
}
