using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.Theatre.Tests
{
    [TestFixture]
    public sealed class TheatreSceneTests
    {
        private const string ScenePath = "Assets/Scenes/Theatre_Gameplay.unity";
        private const string ThemeResourcePath = "TheatreAudio/a-grande-peca-tema-loop";

        [Test]
        public void TheatreScene_HasPlayableActOneStageWiringAndBuildRegistration()
        {
            EditorSceneManager.OpenScene(ScenePath);
            try
            {
                var actOne = UnityEngine.Object.FindFirstObjectByType<TheatreActOneController>();
                Assert.IsNotNull(actOne, "TheatreActOneController ausente na cena Theatre_Gameplay");

                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                Assert.IsNotNull(player, "TheatrePlayerController ausente na cena Theatre_Gameplay");

                var director = UnityEngine.Object.FindFirstObjectByType<TheatreStageDirector>();
                Assert.IsNotNull(director, "TheatreStageDirector ausente na cena Theatre_Gameplay");
                Assert.IsNotNull(director.ActOne, "TheatreStageDirector deve ter actOne ligado");
                Assert.AreSame(actOne, director.ActOne, "TheatreStageDirector deve apontar para o TheatreActOneController da cena");

                var exitZone = UnityEngine.Object.FindFirstObjectByType<TheatreExitZone>();
                Assert.IsNotNull(exitZone, "TheatreExitZone ausente na cena Theatre_Gameplay");

                var clip = Resources.Load<AudioClip>(ThemeResourcePath);
                Assert.IsNotNull(clip, "AudioClip de Resources TheatreAudio/a-grande-peca-tema-loop nao carregou");

                bool registeredAndEnabled = Array.Exists(
                    EditorBuildSettings.scenes,
                    s => s.path == ScenePath && s.enabled);
                Assert.IsTrue(registeredAndEnabled, "Assets/Scenes/Theatre_Gameplay.unity deve estar habilitada nas Build Settings");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
    }
}
