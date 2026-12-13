using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.City.Core;
using YunaLegend.City.Runtime;

namespace YunaLegend.City.Editor
{
    /// <summary>Bakes one existing city block without replacing the playable scene.</summary>
    public static class CityLightingPilotBaker
    {
        private const string Folder = "Assets/Art/CityLightingPilot";
        private const string DataPath = Folder + "/Resources/CityLightingPilot.asset";

        [MenuItem("YunaLegend/Fase 8 - Cidade Noturna/Preparar piloto de iluminacao", false, 35)]
        public static void Bake()
        {
            if (Application.isPlaying || Lightmapping.isRunning)
            {
                throw new InvalidOperationException("Stop Play Mode or the existing bake before preparing the pilot.");
            }

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            byte[] original = File.ReadAllBytes(CitySceneBuilder.ScenePath);
            Directory.CreateDirectory(Folder + "/Resources");
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene(CitySceneBuilder.ScenePath);
            try
            {
                CityStageBootstrap bootstrap = UnityEngine.Object.FindFirstObjectByType<CityStageBootstrap>();
                Transform stage = bootstrap.transform;
                new CityMazeView(stage, CityMazeCatalog.CreateDefault(), includeDynamicScenery: false);
                ConfigureEnvironment();
                var surfaces = PrepareSurfaces(stage);
                string[] lights = PrepareLights(stage);
                PrepareProbes(stage);
                Lightmapping.lightingSettings = CreateSettings();
                EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log("CITY_LIGHTING_BAKE_BEGIN surfaces=" + surfaces.Count + " lamps=" + lights.Length);
                if (!Lightmapping.Bake())
                {
                    throw new InvalidOperationException("City lighting pilot bake failed.");
                }

                Export(stage, surfaces, lights);
                Debug.Log("CITY_LIGHTING_BAKE_OK " + DataPath);
            }
            finally
            {
                File.WriteAllBytes(CitySceneBuilder.ScenePath, original);
                AssetDatabase.ImportAsset(CitySceneBuilder.ScenePath, ImportAssetOptions.ForceUpdate);
                EditorSceneManager.OpenScene(CitySceneBuilder.ScenePath);
                if (previousSetup.Length > 0)
                {
                    EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
                }
            }
        }

        private static List<MeshRenderer> PrepareSurfaces(Transform stage)
        {
            var surfaces = new List<MeshRenderer>();
            var meshes = new Dictionary<Mesh, Mesh>();
            var nameCounts = new Dictionary<string, int>();
            foreach (MeshRenderer renderer in stage.GetComponentsInChildren<MeshRenderer>())
            {
                bool selected = CityLightingPilotView.IsBakedCandidate(stage, renderer);
                renderer.enabled = selected;
                if (!selected)
                {
                    continue;
                }

                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                {
                    continue;
                }

                Mesh source = filter.sharedMesh;
                if (!meshes.TryGetValue(source, out Mesh mesh))
                {
                    mesh = UnityEngine.Object.Instantiate(source);
                    mesh.name = "Pilot_" + source.name;
                    if (!Unwrapping.GenerateSecondaryUVSet(mesh))
                    {
                        throw new InvalidOperationException("Could not unwrap " + source.name);
                    }

                    nameCounts.TryGetValue(mesh.name, out int ordinal);
                    nameCounts[mesh.name] = ordinal + 1;
                    string suffix = ordinal == 0 ? string.Empty : " " + ordinal;
                    string path = Folder + "/" + mesh.name + suffix + ".asset";
                    Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (existing != null)
                    {
                        EditorUtility.CopySerialized(mesh, existing);
                        UnityEngine.Object.DestroyImmediate(mesh);
                        mesh = existing;
                    }
                    else
                    {
                        AssetDatabase.CreateAsset(mesh, path);
                    }

                    meshes.Add(source, mesh);
                }

                filter.sharedMesh = mesh;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.ContributeGI);
                renderer.receiveGI = ReceiveGI.Lightmaps;
                renderer.scaleInLightmap = renderer.name == "CobblestoneGround" ? 0.75f : 1f;
                surfaces.Add(renderer);
            }

            return surfaces;
        }

