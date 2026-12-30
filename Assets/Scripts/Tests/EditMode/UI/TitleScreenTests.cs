using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YunaLegend.UI;

namespace YunaLegend.Tests
{
    /// <summary>
    /// Tela de entrada: menu canonico, cena de destino e persistencia de preferencias.
    /// </summary>
    [TestFixture]
    public class TitleScreenTests
    {
        [Test]
        public void TitleScene_HasCanonicalMenuAndController()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/TitleScreen.unity");
            try
            {
                var controller = UnityEngine.Object.FindFirstObjectByType<TitleScreenController>();
                Assert.IsNotNull(controller, "TitleScreenController ausente");
                Assert.AreEqual("TheatreDance_Gameplay", controller.GameplaySceneName);

                Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<Canvas>(), "Canvas ausente");
                Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<EventSystem>(), "EventSystem ausente");

                var texts = UnityEngine.Object.FindObjectsByType<Text>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                string joined = string.Join("|", Array.ConvertAll(texts, t => t.text));
                StringAssert.Contains("Novo jogo", joined);
                StringAssert.Contains("Carregar jogo", joined);
                StringAssert.Contains("Modo fácil", joined);
                StringAssert.Contains("Desativado", joined);

                var buttons = UnityEngine.Object.FindObjectsByType<Button>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.GreaterOrEqual(buttons.Length, 4, "Menu canonico tem ao menos quatro botoes");

                var swing = UnityEngine.Object.FindFirstObjectByType<TitleLegSwing>();
                Assert.IsNotNull(swing, "Perna da menina deve balancar na tela de entrada");
                Assert.Greater(swing.AmplitudeDegrees, 0f);
                var legImage = swing.GetComponent<Image>();
                Assert.IsNotNull(legImage);
                Assert.IsNotNull(legImage.sprite, "Sprite da perna ausente");

