using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreDanceClumsyImportTests
    {
        private const string Folder = "Assets/Art/Theatre/Resources/TheatreDance/Clumsy/";

        [TestCase("01-Stumble Backwards.fbx", "clumsy-stumble-backwards", "bd242aaace1572fea4eca7e4273eff0b1699de8c3070b631455574bc7098b7d0")]
        [TestCase("02-Falling Down.fbx", "clumsy-falling-down", "5a9b8860a5c02bd0248713f2305a6c1d0852bfd529b058ab6e1cc1cd85b7a299")]
        [TestCase("03-Falling Flat Impact.fbx", "clumsy-falling-flat-impact", "996e273d414b68501955129219c3fcb01e9fc52464f2491de53895233ef3f48f")]
        public void ImportedSourcePreservesProvidedBytesAndHumanoidRecoveryRetracesEveryCurve(
            string sourceFile, string stateName, string expectedHash)
        {
            string path = Folder + sourceFile;
            using (var algorithm = SHA256.Create())
            {
                string hash = BitConverter.ToString(algorithm.ComputeHash(File.ReadAllBytes(path)))
                    .Replace("-", string.Empty).ToLowerInvariant();
                Assert.That(hash, Is.EqualTo(expectedHash));
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Human));
            AnimationClip source = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
            AnimationClip combined = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + stateName + ".anim");
            Assert.That(source.humanMotion, Is.True);
            Assert.That(combined, Is.Not.Null);
            Assert.That(combined.humanMotion, Is.True, "Generated .anim must retain Humanoid bindings.");
            Assert.That(combined.length, Is.EqualTo(source.length * 2f).Within(0.0001f));
            Assert.That(combined.isLooping, Is.False);
            EditorCurveBinding[] sourceBindings = AnimationUtility.GetCurveBindings(source);
            Assert.That(sourceBindings.Length, Is.GreaterThan(0));
            Assert.That(AnimationUtility.GetCurveBindings(combined).Length, Is.EqualTo(sourceBindings.Length));
            foreach (EditorCurveBinding binding in sourceBindings)
            {
                AnimationCurve forward = AnimationUtility.GetEditorCurve(source, binding);
                AnimationCurve recovery = AnimationUtility.GetEditorCurve(combined, binding);
                Assert.That(recovery, Is.Not.Null, binding.propertyName);
                // Imported key poses remain exact; easing at impact changes only the derivative.
                foreach (Keyframe key in forward.keys)
                {
                    Assert.That(recovery.Evaluate(key.time), Is.EqualTo(key.value).Within(0.0002f), binding.propertyName);
                }
                for (int frame = 0; frame <= 60; frame++)
                {
                    float time = source.length * frame / 60f;
                    Assert.That(recovery.Evaluate(time), Is.EqualTo(recovery.Evaluate(combined.length - time))
                        .Within(0.001f), binding.propertyName + " sample=" + frame);
                }
            }
        }

        [Test]
        public void ClumsyCatalogAndSourcesAreExcludedFromSectionDanceManifest()
        {
            var catalog = JsonUtility.FromJson<TheatreDanceClumsyCatalog>(
                Resources.Load<TextAsset>("TheatreDance/clumsy-catalog").text);
            var sections = JsonUtility.FromJson<TheatreDanceMixamoManifest>(
                Resources.Load<TextAsset>("TheatreDance/mixamo-manifest").text);
            Assert.That(catalog.HasClips, Is.True);
            foreach (TheatreDanceClumsyEntry entry in catalog.clips)
            {
                Assert.That(sections.clips.Any(c => c.stateName == entry.stateName || c.sourceFile == entry.sourceFile), Is.False);
                Assert.That(File.Exists("Assets/Art/Theatre/Resources/TheatreDance/Animations/Mixamo/" + entry.sourceFile), Is.False);
                Assert.That(AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + entry.stateName + ".anim").length,
                    Is.EqualTo(entry.clipLengthSeconds).Within(0.0001f));
            }
        }
    }
}
