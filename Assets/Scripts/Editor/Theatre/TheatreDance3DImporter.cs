using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace YunaLegend.EditorScripts
{
    /// <summary>
    /// Configures the 3 rigged dance FBX models as Humanoid avatars with URP materials,
    /// imports the 7 Blender animation clips with Humanoid retargeting and Bake Into Pose,
    /// builds the shared RuntimeAnimatorController, and generates the 3 dancer prefabs.
    /// </summary>
    public static class TheatreDance3DImporter
    {
        private const string ModelsRoot = "Assets/Art/Theatre/Resources/TheatreDance/Models";
        private const string TexturesRoot = ModelsRoot + "/Textures";
        private const string MaterialsRoot = ModelsRoot + "/Materials";
        private const string AnimationsRoot = "Assets/Art/Theatre/Resources/TheatreDance/Animations";
        public const string ControllerAssetPath = AnimationsRoot + "/TheatreDanceDancer.controller";

        private static readonly (string id, string fbx, string tex, string mat, string origMatName, string prefab)[] Characters =
        {
            ("yuna", "yuna-rigada.fbx", "yuna_albedo.png", "yuna_3d.mat", "yuna_mat", "DancerYuna.prefab"),
            ("azul", "azul-rigada.fbx", "azul_albedo.png", "azul_3d.mat", "azul_mat", "DancerAzul.prefab"),
            ("amarela", "amarela-rigada.fbx", "amarela_albedo.png", "amarela_3d.mat", "amarela_mat", "DancerAmarela.prefab"),
        };

        private static readonly (string clipName, bool loop)[] Clips =
        {
            ("idle-sway", true),
            ("passo-cima", false),
            ("passo-baixo", false),
            ("passo-esquerda", false),
            ("passo-direita", false),
            ("improviso", false),
            ("reverencia", false),
            ("hip-sway", false),
            ("hip-roll", false),
            ("beat-jump", false),
            ("finger-snap", false),
            ("clap", false),
            ("side-turn", false),
            ("back-turn", false),
            ("floor-touch", false),
            ("error-spin", false),
            ("error-sit", false),
            ("error-back", false),
            ("error-march", false),
            ("error-idea", false),
            ("error-dive", false),
            ("error-shoe", false),
            ("error-confused", false),
            ("error-cat", false),
            // R4 Expanded Vocabulary (+20 motifs -> 28 dance motifs, 44 clips total)
            ("arm-wave", false),
            ("face-frame", false),
            ("camera-point", false),
            ("stop-hand", false),
            ("hair-whip", false),
            ("body-roll", false),
            ("shoulder-shimmy", false),
            ("hip-circle", false),
            ("step-touch-left", false),
            ("grapevine", false),
            ("chasse-slide", false),
            ("kick-ball-change", false),
            ("stage-march", false),
            ("sunshine-reach", false),
            ("pivot-turn", false),
            ("spin-pose", false),
            ("knee-drop", false),
            ("plie-releve", false),
            ("star-freeze", false),
            ("swimmer-arms", false),
            // R6 Full-Body 8-Beat Phrases (+14 clips -> 58 clips total)
            ("phrase-timber-intro", false),
            ("phrase-timber-lasso-travel", false),
            ("phrase-timber-chop-chorus", false),
            ("phrase-verse-grapevine-wave", false),
            ("phrase-verse-heel-swagger", false),
            ("phrase-verse-chasse-frame", false),
            ("phrase-prechorus-pivot-build", false),
            ("phrase-prechorus-ripple-march", false),
            ("phrase-chorus-party-bounce", false),
            ("phrase-chorus-lasso-return", false),
            ("phrase-verse2-smooth-circles", false),
            ("phrase-bridge-level-drop", false),
            ("phrase-bridge-kick-spin", false),
            ("phrase-finale-showstopper", false),

        };

        [MenuItem("YunaLegend/Fase 9 - Teatro/Importar dancarinas 3D Humanoid", false, 36)]
        public static void ImportAll()
        {
            Directory.CreateDirectory(MaterialsRoot);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Configure textures and create URP Lit materials
            var materials = new Material[Characters.Length];
            for (int i = 0; i < Characters.Length; i++)
            {
                var c = Characters[i];
                string texPath = TexturesRoot + "/" + c.tex;
                ConfigureTexture(texPath);
                Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (albedo == null)
                {
                    throw new InvalidOperationException("Missing 3D dancer albedo texture at " + texPath);
                }

                materials[i] = EnsureMaterial(MaterialsRoot + "/" + c.mat, albedo);
            }

            // 2. Configure the 3 character FBXs as Humanoid Avatars and remap materials
            var avatars = new Avatar[Characters.Length];
            for (int i = 0; i < Characters.Length; i++)
            {
                var c = Characters[i];
                string fbxPath = ModelsRoot + "/" + c.fbx;
                avatars[i] = ConfigureCharacterModel(fbxPath, c.origMatName, materials[i]);
                if (avatars[i] == null || !avatars[i].isValid || !avatars[i].isHuman)
                {
                    throw new InvalidOperationException($"Failed to build valid Humanoid avatar for {fbxPath}");
                }
            }

            Avatar sourceAvatar = avatars[0]; // Yuna's mixamorig Humanoid avatar

            // 3. Import the 7 animation FBX clips retargeted to Humanoid with Bake Into Pose
            var loadedClips = new AnimationClip[Clips.Length];
            for (int i = 0; i < Clips.Length; i++)
            {
                var clipDef = Clips[i];
                string clipFbxPath = AnimationsRoot + "/" + clipDef.clipName + ".fbx";
                loadedClips[i] = ConfigureAnimationClip(clipFbxPath, clipDef.clipName, clipDef.loop, sourceAvatar);
                if (loadedClips[i] == null)
                {
                    throw new InvalidOperationException($"Failed to import Humanoid AnimationClip '{clipDef.clipName}' from {clipFbxPath}");
                }
            }

            // 4. Build shared AnimatorController with all 7 states
            AnimatorController controller = BuildAnimatorController(loadedClips);

            // 5. Build the 3 dancer prefabs with Animator + SkinnedMeshRenderer + URP material
            for (int i = 0; i < Characters.Length; i++)
            {
                var c = Characters[i];
                string fbxPath = ModelsRoot + "/" + c.fbx;
                string prefabPath = ModelsRoot + "/" + c.prefab;
                BuildDancerPrefab(fbxPath, prefabPath, avatars[i], materials[i], controller);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"THEATRE_DANCE_3D_IMPORT_OK characters={Characters.Length} clips={Clips.Length} controller={ControllerAssetPath}");
        }

        private static void ConfigureTexture(string texPath)
        {
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("TextureImporter not found for " + texPath);
            }

            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 2048;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        private static Material EnsureMaterial(string matPath, Texture2D albedo)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Standard");
            if (shader == null)
            {
                throw new InvalidOperationException("No URP Lit shader available for 3D dancers.");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", albedo);
            }

            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", 0f);
            }

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", 0.06f);
            }

            // Soft storybook ambient lift using the painted albedo without clipping pale pastel dresses
            if (mat.HasProperty("_EmissionMap") && mat.HasProperty("_EmissionColor"))
            {
                mat.SetTexture("_EmissionMap", albedo);
                mat.SetColor("_EmissionColor", new Color(0.12f, 0.11f, 0.10f, 1f));
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Avatar ConfigureCharacterModel(string fbxPath, string origMatName, Material urpMaterial)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("ModelImporter not found for " + fbxPath);
            }

            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.isReadable = false;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.autoGenerateAvatarMappingIfUnspecified = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

            importer.RemoveRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), origMatName));
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), origMatName), urpMaterial);

            importer.SaveAndReimport();

            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Avatar>().FirstOrDefault();
            if (avatar != null)
            {
                int mappedCount = avatar.humanDescription.human != null ? avatar.humanDescription.human.Length : 0;
                Debug.Log($"THEATRE_DANCE_3D_AVATAR path={fbxPath} valid={avatar.isValid} human={avatar.isHuman} mappedBones={mappedCount}");
            }

            return avatar;
        }

        private static AnimationClip ConfigureAnimationClip(string fbxPath, string clipName, bool loop, Avatar sourceAvatar)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("ModelImporter not found for clip " + fbxPath);
            }

            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = true;
            importer.resampleCurves = true;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.autoGenerateAvatarMappingIfUnspecified = true;

            // First pass ensures defaultClipAnimations are populated
            importer.SaveAndReimport();

            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0)
            {
                throw new InvalidOperationException("No animation takes found inside " + fbxPath);
            }

            ModelImporterClipAnimation clipDef = defaults[0];
            clipDef.name = clipName;
            clipDef.loopTime = loop;
            clipDef.loopPose = loop;
            clipDef.lockRootRotation = true;
            clipDef.keepOriginalOrientation = true;
            clipDef.lockRootHeightY = true;
            clipDef.keepOriginalPositionY = true;
            clipDef.lockRootPositionXZ = true;
            clipDef.keepOriginalPositionXZ = true;

            importer.clipAnimations = new[] { clipDef };
            importer.SaveAndReimport();

            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
            if (clip != null)
            {
                Debug.Log($"THEATRE_DANCE_3D_CLIP name={clip.name} length={clip.length:F3}s human={clip.humanMotion} loop={clip.isLooping}");
            }

            return clip;
        }

        private static AnimatorController BuildAnimatorController(AnimationClip[] clips)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerAssetPath) != null)
            {
                // Preserve the controller GUID and references held by the three prefabs.
                AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerAssetPath);
                foreach (AnimatorStateTransition transition in existing.layers[0].stateMachine.anyStateTransitions)
                {
                    existing.layers[0].stateMachine.RemoveAnyStateTransition(transition);
                }
                foreach (ChildAnimatorState state in existing.layers[0].stateMachine.states)
                {
                    existing.layers[0].stateMachine.RemoveState(state.state);
                }
                existing.parameters = Array.Empty<AnimatorControllerParameter>();
            }

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerAssetPath)
                ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerAssetPath);
            controller.AddParameter("Step", AnimatorControllerParameterType.Int);
            controller.AddParameter("Reacting", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            for (int i = 0; i < clips.Length; i++)
            {
                AnimationClip clip = clips[i];
                AnimatorState state = sm.AddState(clip.name, new Vector3(260f, i * 65f, 0f));
                state.motion = clip;
                state.writeDefaultValues = true;
                AnimatorStateTransition transition = sm.AddAnyStateTransition(state);
                transition.hasExitTime = false;
                transition.duration = 0.06f;
                transition.canTransitionToSelf = false;
                transition.AddCondition(AnimatorConditionMode.Equals, i, "Step");
                if (i == 0)
                {
                    sm.defaultState = state;
                }
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void BuildDancerPrefab(
            string fbxPath,
            string prefabPath,
            Avatar avatar,
            Material material,
            AnimatorController controller)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (modelAsset == null)
            {
                throw new InvalidOperationException("Character FBX model asset not found at " + fbxPath);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            try
            {
                instance.name = Path.GetFileNameWithoutExtension(prefabPath);

                Animator animator = instance.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = instance.AddComponent<Animator>();
                }

                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.updateMode = AnimatorUpdateMode.Normal;

                SkinnedMeshRenderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (renderers.Length == 0)
                {
                    throw new InvalidOperationException("No SkinnedMeshRenderer found in " + fbxPath);
                }

                foreach (SkinnedMeshRenderer smr in renderers)
                {
                    smr.sharedMaterial = material;
                    smr.updateWhenOffscreen = true;
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    smr.receiveShadows = false;
                }

                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                Debug.Log($"THEATRE_DANCE_3D_PREFAB saved={prefabPath} smrCount={renderers.Length}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }
    }
}
