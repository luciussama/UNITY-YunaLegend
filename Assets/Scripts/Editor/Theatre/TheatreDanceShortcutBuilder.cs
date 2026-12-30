using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Theatre.Core;
using YunaLegend.UI;

namespace YunaLegend.EditorScripts
{
    /// <summary>Authors a scene alias from the canonical theatre and one existing-style submenu row.</summary>
    public static class TheatreDanceShortcutBuilder
    {
        public const string ShortcutScenePath = "Assets/Scenes/TheatreDance_Gameplay.unity";
        private const string TitleScenePath = "Assets/Scenes/TitleScreen.unity";

        [MenuItem("YunaLegend/Fase 9 - Teatro/Atualizar atalho da dança", false, 35)]
        public static void Build()
        {
            // Same serialized content and GUID references; no second platform/art factory.
            // Preserve the alias GUID on subsequent updates, and never rewrite the source scene.
            if (File.Exists(ShortcutScenePath))
            {
                File.Copy(TheatreSceneBuilder.ScenePath, ShortcutScenePath, true);
                AssetDatabase.ImportAsset(ShortcutScenePath, ImportAssetOptions.ForceUpdate);
            }
            else if (!AssetDatabase.CopyAsset(TheatreSceneBuilder.ScenePath, ShortcutScenePath))
            {
                throw new InvalidOperationException("Could not create theatre dance shortcut scene.");
            }
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(scene => scene.path == ShortcutScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ShortcutScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            UpdateTitleScene();
            AssetDatabase.SaveAssets();
            Debug.Log("THEATRE_DANCE_SHORTCUT_OK " + ShortcutScenePath);
        }

        private static void UpdateTitleScene()
        {
            string original = File.ReadAllText(TitleScenePath);
            var scene = EditorSceneManager.OpenScene(TitleScenePath);
            var selector = UnityEngine.Object.FindFirstObjectByType<TitlePhaseSelector>();
            var serialized = new SerializedObject(selector);
            var scenes = serialized.FindProperty("itemScenes");
            var buttons = serialized.FindProperty("itemButtons");
            var labels = serialized.FindProperty("itemLabels");
            int index = -1;
            for (int i = 0; i < scenes.arraySize; i++)
            {
                if (scenes.GetArrayElementAtIndex(i).stringValue == TheatreDanceEntryPolicy.ShortcutScene)
                {
                    index = i;
                }
            }
            if (index < 0)
            {
                index = scenes.arraySize;
                int templateIndex = Enumerable.Range(0, scenes.arraySize).First(i =>
                    scenes.GetArrayElementAtIndex(i).stringValue == "FlowerHouse_Gameplay");
                var template = (Button)buttons.GetArrayElementAtIndex(templateIndex).objectReferenceValue;
                var row = UnityEngine.Object.Instantiate(template.gameObject, template.transform.parent, false);
                row.name = "Fase_" + index.ToString("D2");
                var rect = row.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -(44f + index * 50f));
                Text label = row.GetComponentInChildren<Text>();
                label.text = TheatreDanceEntryPolicy.ShortcutLabel;
                label.fontSize = 28;
                rect.sizeDelta = new Vector2(-28f, 44f);
                scenes.arraySize++;
                buttons.arraySize++;
                labels.arraySize++;
                scenes.GetArrayElementAtIndex(index).stringValue = TheatreDanceEntryPolicy.ShortcutScene;
                buttons.GetArrayElementAtIndex(index).objectReferenceValue = row.GetComponent<Button>();
                labels.GetArrayElementAtIndex(index).objectReferenceValue = label;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var controller = UnityEngine.Object.FindFirstObjectByType<TitleScreenController>();
            var owner = new SerializedObject(controller);
            owner.FindProperty("gameplaySceneName").stringValue = TheatreDanceEntryPolicy.ShortcutScene;
            owner.FindProperty("selectedPhaseScene").stringValue = TheatreDanceEntryPolicy.ShortcutScene;
            owner.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
            PreserveExistingMenuAppearance(original);
            AssetDatabase.ImportAsset(TitleScenePath, ImportAssetOptions.ForceUpdate);
        }

        private static void PreserveExistingMenuAppearance(string original)
        {
            // ExecuteAlways responsive previews must not be baked into unrelated menu objects.
            const string pattern = @"^--- !u!\d+ &(-?\d+).*?(?=^--- !u!|\z)";
            var options = RegexOptions.Multiline | RegexOptions.Singleline;
            var previous = Regex.Matches(original, pattern, options).Cast<Match>()
                .ToDictionary(match => match.Groups[1].Value, match => match.Value);
            string current = File.ReadAllText(TitleScenePath);
            var children = new Regex(@"^  m_Children:\n(?:  - .*\n)*", RegexOptions.Multiline);
            string merged = Regex.Replace(current, pattern, match =>
            {
                string block = match.Value;
                if (!previous.TryGetValue(match.Groups[1].Value, out string saved)
                    || block.Contains("::YunaLegend.UI.TitlePhaseSelector\n")
                    || block.Contains("::YunaLegend.UI.TitleScreenController\n"))
                {
                    return block;
                }
                Match childList = children.Match(block);
                return childList.Success && children.IsMatch(saved)
                    ? children.Replace(saved, _ => childList.Value, 1) : saved;
            }, options);
            File.WriteAllText(TitleScenePath, merged);
        }
    }
}
