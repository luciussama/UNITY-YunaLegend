using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using YunaLegend.FlowerHouse.Runtime;

namespace YunaLegend.EditorScripts
{
    /// <summary>
    /// Constroi a cena jogavel da microfase "A Casa de Flores" (subfase da Cidade Noturna).
    /// </summary>
    public static class FlowerHouseSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/FlowerHouse_Gameplay.unity";

        [MenuItem("YunaLegend/Fase 8 - Cidade Noturna/Subfase - A Casa de Flores/Reconstruir Cena", false, 30)]
        public static void Build()
        {
            ConfigureFlowerHouseTextures();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var managerGo = new GameObject("HerdingPhaseManager");
            managerGo.AddComponent<HerdingPhaseManager>();

            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            _ = eventSystemGo;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log("FLOWER_HOUSE_SCENE_BUILT " + ScenePath);
        }

        /// <summary>
        /// Renders the canonical blue Nanda 3D fairy model (prop_nanda_fairy.obj) into crisp 4-frame
        /// 2D orthographic sprite strips for Down, Up, and Side flight directions so player-controlled
        /// 360-degree flight rotates Nanda naturally in every direction.
        /// </summary>
        public static void BakeNanda4DirSprites()
        {
            GameObject prefab = Resources.Load<GameObject>("CityProps/prop_nanda_fairy");
            Texture2D albedo = Resources.Load<Texture2D>("CityProps/prop_nanda_fairy_albedo");
            if (prefab == null)
            {
                Debug.LogWarning("[FlowerHouseSceneBuilder] prop_nanda_fairy not found in Resources/CityProps.");
                return;
            }

            const string outDir = "Assets/Art/FlowerHouse/Resources/FlowerHouse/NandaSprites";
            System.IO.Directory.CreateDirectory(outDir);

            var tempScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _ = tempScene;

            var modelGo = Object.Instantiate(prefab);
            modelGo.transform.position = Vector3.zero;
            modelGo.transform.rotation = Quaternion.identity;

            Shader litShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
            var mat = new Material(litShader);
            if (albedo != null)
            {
                mat.mainTexture = albedo;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);

            Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            foreach (var r in modelGo.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = mat;
                if (!hasBounds)
                {
                    bounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            Vector3 center = bounds.center;
            float orthoSize = Mathf.Max(bounds.extents.y, bounds.extents.x) * 1.28f;

            var camGo = new GameObject("BakeCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 20f;

            const int cell = 256;
            const int frames = 4;
            var rt = new RenderTexture(cell, cell, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            // 3 flight directions: Down (facing camera), Up (back view showing blue wings), Side (facing right)
            var dirs = new (string Name, float BaseYaw, float PitchTilt)[]
            {
                ("nanda_fly_down", 180f, 8f),
                ("nanda_fly_up",     0f, 12f),
                ("nanda_fly_side",  90f, 10f)
            };

            foreach (var dir in dirs)
            {
                var strip = new Texture2D(cell * frames, cell, TextureFormat.RGBA32, false);
                var frameTex = new Texture2D(cell, cell, TextureFormat.RGBA32, false);

                for (int f = 0; f < frames; f++)
                {
                    float phase = (f / (float)frames) * Mathf.PI * 2f;
                    float bobY = Mathf.Sin(phase) * (bounds.extents.y * 0.08f);
                    float roll = Mathf.Sin(phase) * 7f;
                    float wingScaleX = 1f + Mathf.Sin(phase * 2f) * 0.05f;

                    modelGo.transform.position = new Vector3(0f, bobY, 0f);
                    modelGo.transform.rotation = Quaternion.Euler(dir.PitchTilt, dir.BaseYaw, roll);
                    modelGo.transform.localScale = new Vector3(wingScaleX, 1f, 1f);

                    cam.transform.position = center + new Vector3(0f, bounds.extents.y * 0.15f, -5f);
                    cam.transform.LookAt(center);
                    cam.Render();

                    RenderTexture.active = rt;
                    frameTex.ReadPixels(new Rect(0, 0, cell, cell), 0, 0);
                    frameTex.Apply();
                    RenderTexture.active = null;

                    strip.SetPixels(f * cell, 0, cell, cell, frameTex.GetPixels());
                }

                strip.Apply();
                System.IO.File.WriteAllBytes($"{outDir}/{dir.Name}.png", strip.EncodeToPNG());
                Object.DestroyImmediate(strip);
                Object.DestroyImmediate(frameTex);
            }

            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(mat);
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Debug.Log("NANDA_4DIR_SPRITES_BAKED " + outDir);
        }

        private static void ConfigureFlowerHouseTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/FlowerHouse/Resources/FlowerHouse" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool dirty = false;
                if (importer.npotScale != TextureImporterNPOTScale.None)
                {
                    importer.npotScale = TextureImporterNPOTScale.None;
                    dirty = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }

                if (importer.maxTextureSize < 4096)
                {
                    importer.maxTextureSize = 4096;
                    dirty = true;
                }

                if (importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.wrapMode = TextureWrapMode.Clamp;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        public static void BuildAllAndRefreshTitle()
        {
            Build();
            TitleScreenBuilder.Build();
        }
    }
}
