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
    /// <summary>Imports only the three user-provided falls; never visits the dance inbox.</summary>
    public static class TheatreDanceClumsyImporter
    {
        public const string AssetsFolder = "Assets/Art/Theatre/Resources/TheatreDance/Clumsy";
        public const string CatalogPath = "Assets/Art/Theatre/Resources/TheatreDance/clumsy-catalog.json";
        private const string Inbox = "/Users/sergio/Downloads/MixamoClumsy";
        private static readonly string[] Sources =
        {
            "01-Stumble Backwards.fbx", "02-Falling Down.fbx", "03-Falling Flat Impact.fbx"
        };
        private static readonly string[] States =
        {
            "clumsy-stumble-backwards", "clumsy-falling-down", "clumsy-falling-flat-impact"
        };

        [MenuItem("YunaLegend/Fase 9 - Teatro/Importar quedas clumsy", false, 38)]
        public static void Import()
        {
            Directory.CreateDirectory(AssetsFolder);
            var entries = new List<TheatreDanceClumsyEntry>();
            var clips = new List<AnimationClip>();
            for (int i = 0; i < Sources.Length; i++)
            {
                string path = AssetsFolder + "/" + Sources[i];
                File.Copy(Path.Combine(Inbox, Sources[i]), path, true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.autoGenerateAvatarMappingIfUnspecified = true;
                importer.importAnimation = true;
                importer.importCameras = false;
                importer.importLights = false;
                importer.importBlendShapes = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.animationCompression = ModelImporterAnimationCompression.Off;
                importer.resampleCurves = true;
                importer.SaveAndReimport();
                ModelImporterClipAnimation take = importer.defaultClipAnimations[0];
                take.name = States[i] + "-fall";
                take.loopTime = false;
                take.loopPose = false;
                take.lockRootRotation = true;
                take.keepOriginalOrientation = true;
                take.lockRootHeightY = true;
                take.keepOriginalPositionY = true;
                take.lockRootPositionXZ = true;
                take.keepOriginalPositionXZ = true;
                importer.clipAnimations = new[] { take };
                importer.SaveAndReimport();
                var source = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .First(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
                if (!source.humanMotion)
                {
                    throw new InvalidOperationException("Clumsy source is not Humanoid: " + path);
                }
                AnimationClip combined = BuildFallAndRewind(source, States[i]);
                string clipPath = AssetsFolder + "/" + States[i] + ".anim";
                AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(combined, existing);
                    UnityEngine.Object.DestroyImmediate(combined);
                    combined = existing;
                }
                else
                {
                    AssetDatabase.CreateAsset(combined, clipPath);
                }
                clips.Add(combined);
                entries.Add(new TheatreDanceClumsyEntry
                {
                    stateName = States[i], sourceFile = Sources[i], clipLengthSeconds = combined.length
                });
                Debug.Log("THEATRE_CLUMSY_IMPORTED state=" + States[i] + ";fall_seconds="
                    + source.length + ";total_seconds=" + combined.length + ";human=" + combined.humanMotion);
            }
            RegisterStates(clips);
            File.WriteAllText(CatalogPath, JsonUtility.ToJson(new TheatreDanceClumsyCatalog
            {
                clips = entries.ToArray()
            }, true) + "\n");
            AssetDatabase.ImportAsset(CatalogPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Play the supplied fall, then retrace exactly the same poses back to standing.</summary>
        public static AnimationClip BuildFallAndRewind(AnimationClip source, string name)
        {
            float duration = source.length;
            var result = UnityEngine.Object.Instantiate(source);
            result.name = name;
            result.ClearCurves();
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                AnimationCurve original = AnimationUtility.GetEditorCurve(source, binding);
                var keys = new List<Keyframe>(original.keys);
                if (keys.Count == 0)
                {
                    continue;
                }
                if (keys[0].time > 0f)
                {
                    keys.Insert(0, new Keyframe(0f, original.Evaluate(0f)));
                }
                if (keys[keys.Count - 1].time < duration - 0.00001f)
                {
                    keys.Add(new Keyframe(duration, original.Evaluate(duration)));
                }
                // Zero velocity at the comic impact avoids a derivative discontinuity.
                Keyframe impact = keys[keys.Count - 1];
                impact.inTangent = 0f;
                impact.outTangent = 0f;
                keys[keys.Count - 1] = impact;
                int count = keys.Count;
                for (int i = count - 2; i >= 0; i--)
                {
                    Keyframe originalKey = keys[i];
                    var reverse = new Keyframe(2f * duration - originalKey.time, originalKey.value,
                        -originalKey.outTangent, -originalKey.inTangent,
                        originalKey.outWeight, originalKey.inWeight);
                    reverse.weightedMode = ReverseWeightedMode(originalKey.weightedMode);
                    keys.Add(reverse);
                }
                var curve = new AnimationCurve(keys.ToArray());
                AnimationUtility.SetEditorCurve(result, binding, curve);
            }
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(result);
            settings.loopTime = false;
            settings.loopBlend = false;
            settings.startTime = 0f;
            settings.stopTime = duration * 2f;
            AnimationUtility.SetAnimationClipSettings(result, settings);
            result.frameRate = source.frameRate;
            return result;
        }

        private static WeightedMode ReverseWeightedMode(WeightedMode mode)
        {
            if (mode == WeightedMode.In)
            {
                return WeightedMode.Out;
            }
            return mode == WeightedMode.Out ? WeightedMode.In : mode;
        }

        private static void RegisterStates(IEnumerable<AnimationClip> clips)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(TheatreDance3DImporter.ControllerAssetPath);
            if (controller == null)
            {
                throw new InvalidOperationException("Missing shared dancer controller.");
            }
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (AnimationClip clip in clips)
            {
                AnimatorState state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == clip.name)
                    ?? machine.AddState(clip.name);
                state.motion = clip;
                state.writeDefaultValues = true;
                EditorUtility.SetDirty(state);
            }
            EditorUtility.SetDirty(controller);
        }
    }
}
