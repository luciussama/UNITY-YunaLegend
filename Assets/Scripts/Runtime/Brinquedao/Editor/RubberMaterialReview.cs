using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace YunaLegend.Brinquedao.Review
{
    [InitializeOnLoad]
    public static class RubberMaterialReview
    {
        private const string Trigger = "/tmp/yuna-rubber-review.trigger";
        private const string Folder = "Assets/Art/Brinquedao/Resources/MaterialPilot/";
        private const string Output = "Evidence/BrinquedaoTexturas/BorrachaV6/";

        static RubberMaterialReview()
        {
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (!File.Exists(Trigger) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                return;
            }

            File.Delete(Trigger);
            EditorApplication.delayCall += Capture;
        }

        private static void Capture()
        {
            Directory.CreateDirectory(Output);
            Scene previousScene = SceneManager.GetActiveScene();
            Scene reviewScene = default;
            Mesh pad = null;
            Texture2D image = null;
            RenderTexture target = null;
            RenderTexture previousTarget = RenderTexture.active;

            try
            {
                Texture2D texture = ImportTexture();
                Texture2D normal = ImportNormal();
                Material material = CreateMaterial(texture, normal);
                reviewScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(reviewScene);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.73f, 0.76f, 0.90f);
                RenderSettings.fog = false;

                pad = CreatePadMesh();
                var sample = new GameObject("Amostra de borracha pintada", typeof(MeshFilter), typeof(MeshRenderer));
                sample.GetComponent<MeshFilter>().sharedMesh = pad;
                sample.GetComponent<MeshRenderer>().sharedMaterial = material;

                var light = new GameObject("Luz de teste", typeof(Light)).GetComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1f, 0.92f, 0.82f);
                light.intensity = 0.9f;
                light.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

                var camera = new GameObject("Camera da amostra", typeof(Camera)).GetComponent<Camera>();
                camera.transform.position = new Vector3(3.9f, 4.5f, -4.8f);
                camera.transform.LookAt(new Vector3(0f, 0.05f, 0f));
                camera.orthographic = true;
                camera.orthographicSize = 1.75f;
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
                    "\nMode=isolated Editor material fixture; NOT gameplay" +
                    "\nResolution=1280x960\nSourcePixels=" + texture.width + "x" + texture.height +
                    "\nFormat=" + texture.graphicsFormat +
                    "\nAlbedoResidentBytes=" + UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture) +
                    "\nNormalFormat=" + normal.graphicsFormat +
                    "\nNormalResidentBytes=" + UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(normal) +
                    "\nMaterial=BorrachaPintadaV6\nTint=Palette[2] pink" +
                    "\nNormalMap=BorrachaNormalV6.png\nBumpScale=0.46" +
                    "\nMetallic=0\nSmoothness=0.12\nMipmaps=true\nAniso=4\nsRGB=true\nWrap=Repeat" +
                    "\nGeometry=rounded padded review sample; no gameplay assignment\nResult=completed");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                File.WriteAllText(Output + "error.txt", error.ToString());
            }
            finally
            {
                RenderTexture.active = previousTarget;
                if (target != null)
                {
                    RenderTexture.ReleaseTemporary(target);
                }

                if (image != null)
                {
                    UnityEngine.Object.DestroyImmediate(image);
                }

                if (pad != null)
                {
                    UnityEngine.Object.DestroyImmediate(pad);
                }

                if (previousScene.IsValid())
                {
                    SceneManager.SetActiveScene(previousScene);
                }

                if (reviewScene.IsValid())
                {
                    EditorSceneManager.CloseScene(reviewScene, true);
                }
            }
        }

        private static Texture2D ImportTexture()
        {
            string path = Folder + "BorrachaPintadaV6.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("The rubber pilot texture could not be imported.");
            }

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

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                throw new InvalidOperationException("The rubber pilot texture could not be loaded.");
            }

            return texture;
        }

        private static Texture2D ImportNormal()
        {
            string path = Folder + "BorrachaNormalV6.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("The rubber pilot normal map could not be imported.");
            }

            importer.textureType = TextureImporterType.NormalMap;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.ToNearest;
            importer.maxTextureSize = 1024;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 4;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();

            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (normal == null)
            {
                throw new InvalidOperationException("The rubber pilot normal map could not be loaded.");
            }

            return normal;
        }

        private static Material CreateMaterial(Texture2D texture, Texture2D normal)
        {
            string path = Folder + "BorrachaPintadaV6.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Material reference = AssetDatabase.LoadAssetAtPath<Material>(Folder + "VinilCosturadoAzulPiscina.mat");
                if (reference == null)
                {
                    throw new InvalidOperationException("The approved URP material reference could not be loaded.");
                }

                material = new Material(reference)
                {
                    name = "BorrachaPintadaV6"
                };
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_MainTex", texture);
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
            material.SetColor("_BaseColor", new Color32(221, 105, 160, 255));
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.12f);
            material.SetFloat("_BumpScale", 0.46f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        private static Mesh CreatePadMesh()
        {
            const float length = 2.2f;
            const float width = 0.82f;
            const float corner = 0.18f;
            float[] insets = { 0.08f, 0.025f, 0f, 0.055f };
            float[] heights = { -0.14f, -0.10f, 0.06f, 0.12f };
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();

            for (int ring = 0; ring < insets.Length; ring++)
            {
                float x = length - insets[ring];
                float z = width - insets[ring];
                var corners = new[]
                {
                    new Vector2(-x + corner, -z), new Vector2(x - corner, -z),
                    new Vector2(x, -z + corner), new Vector2(x, z - corner),
                    new Vector2(x - corner, z), new Vector2(-x + corner, z),
                    new Vector2(-x, z - corner), new Vector2(-x, -z + corner)
                };

                foreach (Vector2 point in corners)
                {
                    vertices.Add(new Vector3(point.x, heights[ring], point.y));
                    uv.Add(new Vector2((point.x + length) / 1.6f, (point.y + width) / 1.6f));
                }
            }

            for (int ring = 0; ring < insets.Length - 1; ring++)
            for (int side = 0; side < 8; side++)
            {
                int a = ring * 8 + side;
                int b = ring * 8 + (side + 1) % 8;
                int c = a + 8;
                int d = b + 8;
                triangles.AddRange(new[] { a, c, b, b, c, d });
            }

            int topCenter = vertices.Count;
            vertices.Add(new Vector3(0f, 0.16f, 0f));
            uv.Add(new Vector2(length / 1.6f, width / 1.6f));
            int bottomCenter = vertices.Count;
            vertices.Add(new Vector3(0f, -0.14f, 0f));
            uv.Add(new Vector2(length / 1.6f, width / 1.6f));
            int topRing = (insets.Length - 1) * 8;

            for (int side = 0; side < 8; side++)
            {
                int next = (side + 1) % 8;
                triangles.AddRange(new[] { topCenter, topRing + side, topRing + next });
                triangles.AddRange(new[] { bottomCenter, next, side });
            }

            var mesh = new Mesh { name = "Amostra arredondada de borracha" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
