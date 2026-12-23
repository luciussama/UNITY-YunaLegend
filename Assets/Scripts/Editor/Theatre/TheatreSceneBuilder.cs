using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.EditorScripts
{
    /// <summary>
    /// Constroi a cena da fase do Teatro, "A Grande Peça" (fundação do Ato I):
    /// câmera 2D lateral e o GameObject TheatreActOne com AudioSource +
    /// TheatreActOneController, como manda o README do módulo Theatre.
    /// O palco jogável dos Atos I–V entra nas próximas frentes; aqui é a
    /// fiação mínima para a cena existir, ser cadastrada (seção 8 do
    /// AGENTS.md) e abrir no Editor já tocando a grade oficial.
    /// </summary>
    public static class TheatreSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Theatre_Gameplay.unity";

        [MenuItem("YunaLegend/Fase 9 - Teatro/Reconstruir Cena (A Grande Peça)", false, 30)]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.01f, 0.05f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            cameraGo.AddComponent<AudioListener>();

            var actGo = new GameObject("TheatreActOne");
            var audioSource = actGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            var controller = actGo.AddComponent<TheatreActOneController>();

            var serialized = new SerializedObject(controller);
            var musicSourceProp = serialized.FindProperty("musicSource");
            if (musicSourceProp != null)
            {
                musicSourceProp.objectReferenceValue = audioSource;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log("THEATRE_SCENE_BUILT " + ScenePath);
        }

        public static void BuildAllAndRefreshTitle()
        {
            Build();
            TitleScreenBuilder.Build();
        }
    }
}