        private static string[] PrepareLights(Transform stage)
        {
            var paths = new List<string>();
            foreach (Light light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                Vector3 p = light.transform.position;
                bool selected = light.transform.IsChildOf(stage)
                    && light.type == LightType.Point && light.name == "LampLight"
                    && CityLightingPilotPolicy.Contains(p.x, p.z);
                light.enabled = selected;
                if (!selected)
                {
                    continue;
                }

                light.lightmapBakeType = LightmapBakeType.Baked;
                light.shadows = LightShadows.Soft;
                paths.Add(CityLightingPilotView.GetPath(stage, light.transform));
            }

            return paths.ToArray();
        }

        private static void PrepareProbes(Transform stage)
        {
            var go = new GameObject("PilotLightProbes");
            go.transform.SetParent(stage, false);
            LightProbeGroup group = go.AddComponent<LightProbeGroup>();
            var positions = new List<Vector3>();
            for (float x = CityLightingPilotPolicy.MinX; x <= CityLightingPilotPolicy.MaxX; x += 3f)
            {
                for (float z = CityLightingPilotPolicy.MinZ; z <= CityLightingPilotPolicy.MaxZ + 1f; z += 3f)
                {
                    positions.Add(new Vector3(x, 0.45f, z));
                    positions.Add(new Vector3(x, 2.8f, z));
                    positions.Add(new Vector3(x, 5.5f, z));
                }
            }

            group.probePositions = positions.ToArray();
        }

        private static LightingSettings CreateSettings()
        {
            var settings = new LightingSettings
            {
                bakedGI = true,
                realtimeGI = false,
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                directionalityMode = LightmapsMode.NonDirectional,
                lightmapResolution = 8f,
                lightmapMaxSize = 1024,
                directSampleCount = 64,
                indirectSampleCount = 128,
                environmentSampleCount = 64,
                maxBounces = 2,
                ao = true,
                aoMaxDistance = 0.5f,
                aoExponentIndirect = 1f,
                aoExponentDirect = 0.15f
            };
            return settings;
        }

        private static void ConfigureEnvironment()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.14f, 0.19f, 0.34f);
            RenderSettings.ambientEquatorColor = new Color(0.09f, 0.11f, 0.19f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.05f, 0.09f);
        }

        private static void Export(Transform stage, List<MeshRenderer> surfaces, string[] lights)
        {
            CityLightingPilotData data = AssetDatabase.LoadAssetAtPath<CityLightingPilotData>(DataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<CityLightingPilotData>();
                AssetDatabase.CreateAsset(data, DataPath);
            }

            LightmapData[] maps = LightmapSettings.lightmaps;
            if (maps.Length == 0)
            {
                throw new InvalidOperationException("Bake produced no lightmaps.");
            }

            data.Lightmaps = new Texture2D[maps.Length];
            for (int i = 0; i < maps.Length; i++)
            {
                string source = AssetDatabase.GetAssetPath(maps[i].lightmapColor);
                string destination = Folder + "/Lightmap-" + i + ".exr";
                File.Copy(source, destination, true);
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceUpdate);

                data.Lightmaps[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(destination);
            }

            data.Surfaces = new CityLightingPilotData.Surface[surfaces.Count];
            for (int i = 0; i < surfaces.Count; i++)
            {
                MeshRenderer renderer = surfaces[i];
                data.Surfaces[i] = new CityLightingPilotData.Surface
                {
                    Path = CityLightingPilotView.GetPath(stage, renderer.transform),
                    Mesh = renderer.GetComponent<MeshFilter>().sharedMesh,
                    LightmapIndex = renderer.lightmapIndex,
                    ScaleOffset = renderer.lightmapScaleOffset
                };
            }

            data.LightPaths = lights;
            if (data.ProbeAsset != null)
            {
                UnityEngine.Object.DestroyImmediate(data.ProbeAsset, true);
            }

            data.ProbeAsset = UnityEngine.Object.Instantiate(LightmapSettings.lightProbes);
            data.ProbeAsset.name = "CityPilotProbes";
            AssetDatabase.AddObjectToAsset(data.ProbeAsset, data);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
        }
    }
}
