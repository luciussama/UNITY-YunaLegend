using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace YunaLegend.Brinquedao.Review
{
    [InitializeOnLoad]
    public static class WoodMaterialReview
    {
        private const string Trigger = "/tmp/yuna-wood-review.trigger";
        private const string Folder = "Assets/Art/Brinquedao/Resources/MaterialPilot/";
        private const string Output = "Evidence/BrinquedaoTexturas/MadeiraMelV1/";
        static WoodMaterialReview()
        {
            EditorApplication.update += Poll;
        }
        private static void Poll()
        {
            if (!File.Exists(Trigger) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            File.Delete(Trigger);
            EditorApplication.delayCall += Capture;
        }
        private static void Capture()
        {
            Directory.CreateDirectory(Output);
            Scene previousScene = SceneManager.GetActiveScene();
            Scene reviewScene = default;
            Mesh board = null;
            Texture2D image = null;
            RenderTexture target = null;
            RenderTexture previousTarget = RenderTexture.active;
            try
            {
                string texturePath = Folder + "MadeiraMelPintadaV1.png";
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.mipmapEnabled = true;
                importer.npotScale = TextureImporterNPOTScale.ToNearest;
                importer.maxTextureSize = 1024;
                importer.filterMode = FilterMode.Bilinear;
                importer.anisoLevel = 4;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                string materialPath = Folder + "MadeiraMelPintadaV1.mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    Material reference = AssetDatabase.LoadAssetAtPath<Material>(Folder + "VinilCosturadoAzulPiscina.mat");
                    material = new Material(reference) { name = "MadeiraMelPintadaV1" };
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                material.SetTexture("_BaseMap", texture);
                material.SetTexture("_MainTex", texture);
                material.SetColor("_BaseColor", new Color(0.72f, 0.60f, 0.52f, 1f));
                material.SetFloat("_Metallic", 0f);
                material.SetFloat("_Smoothness", 0.22f);
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssets();
                reviewScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(reviewScene);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.69f, 0.73f, 0.91f);
                RenderSettings.fog = false;
                board = BevelledBoard();
                for (int i = 0; i < 4; i++)
                {
                    var go = new GameObject("Amostra de madeira " + i, typeof(MeshFilter), typeof(MeshRenderer));
                    go.GetComponent<MeshFilter>().sharedMesh = board;
                    go.GetComponent<MeshRenderer>().sharedMaterial = material;
                    go.transform.position = new Vector3((i % 2 == 0 ? -0.1f : 0.12f), 0f, (i - 1.5f) * 1.02f);
                    go.transform.rotation = Quaternion.Euler(0f, (i - 1.5f) * 1.3f, 0f);
                }
                var light = new GameObject("Luz de teste", typeof(Light)).GetComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1f, 0.95f, 0.87f);
                light.intensity = 0.93f;
                light.transform.rotation = Quaternion.Euler(44f, -28f, 0f);
                var camera = new GameObject("Camera da amostra", typeof(Camera)).GetComponent<Camera>();
                camera.transform.position = new Vector3(4.7f, 6.7f, -7.3f);
                camera.transform.LookAt(Vector3.zero);
                camera.orthographic = true;
                camera.orthographicSize = 3.25f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(43, 48, 78, 255);
                target = RenderTexture.GetTemporary(1280, 960, 24);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image = new Texture2D(1280, 960, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1280, 960), 0, 0);
                image.Apply();
                File.WriteAllBytes(Output + "amostra-unity.png", image.EncodeToPNG());
                File.WriteAllText(Output + "capture.txt", "Unity=" + Application.unityVersion +
                    "\nMode=isolated Editor material fixture; NOT gameplay\nResolution=1280x960" +
                    "\nSourcePixels=1254x1254; runtimeImported=" + texture.width + "x" + texture.height +
                    "\nFormat=" + texture.graphicsFormat + "\nResidentBytes=" + UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture) +
                    "\nTintLinear=0.72,0.60,0.52\nUV=isotropic; V cropped to plank aspect\nMetallic=0\nSmoothness=0.22\nMipmaps=true\nAniso=4\nsRGB=true" +
                    "\nGeometry=4 bevelled sample boards, not the final bridge\nGameplayMaterialAssigned=false\nResult=completed");
            }
            catch (Exception error)
            {
                File.WriteAllText(Output + "error.txt", error.ToString());
                Debug.LogException(error);
            }
            finally
            {
                RenderTexture.active = previousTarget;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                if (image != null) UnityEngine.Object.DestroyImmediate(image);
                if (board != null) UnityEngine.Object.DestroyImmediate(board);
                if (previousScene.IsValid()) SceneManager.SetActiveScene(previousScene);
                if (reviewScene.IsValid()) EditorSceneManager.CloseScene(reviewScene, true);
            }
        }
        private static Mesh BevelledBoard()
        {
            const float length = 1.95f;
            const float width = 0.43f;
            const float bevel = 0.055f;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int ring = 0; ring < 4; ring++)
            {
                float inset = ring == 0 || ring == 3 ? bevel : 0f;
                float x = length - inset;
                float z = width - inset;
                float y = ring == 0 ? 0.14f : ring == 1 ? 0.085f : ring == 2 ? -0.085f : -0.14f;
                var corners = new[]
                {
                    new Vector2(-x + bevel, -z), new Vector2(x - bevel, -z),
                    new Vector2(x, -z + bevel), new Vector2(x, z - bevel),
                    new Vector2(x - bevel, z), new Vector2(-x + bevel, z),
                    new Vector2(-x, z - bevel), new Vector2(-x, -z + bevel)
                };
                foreach (Vector2 point in corners)
                {
                    vertices.Add(new Vector3(point.x, y, point.y));
                    uv.Add(new Vector2((point.x + length) / (2f * length),
                        0.5f + point.y / (2f * length)));
                }
            }
            for (int i = 1; i < 7; i++)
            {
                triangles.AddRange(new[] { 0, i + 1, i });
                triangles.AddRange(new[] { 24, 24 + i, 24 + i + 1 });
            }
            for (int ring = 0; ring < 3; ring++)
            for (int side = 0; side < 8; side++)
            {
                int a = ring * 8 + side;
                int b = ring * 8 + (side + 1) % 8;
                int c = a + 8;
                int d = b + 8;
                triangles.AddRange(new[] { a, b, c, c, b, d });
            }
            var mesh = new Mesh { name = "Amostra chanfrada de madeira" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
