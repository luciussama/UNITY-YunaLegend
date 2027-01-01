using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace YunaLegend.EditorScripts
{
    /// <summary>Opt-in asset review bench. Never edits the production cast or scenes.</summary>
    public static class YunaMultiviewPilot
    {
        private const string Root = "Assets/Art/Theatre/Pilots/YunaMultiview";
        private const string Production = "Assets/Art/Theatre/Resources/TheatreDance/Models";
        private const string Output = "Evidence/Theatre/Ticket8-Yuna";
        private const string PilotPath = Root + "/yuna-multiview-pilot.fbx";

        [MenuItem("Yuna Legend/Theatre/Review Ticket 8 Yuna Pilot")]
        public static void ImportAndReview()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ShaderUtil.allowAsyncCompilation = false;
            ConfigureImport();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(Output);
            GameObject current = CreateModel(Production + "/yuna-rigada.fbx", new Vector3(.55f, 0f, 0f), true);
            GameObject pilot = CreateModel(PilotPath, new Vector3(-.55f, 0f, 0f), true);
            var camera = new GameObject("Ticket8ReviewCamera", typeof(Camera)).GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = .62f;
            camera.backgroundColor = new Color(.13f, .16f, .20f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(0f, .5f, 3f);
            camera.transform.LookAt(new Vector3(0f, .5f, 0f));
            var target = new RenderTexture(1800, 1000, 24);
            camera.targetTexture = target;
            var light = new GameObject("ReviewKey", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
            RenderSettings.ambientLight = Color.white * .7f;
            try
            {
                ValidateRig(current.GetComponent<Animator>(), pilot.GetComponent<Animator>());
                Capture(camera, "01-front");
                Rotate(current, pilot, 90f);
                Capture(camera, "02-profile");
                Rotate(current, pilot, 180f);
                Capture(camera, "03-back");
                Rotate(current, pilot, 0f);
                foreach (GameObject model in new[] { current, pilot })
                {
                    Transform neck = model.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Neck);
                    neck.localRotation *= Quaternion.Euler(-40f, 0f, 0f);
                }
                Capture(camera, "04-neck-up-front");
                Rotate(current, pilot, 90f);
                Capture(camera, "05-neck-up-profile");
                Rotate(current, pilot, 0f);
                SampleBoth(current, pilot, "mixamo-13-breakdance-uprock", .5f);
                Capture(camera, "06-acrobatics");
                SampleBoth(current, pilot, "clumsy-falling-flat-impact", .44f);
                Capture(camera, "07-fall");
                SampleBoth(current, pilot, "idle-sway", 0f);
                current.SetActive(false);
                pilot.GetComponent<Animator>().Rebind();
                pilot.GetComponent<Animator>().enabled = false;
                Rotate(current, pilot, 0f);
                CaptureReference(camera, "front", "08-concept-front");
                Rotate(current, pilot, 90f);
                CaptureReference(camera, "side", "09-concept-profile");
                Rotate(current, pilot, 180f);
                CaptureReference(camera, "back", "10-concept-back");
                current.SetActive(true);
                Rotate(current, pilot, 0f);
                foreach (GameObject model in new[] { current, pilot })
                {
                    model.GetComponent<Animator>().Rebind();
                }
                File.WriteAllText(Output + "/review.txt", "Unity " + Application.unityVersion +
                    "\nCurrent LEFT / Pilot RIGHT. Identical camera and scale; same Unlit review shader, synchronous PNG loading. Same animation phase.\n" +
                    "Isolated Editor rendering; not gameplay validation. No audio.\n");
            }
            finally
            {
                camera.targetTexture = null;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
            Debug.Log("TICKET8_REVIEW_COMPLETE " + Output);
        }

        private static void ConfigureImport()
        {
            var texture = (TextureImporter)AssetImporter.GetAtPath(Root + "/yuna-multiview-albedo.png");
            texture.maxTextureSize = 8192;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.SaveAndReimport();
            var baseline = (ModelImporter)AssetImporter.GetAtPath(Production + "/yuna-rigada.fbx");
            var importer = (ModelImporter)AssetImporter.GetAtPath(PilotPath);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = baseline.humanDescription;
            importer.globalScale = baseline.globalScale;
            importer.useFileScale = baseline.useFileScale;
            importer.importAnimation = false;
            importer.isReadable = true;
            importer.skinWeights = ModelImporterSkinWeights.Standard;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
            var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/YunaMultiview.mat");
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Material>(Production + "/Materials/yuna_3d.mat"));
                AssetDatabase.CreateAsset(material, Root + "/YunaMultiview.mat");
            }
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/yuna-multiview-albedo.png");
            material.SetTexture("_BaseMap", atlas);
            material.SetTexture("_EmissionMap", atlas);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "YunaMultiview"), material);
            EditorUtility.SetDirty(material);
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(PilotPath).OfType<Avatar>().Single();
            if (!avatar.isValid || !avatar.isHuman)
            {
                throw new InvalidOperationException("Pilot avatar is not a valid Humanoid.");
            }
            GameObject instance = CreateModel(PilotPath, Vector3.zero);
            PrefabUtility.SaveAsPrefabAsset(instance, Root + "/YunaMultiviewPilot.prefab");
            UnityEngine.Object.DestroyImmediate(instance);
            AssetDatabase.SaveAssets();
        }

        private static GameObject CreateModel(string path, Vector3 position, bool review = false)
        {
            GameObject model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            model.transform.position = position;
            if (path.StartsWith(Production, StringComparison.Ordinal))
            {
                Material productionMaterial = AssetDatabase.LoadAssetAtPath<Material>(Production + "/Materials/yuna_3d.mat");
                foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    renderer.sharedMaterial = productionMaterial;
                }
            }
            Animator animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(TheatreDance3DImporter.ControllerAssetPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.updateWhenOffscreen = true;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (review)
                {
                    var source = renderer.sharedMaterial.GetTexture("_BaseMap");
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(source)));
                    Material reviewMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    reviewMaterial.SetColor("_BaseColor", Color.white);
                    reviewMaterial.SetTexture("_BaseMap", texture);
                    renderer.sharedMaterial = reviewMaterial;
                }
            }
            animator.Rebind();
            animator.SetInteger("Step", -1);
            animator.Update(0f);
            return model;
        }

        private static void ValidateRig(Animator current, Animator pilot)
        {
            if (!pilot.isHuman || !pilot.avatar.isValid)
            {
                throw new InvalidOperationException("Invalid pilot avatar.");
            }
            current.SetInteger("Step", -1);
            pilot.SetInteger("Step", -1);
            float maximumDifference = 0f;
            int samples = 0;
            foreach (AnimationClip clip in pilot.runtimeAnimatorController.animationClips.Distinct())
            {
                if (!clip.name.StartsWith("mixamo-", StringComparison.Ordinal) &&
                    !clip.name.StartsWith("clumsy-", StringComparison.Ordinal))
                {
                    continue;
                }
                for (int frame = 0; frame <= 20; frame++)
                {
                    float phase = frame / 20f;
                    current.Play(clip.name, 0, phase);
                    pilot.Play(clip.name, 0, phase);
                    current.Update(0f);
                    pilot.Update(0f);
                    if (!pilot.GetCurrentAnimatorStateInfo(0).IsName(clip.name) || pilot.IsInTransition(0))
                    {
                        throw new InvalidOperationException("Unexpected sampled state " + clip.name);
                    }
                    for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                    {
                        Transform a = current.GetBoneTransform((HumanBodyBones)i);
                        Transform b = pilot.GetBoneTransform((HumanBodyBones)i);
                        if (a == null && b == null)
                        {
                            continue;
                        }
                        if (a == null || b == null)
                        {
                            throw new InvalidOperationException("Missing mapped bone " + (HumanBodyBones)i);
                        }
                        Vector3 pa = current.transform.InverseTransformPoint(a.position);
                        Vector3 pb = pilot.transform.InverseTransformPoint(b.position);
                        maximumDifference = Mathf.Max(maximumDifference, Vector3.Distance(pa, pb));
                    }
                    foreach (SkinnedMeshRenderer renderer in pilot.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var baked = new Mesh();
                        renderer.BakeMesh(baked);
                        if (baked.vertices.Any(v => !float.IsFinite(v.x) || !float.IsFinite(v.y) || !float.IsFinite(v.z)))
                        {
                            throw new InvalidOperationException("Non-finite deformation " + clip.name);
                        }
                        UnityEngine.Object.DestroyImmediate(baked);
                    }
                    samples++;
                }
            }
            File.WriteAllText(Output + "/rig-validation.json", JsonUtility.ToJson(new RigResult
            {
                avatarValid = pilot.avatar.isValid,
                avatarHuman = pilot.avatar.isHuman,
                samples = samples,
                maxBonePositionDifferenceMetres = maximumDifference
            }, true));
            if (samples < 14 * 21 || maximumDifference > .001f)
            {
                throw new InvalidOperationException("Canonical rig mismatch: " + maximumDifference + ", samples=" + samples);
            }
            current.Rebind();
            pilot.Rebind();
            current.enabled = false;
            pilot.enabled = false;
        }

        private static void Rotate(GameObject current, GameObject pilot, float angle)
        {
            current.transform.rotation = Quaternion.Euler(0f, angle, 0f);
            pilot.transform.rotation = current.transform.rotation;
        }

        private static void SampleBoth(GameObject current, GameObject pilot, string state, float phase)
        {
            foreach (GameObject model in new[] { current, pilot })
            {
                Animator animator = model.GetComponent<Animator>();
                animator.enabled = true;
                animator.Rebind();
                animator.SetInteger("Step", -1);
                animator.Play(state, 0, phase);
                animator.Update(0f);
                animator.enabled = false;
            }
        }

        private static void CaptureReference(Camera camera, string view, string name)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes(Output + "/" + view + ".png"));
            var root = new GameObject("ApprovedReference", typeof(Canvas));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            var panel = new GameObject("Reference", typeof(RectTransform), typeof(RawImage));
            panel.transform.SetParent(root.transform, false);
            var image = panel.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.25f, .5f);
            rect.sizeDelta = new Vector2(1000f, 1000f);
            rect.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            Capture(camera, name);
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void Capture(Camera camera, string name)
        {
            var skins = UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)
                .Where(renderer => renderer.enabled).ToArray();
            Vector3 previousCameraPosition = camera.transform.position;
            float previousCameraSize = camera.orthographicSize;
            var surfaces = new GameObject[skins.Length];
            var meshes = new Mesh[skins.Length];
            try
            {
                for (int i = 0; i < skins.Length; i++)
                {
                    meshes[i] = new Mesh();
                    skins[i].BakeMesh(meshes[i]);
                    surfaces[i] = new GameObject("BakedReviewSurface", typeof(MeshFilter), typeof(MeshRenderer));
                    surfaces[i].transform.SetPositionAndRotation(skins[i].transform.position, skins[i].transform.rotation);
                    surfaces[i].transform.localScale = skins[i].transform.lossyScale;
                    surfaces[i].GetComponent<MeshFilter>().sharedMesh = meshes[i];
                    surfaces[i].GetComponent<MeshRenderer>().sharedMaterials = skins[i].sharedMaterials;
                    skins[i].enabled = false;
                }
                if ((name.StartsWith("06-", StringComparison.Ordinal) || name.StartsWith("07-", StringComparison.Ordinal)) && surfaces.Length > 0)
                {
                    Bounds bounds = surfaces[0].GetComponent<MeshRenderer>().bounds;
                    foreach (GameObject surface in surfaces.Skip(1))
                    {
                        bounds.Encapsulate(surface.GetComponent<MeshRenderer>().bounds);
                    }
                    camera.orthographicSize = Mathf.Max(bounds.extents.y + .08f, bounds.extents.x / camera.aspect + .08f);
                    camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, previousCameraPosition.z);
                }
                camera.Render();
                camera.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = camera.targetTexture;
                var image = new Texture2D(1800, 1000, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1800, 1000), 0, 0);
                image.Apply();
                File.WriteAllBytes(Output + "/" + name + ".png", image.EncodeToPNG());
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                camera.transform.position = previousCameraPosition;
                camera.orthographicSize = previousCameraSize;
                for (int i = 0; i < skins.Length; i++)
                {
                    skins[i].enabled = true;
                    UnityEngine.Object.DestroyImmediate(surfaces[i]);
                    UnityEngine.Object.DestroyImmediate(meshes[i]);
                }
            }
        }

        [Serializable]
        private sealed class RigResult
        {
            public bool avatarValid;
            public bool avatarHuman;
            public int samples;
            public float maxBonePositionDifferenceMetres;
        }
    }
}
