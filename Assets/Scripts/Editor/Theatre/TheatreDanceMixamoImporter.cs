using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.EditorScripts
{
    /// <summary>
    /// Imports user-curated Mixamo FBX clips from /Users/sergio/Downloads/MixamoDanca/ as
    /// Humanoid AnimationClips (extracting animation only even when downloaded With Skin),
    /// registers their states in the shared TheatreDanceDancer AnimatorController without
    /// breaking its GUID or the preserved procedural R6 clips, and updates mixamo-manifest.json.
    /// </summary>
    public static class TheatreDanceMixamoImporter
    {
        public const string DefaultInboxPath = "/Users/sergio/Downloads/MixamoDanca";
        public const string MixamoAssetsDir = "Assets/Art/Theatre/Resources/TheatreDance/Animations/Mixamo";
        public const string ManifestAssetPath = "Assets/Art/Theatre/Resources/TheatreDance/mixamo-manifest.json";

        private const float TargetPhraseSeconds = 4.01f; // 8 beats of active song (~4.27s nominal at 112.35 BPM)
        private const float MaxUntrimmedClipSeconds = 5.40f;
        private const float PreferredTrimWindowSeconds = 4.30f;

        private static readonly string[] SectionOrder =
        {
            "ChorusOne",
            "IntroGroove",
            "VerseOne",
            "PreChorusOne",
            "VerseTwo",
            "Bridge",
            "FinalChorus"
        };

        public static void PrepareFullLengthAnalysis()
        {
            foreach (string path in Directory.GetFiles(MixamoAssetsDir, "*.fbx"))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                var clip = importer.defaultClipAnimations[0];
                clip.name = Path.GetFileNameWithoutExtension(path);
                clip.loopTime = true;
                clip.loopPose = false;
                clip.lockRootRotation = true;
                clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = true;
                clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = false;
                clip.keepOriginalPositionXZ = false;
                importer.clipAnimations = new[] { clip };
                importer.SaveAndReimport();
            }
        }

        public static void ApplyCuratedManifest()
        {
            var manifest = JsonUtility.FromJson<TheatreDanceMixamoManifest>(File.ReadAllText(ManifestAssetPath));
            foreach (var entry in manifest.clips)
            {
                string path = MixamoAssetsDir + "/" + entry.stateName + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                var clip = importer.defaultClipAnimations[0];
                var source = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .First(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
                float fps = source.frameRate;
                clip.name = entry.stateName;
                clip.firstFrame += entry.trimStartSeconds * fps;
                clip.lastFrame = clip.firstFrame + (entry.trimEndSeconds - entry.trimStartSeconds) * fps;
                clip.loopTime = true;
                clip.loopPose = true;
                clip.lockRootRotation = true;
                clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = true;
                clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = false;
                clip.keepOriginalPositionXZ = false;
                importer.clipAnimations = new[] { clip };
                importer.SaveAndReimport();
                entry.clipLengthSeconds = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .First(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal)).length;
            }
            File.WriteAllText(ManifestAssetPath, JsonUtility.ToJson(manifest, true) + "\n");
            AssetDatabase.SaveAssets();
        }

        [MenuItem("YunaLegend/Fase 9 - Teatro/Importar mocap Mixamo (Downloads/MixamoDanca)", false, 37)]
        public static void ImportFromInbox()
        {
            ImportFromFolder(DefaultInboxPath);
        }

        public static int ImportFromFolder(string inboxFolder)
        {
            if (string.IsNullOrWhiteSpace(inboxFolder) || !Directory.Exists(inboxFolder))
            {
                Debug.LogWarning("THEATRE_MIXAMO_AWAITING_CLIPS inbox_missing=" + inboxFolder);
                return 0;
            }

            string[] fbxFiles = Directory.GetFiles(inboxFolder, "*.fbx", SearchOption.TopDirectoryOnly)
                .Concat(Directory.GetFiles(inboxFolder, "*.FBX", SearchOption.TopDirectoryOnly))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (fbxFiles.Length == 0)
            {
                Debug.LogWarning("THEATRE_MIXAMO_AWAITING_CLIPS inbox_empty=" + inboxFolder);
                return 0;
            }

            if (File.Exists(ManifestAssetPath))
            {
                var curated = JsonUtility.FromJson<TheatreDanceMixamoManifest>(File.ReadAllText(ManifestAssetPath));
                if (curated != null && curated.version >= 2 && curated.HasClips)
                {
                    ApplyCuratedManifest();
                    return curated.clips.Length;
                }
            }

            Directory.CreateDirectory(MixamoAssetsDir);
            var importedClips = new List<(AnimationClip clip, TheatreDanceMixamoClipEntry entry)>();

            for (int i = 0; i < fbxFiles.Length; i++)
            {
                string srcPath = fbxFiles[i];
                string fileName = Path.GetFileName(srcPath);
                string slug = SanitizeSlug(Path.GetFileNameWithoutExtension(fileName));
                string stateName = "mixamo-" + slug;
                string dstPath = MixamoAssetsDir + "/" + stateName + ".fbx";

                File.Copy(srcPath, dstPath, overwrite: true);
                AssetDatabase.ImportAsset(dstPath, ImportAssetOptions.ForceSynchronousImport);

                AnimationClip clip = ConfigureMixamoHumanoidClip(
                    dstPath,
                    stateName,
                    useRootMotion: false,
                    out float rawLength,
                    out float trimStart,
                    out float trimEnd);
                if (clip == null)
                {
                    throw new InvalidOperationException("Failed to extract Humanoid AnimationClip from Mixamo FBX: " + srcPath);
                }

                float clipLen = Mathf.Max(0.1f, clip.length);
                // Store the actual clip duration. The playback clock loops without stretching.
                float effectiveLength = clipLen;
                float timeScale = effectiveLength / TargetPhraseSeconds;
                var entry = new TheatreDanceMixamoClipEntry
                {
                    stateName = stateName,
                    sourceFile = fileName,
                    mixamoName = Path.GetFileNameWithoutExtension(fileName),
                    section = SectionOrder[i % SectionOrder.Length],
                    beatCount = 8,
                    clipLengthSeconds = effectiveLength,
                    trimStartSeconds = trimStart,
                    trimEndSeconds = trimEnd,
                    useRootMotion = false,
                    mirror = false,
                    dancerRole = "All"
                };

                importedClips.Add((clip, entry));
                Debug.Log($"THEATRE_MIXAMO_CLIP_OK state={stateName} section={entry.section} source={fileName} raw={rawLength:F3}s trim=[{trimStart:F2}..{trimEnd:F2}]s final={effectiveLength:F3}s scale={timeScale:F2}x human={clip.humanMotion}");
            }

            RegisterClipsInController(importedClips.Select(x => x.clip).ToArray());

            var manifest = new TheatreDanceMixamoManifest
            {
                version = 1,
                defaultSource = "Mixamo",
                inboxPath = DefaultInboxPath + "/",
                status = "ready",
                clips = importedClips.Select(x => x.entry).ToArray()
            };

            File.WriteAllText(ManifestAssetPath, JsonUtility.ToJson(manifest, prettyPrint: true) + "\n");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"THEATRE_MIXAMO_IMPORT_OK count={importedClips.Count} manifest={ManifestAssetPath}");
            return importedClips.Count;
        }

        private static AnimationClip ConfigureMixamoHumanoidClip(
            string fbxPath,
            string stateName,
            bool useRootMotion,
            out float rawLengthSeconds,
            out float trimStartSeconds,
            out float trimEndSeconds)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("ModelImporter not found for " + fbxPath);
            }

            // Extract animation only (even if downloaded With Skin) and retarget via Humanoid
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = true;
            importer.resampleCurves = true;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.autoGenerateAvatarMappingIfUnspecified = true;
            importer.SaveAndReimport();

            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0)
            {
                throw new InvalidOperationException("No animation take found inside Mixamo FBX: " + fbxPath);
            }

            // Measure raw length from the default imported clip
            AnimationClip rawClip = AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
            ModelImporterClipAnimation clipDef = defaults[0];
            float totalFrames = Mathf.Max(1f, clipDef.lastFrame - clipDef.firstFrame);
            float fps = rawClip != null && rawClip.frameRate > 1f ? rawClip.frameRate : 30f;
            rawLengthSeconds = rawClip != null && rawClip.length > 0.05f ? rawClip.length : totalFrames / fps;

            // Smart rhythmic trim: long Mixamo clips (>5.4s) are trimmed to a centered ~4.3s phrase
            // so time-scaling stays comfortably human (~0.95x-1.10x) instead of speeding up 3x.
            if (rawLengthSeconds > MaxUntrimmedClipSeconds)
            {
                float startSec = (rawLengthSeconds - PreferredTrimWindowSeconds) * 0.35f;
                float endSec = startSec + PreferredTrimWindowSeconds;
                clipDef.firstFrame = clipDef.firstFrame + startSec * fps;
                clipDef.lastFrame = Mathf.Min(clipDef.lastFrame, clipDef.firstFrame + PreferredTrimWindowSeconds * fps);
                trimStartSeconds = startSec;
                trimEndSeconds = endSec;
            }
            else
            {
                trimStartSeconds = 0f;
                trimEndSeconds = rawLengthSeconds;
            }

            clipDef.name = stateName;
            clipDef.loopTime = true;
            clipDef.loopPose = true;
            clipDef.lockRootRotation = !useRootMotion;
            clipDef.keepOriginalOrientation = true;
            clipDef.lockRootHeightY = true;
            clipDef.keepOriginalPositionY = true;
            clipDef.lockRootPositionXZ = !useRootMotion;
            clipDef.keepOriginalPositionXZ = true;

            importer.clipAnimations = new[] { clipDef };
            importer.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
        }

        private static void RegisterClipsInController(AnimationClip[] mixamoClips)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(TheatreDance3DImporter.ControllerAssetPath);
            if (controller == null)
            {
                throw new InvalidOperationException("Missing shared dancer AnimatorController at " + TheatreDance3DImporter.ControllerAssetPath);
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            // Remove previous mixamo-* states only; keep all procedural, error, and bow states untouched
            foreach (ChildAnimatorState child in sm.states.ToArray())
            {
                if (child.state != null && child.state.name.StartsWith("mixamo-", StringComparison.Ordinal))
                {
                    sm.RemoveState(child.state);
                }
            }

            AnimatorControllerLayer[] layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            for (int i = 0; i < mixamoClips.Length; i++)
            {
                AnimationClip clip = mixamoClips[i];
                AnimatorState state = sm.AddState(clip.name, new Vector3(560f, i * 65f, 0f));
                state.motion = clip;
                state.iKOnFeet = false;
                state.writeDefaultValues = true;
            }

            EditorUtility.SetDirty(controller);
        }

        private static string SanitizeSlug(string raw)
        {
            var chars = new List<char>(raw.Length);
            bool lastDash = false;
            foreach (char c in raw.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c))
                {
                    chars.Add(c);
                    lastDash = false;
                }
                else if (!lastDash && chars.Count > 0)
                {
                    chars.Add('-');
                    lastDash = true;
                }
            }
            string result = new string(chars.ToArray()).Trim('-');
            return string.IsNullOrEmpty(result) ? "clip" : result;
        }
    }
}