                var selector = UnityEngine.Object.FindFirstObjectByType<TitlePhaseSelector>();
                Assert.IsNotNull(selector, "Bandeirinha de fases ausente");
                Assert.GreaterOrEqual(selector.ItemCount, 1, "Dropdown precisa listar ao menos uma fase");
                Assert.AreEqual("TheatreDance_Gameplay", selector.CurrentPhaseScene);
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void PhaseSelector_ClipsScrollableRowsAndRevealsCityOnKeyboardFocus()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/TitleScreen.unity");
            try
            {
                var selector = UnityEngine.Object.FindFirstObjectByType<TitlePhaseSelector>();
                var events = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
                typeof(EventSystem).GetMethod("OnEnable",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(events, null);
                selector.Open();
                var scroll = UnityEngine.Object.FindFirstObjectByType<ScrollRect>();
                Assert.IsNotNull(scroll);
                Assert.IsFalse(scroll.horizontal);
                Assert.IsTrue(scroll.vertical);
                Assert.IsNotNull(scroll.verticalScrollbar);
                Assert.AreEqual(Vector2.zero, scroll.verticalScrollbar.handleRect.sizeDelta);
                Assert.IsNotNull(scroll.viewport.GetComponent<RectMask2D>());
                Assert.Greater(scroll.content.rect.height, scroll.viewport.rect.height);
                var buttons = scroll.content.GetComponentsInChildren<Button>();
                Assert.AreEqual(selector.ItemCount, buttons.Length);
                var cityButton = System.Array.Find(buttons, button => button.GetComponentInChildren<Text>().text.Contains("Cidade"));
                StringAssert.Contains("Cidade", cityButton.GetComponentInChildren<Text>().text);
                var last = buttons[buttons.Length - 1];
                StringAssert.Contains("↳ A Peça — Dança", last.GetComponentInChildren<Text>().text);
                EventSystem.current.SetSelectedGameObject(last.gameObject);
                typeof(TitlePhaseSelector).GetMethod("LateUpdate",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(selector, null);
                Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, last.transform);
                Assert.GreaterOrEqual(bounds.min.y, scroll.viewport.rect.yMin - 0.1f);
                Assert.LessOrEqual(bounds.max.y, scroll.viewport.rect.yMax + 0.1f);
                selector.Close();
                selector.Open();
                Assert.AreEqual(1f, scroll.verticalNormalizedPosition, 0.001f);
                Assert.AreEqual(1, scroll.GetComponents<ScrollRect>().Length);
            }
            finally
            {
                var events = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
                if (events != null)
                {
                    events.SetSelectedGameObject(null);
                    typeof(EventSystem).GetMethod("OnDisable",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(events, null);
                }
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            }
        }

        [TestCase(true, false, 0)]
        [TestCase(true, true, 0)]
        [TestCase(false, true, 2)]
        [TestCase(false, false, 1)]
        public void ShortcutDoesNotReplaceNormalPlayerDefault(bool forceFirst, bool editor, int expected)
        {
            string[] labels = { "Primeira fase", "A Grande Peça", "↳ A Peça — Dança" };
            Assert.AreEqual(expected, TitlePhaseSelector.ResolveInitialPhaseIndex(forceFirst, editor, labels));
        }

        [Test]
        public void DanceShortcutUsesTheSameSceneSubOptionMechanismAsFlowerHouse()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/TitleScreen.unity");
            try
            {
                var selector = UnityEngine.Object.FindFirstObjectByType<TitlePhaseSelector>();
                var data = new UnityEditor.SerializedObject(selector);
                var scenes = data.FindProperty("itemScenes");
                var buttons = data.FindProperty("itemButtons");
                var labels = data.FindProperty("itemLabels");
                int theatre = -1;
                int flowers = -1;
                for (int i = 0; i < scenes.arraySize; i++)
                {
                    if (scenes.GetArrayElementAtIndex(i).stringValue == "Theatre_Gameplay") theatre = i;
                    if (scenes.GetArrayElementAtIndex(i).stringValue == "FlowerHouse_Gameplay") flowers = i;
                }
                Assert.GreaterOrEqual(theatre, 0);
                Assert.GreaterOrEqual(flowers, 0);
                Assert.AreEqual("TheatreDance_Gameplay", scenes.GetArrayElementAtIndex(theatre + 1).stringValue);
                var flowerButton = (Button)buttons.GetArrayElementAtIndex(flowers).objectReferenceValue;
                var danceButton = (Button)buttons.GetArrayElementAtIndex(theatre + 1).objectReferenceValue;
                Assert.AreEqual(flowerButton.GetType(), danceButton.GetType());
                Assert.AreEqual(flowerButton.transform.parent, danceButton.transform.parent);
                StringAssert.StartsWith("↳", ((Text)labels.GetArrayElementAtIndex(theatre + 1).objectReferenceValue).text);
                Assert.AreEqual(11, selector.ItemCount);
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void TitleScene_PhaseSelectorListsHaveFullParityAndIncludeDanceShortcutLabel()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/TitleScreen.unity");
            try
            {
                var selector = UnityEngine.Object.FindFirstObjectByType<TitlePhaseSelector>();
                Assert.IsNotNull(selector, "TitlePhaseSelector ausente em TitleScreen.unity");
                var data = new UnityEditor.SerializedObject(selector);
                var buttons = data.FindProperty("itemButtons");
                var labels = data.FindProperty("itemLabels");
                var scenes = data.FindProperty("itemScenes");

                Assert.AreEqual(scenes.arraySize, buttons.arraySize,
                    "itemButtons deve ter exatamente o mesmo tamanho de itemScenes na cena real.");
                Assert.AreEqual(scenes.arraySize, labels.arraySize,
                    "itemLabels deve ter exatamente o mesmo tamanho de itemScenes na cena real.");
                Assert.AreEqual(11, scenes.arraySize, "TitleScreen.unity deve serializar todas as 11 entradas de fase.");

                int danceIndex = -1;
                for (int i = 0; i < scenes.arraySize; i++)
                {
                    var button = buttons.GetArrayElementAtIndex(i).objectReferenceValue as Button;
                    var label = labels.GetArrayElementAtIndex(i).objectReferenceValue as Text;
                    string sceneName = scenes.GetArrayElementAtIndex(i).stringValue;

                    Assert.IsNotNull(button, $"Botao nulo no indice {i} ({sceneName})");
                    Assert.IsNotNull(label, $"Label nulo no indice {i} ({sceneName})");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(sceneName), $"Cena vazia no indice {i}");
                    Assert.IsTrue(button.gameObject.activeSelf, $"Botao inativo no indice {i} ({sceneName})");
                    Assert.IsTrue(label.gameObject.activeSelf, $"Label inativo no indice {i} ({sceneName})");
                    Assert.IsTrue(label.transform.IsChildOf(button.transform),
                        $"Label no indice {i} nao pertence ao botao correspondente.");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(label.text), $"Texto vazio no indice {i} ({sceneName})");

                    if (sceneName == "TheatreDance_Gameplay")
                    {
                        danceIndex = i;
                    }
                }

                Assert.GreaterOrEqual(danceIndex, 1, "TheatreDance_Gameplay nao encontrada em itemScenes.");
                Assert.AreEqual("Theatre_Gameplay", scenes.GetArrayElementAtIndex(danceIndex - 1).stringValue,
                    "Atalho da danca deve vir imediatamente apos A Grande Peca.");
                var danceLabel = labels.GetArrayElementAtIndex(danceIndex).objectReferenceValue as Text;
                Assert.AreEqual("↳ A Peça — Dança", danceLabel.text,
                    "Label canonico do atalho da danca deve existir na cena real TitleScreen.unity.");
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void TitleScene_IsFirstInBuildSettings()
        {
            var scenes = UnityEditor.EditorBuildSettings.scenes;
            Assert.GreaterOrEqual(scenes.Length, 2, "Build Settings deve ter entrada + gameplay");
            Assert.AreEqual("Assets/Scenes/TitleScreen.unity", scenes[0].path);
            Assert.AreEqual("Assets/Art/Illustrated25D/Environment/Stage2Runtime/Fase-Jogavel-Completa.unity", scenes[1].path);
        }

        [TestCase(true, false, false, true, TestName = "WebGL player forca primeira fase")]
        [TestCase(false, true, false, true, TestName = "Android player forca primeira fase")]
        [TestCase(true, false, true, false, TestName = "Editor com target WebGL nao forca")]
        [TestCase(false, true, true, false, TestName = "Editor com target Android nao forca")]
        [TestCase(false, false, false, false, TestName = "Player desktop nao forca")]
        [TestCase(false, false, true, false, TestName = "Editor desktop nao forca")]
        public void ForceFirstStageForPlatform_OnlyPlayerWebglOrAndroid(bool webgl, bool android, bool editor, bool expected)
        {
            Assert.AreEqual(expected, TitleScreenController.ForceFirstStageForPlatform(webgl, android, editor));
        }

        [Test]
        public void ShouldForceFirstStageOnStart_IsFalseInEditor()
        {
            Assert.IsFalse(TitleScreenController.ShouldForceFirstStageOnStart(),
                "No Editor a fase nova fica pre-selecionada; a regra so vale em player");
        }

        [Test]
        public void PhaseSelectorInitialization_PreservesNewGameFocus_ButCloseRestoresFlag()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/TitleScreen.unity");
            try
            {
                var controller = UnityEngine.Object.FindFirstObjectByType<TitleScreenController>();
                var selector = UnityEngine.Object.FindFirstObjectByType<TitlePhaseSelector>();
                // Reproduce the startup order that previously replaced New Game with the flag.
                const System.Reflection.BindingFlags lifecycle =
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var events = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
                typeof(EventSystem).GetMethod("OnEnable", lifecycle).Invoke(events, null);
                typeof(TitleScreenController).GetMethod("Start", lifecycle).Invoke(controller, null);
                Assert.AreEqual("Botao_Novojogo", EventSystem.current.currentSelectedGameObject.name);
                typeof(TitlePhaseSelector).GetMethod("Start", lifecycle).Invoke(selector, null);
                Assert.IsFalse(selector.IsOpen);
                Assert.AreEqual("Botao_Novojogo", EventSystem.current.currentSelectedGameObject.name);
                selector.Open();
                Assert.IsTrue(selector.IsOpen);
                selector.Close();
                Assert.IsFalse(selector.IsOpen);
                Assert.AreEqual("Bandeira_Fases", EventSystem.current.currentSelectedGameObject.name);
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void EasyModeAndVolume_ArePersistedInPlayerPrefs()
        {
            bool previousEasy = TitleScreenController.EasyMode;
            float previousVolume = TitleScreenController.MasterVolume;
            try
            {
                TitleScreenController.EasyMode = true;
                Assert.IsTrue(TitleScreenController.EasyMode);
                TitleScreenController.EasyMode = false;
                Assert.IsFalse(TitleScreenController.EasyMode);

                TitleScreenController.MasterVolume = 0.35f;
                Assert.AreEqual(0.35f, TitleScreenController.MasterVolume, 0.001f);
            }
            finally
            {
                TitleScreenController.EasyMode = previousEasy;
                TitleScreenController.MasterVolume = previousVolume;
            }
        }

        [Test]
        public void TitleScreenResponsiveLayout_SwitchesBetweenPortraitAndLandscape()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvasRect = canvasGo.GetComponent<RectTransform>();
            var artGo = new GameObject("Art_Container", typeof(RectTransform));
            artGo.transform.SetParent(canvasGo.transform, false);
            var artRect = artGo.GetComponent<RectTransform>();
            var leftShade = new GameObject("Sombra_Lateral");
            var bottomScrim = new GameObject("Sombra_Inferior");
            var titleGo = new GameObject("Titulo", typeof(RectTransform), typeof(Text));
            var newGameGo = new GameObject("Novo", typeof(RectTransform));
            var footerGo = new GameObject("Rodape", typeof(RectTransform));

            try
            {
                var layout = canvasGo.AddComponent<TitleScreenResponsiveLayout>();
                layout.Configure(
                    canvasRect,
                    artRect,
                    leftShade,
                    bottomScrim,
                    titleGo.GetComponent<Text>(),
                    newGameGo.GetComponent<RectTransform>(),
                    null,
                    null,
                    null,
                    footerGo.GetComponent<RectTransform>(),
                    null,
                    null,
                    null,
                    null,
                    null,
                    null);

                canvasRect.sizeDelta = new Vector2(1920f, 1080f);
                layout.ApplyLayout(force: true);
                Assert.IsTrue(leftShade.activeSelf, "Paisagem deve manter sombra lateral");
                Assert.IsFalse(bottomScrim.activeSelf, "Paisagem nao deve ativar gradiente inferior");
                Assert.AreEqual(0f, artRect.anchoredPosition.x, 0.5f);

                canvasRect.sizeDelta = new Vector2(979f, 2118f);
                layout.ApplyLayout(force: true);
                Assert.IsFalse(leftShade.activeSelf, "Retrato deve ocultar sombra lateral");
                Assert.IsTrue(bottomScrim.activeSelf, "Retrato deve ativar gradiente superior");
                Assert.Less(artRect.anchoredPosition.x, -100f, "Retrato deve centralizar a menina na poltrona");
                Assert.Greater(artRect.sizeDelta.x, canvasRect.sizeDelta.x);
                Assert.AreEqual(1f, newGameGo.GetComponent<RectTransform>().anchorMin.y, 0.001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
                UnityEngine.Object.DestroyImmediate(leftShade);
                UnityEngine.Object.DestroyImmediate(bottomScrim);
                UnityEngine.Object.DestroyImmediate(titleGo);
                UnityEngine.Object.DestroyImmediate(newGameGo);
                UnityEngine.Object.DestroyImmediate(footerGo);
            }
        }

        [Test]
        public void TitleScene_PhaseSelector_ListsArenaAndSetsDestination()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/TitleScreen.unity");
            try
            {
                var controller = UnityEngine.Object.FindFirstObjectByType<TitleScreenController>();
                var selector = UnityEngine.Object.FindFirstObjectByType<TitlePhaseSelector>();
                Assert.IsNotNull(controller);
                Assert.IsNotNull(selector);
                Assert.GreaterOrEqual(selector.ItemCount, 3, "Bandeirinha deve listar Fase 1, Toy Room e Arena.");

                selector.Open();
                Assert.IsTrue(selector.IsOpen);
                var item2 = UnityEngine.GameObject.Find("Fase_02")?.GetComponent<Button>();
                Assert.IsNotNull(item2, "Botao Fase_02 (Arena Imaginaria) deve existir no dropdown.");
                var label2 = item2.GetComponentInChildren<Text>();
                Assert.IsNotNull(label2);
                StringAssert.Contains("Arena", label2.text);
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            }
        }
    }
}
