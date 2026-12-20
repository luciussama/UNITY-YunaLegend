using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YunaLegend.Shared.Runtime;

namespace YunaLegend.Shared.Tests
{
    public sealed class GlobalPauseMenuPlayModeTests
    {
        [UnityTest]
        public IEnumerator PauseMenuAppearsInGameplaySceneAndFreezesTime()
        {
            yield return SceneManager.LoadSceneAsync("ToyRoom_Gameplay", LoadSceneMode.Single);
            yield return null;
            yield return null;

            GlobalPauseMenu menu = Object.FindFirstObjectByType<GlobalPauseMenu>();
            Assert.That(menu, Is.Not.Null, "O menu de pausa global deve existir na fase.");

            GameObject button = GameObject.Find("GlobalPauseButton");
            Assert.That(button, Is.Not.Null);
            Assert.That(button.activeInHierarchy, Is.True, "O botao de pausa deve estar visivel na fase.");

            menu.SetPaused(true);
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            GameObject panel = GameObject.Find("GlobalPausePanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.activeInHierarchy, Is.True);

            menu.SetPaused(false);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(panel.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator PauseButtonHiddenOnTitleScreen()
        {
            yield return SceneManager.LoadSceneAsync("TitleScreen", LoadSceneMode.Single);
            yield return null;
            yield return null;

            GameObject button = GameObject.Find("GlobalPauseButton");
            Assert.That(button == null || !button.activeInHierarchy, Is.True,
                "A tela de titulo nao deve mostrar o botao de pausa.");
        }
    }
}
