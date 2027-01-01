#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace YunaLegend.Theatre.PlayTests
{
    public sealed class YunaMultiviewPilotPlayTests
    {
        [UnityTest]
        public IEnumerator PilotRetargetsAllCurrentMixamoAndClumsyStates()
        {
            const string root = "Assets/Art/Theatre/";
            GameObject source = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                root + "Resources/TheatreDance/Models/yuna-rigada.fbx"));
            GameObject pilot = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                root + "Pilots/YunaMultiview/YunaMultiviewPilot.prefab"));
            var meshes = new Dictionary<SkinnedMeshRenderer, Mesh>();
            foreach (SkinnedMeshRenderer renderer in pilot.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                meshes.Add(renderer, new Mesh());
            }
            try
            {
                Animator current = source.GetComponent<Animator>();
                Animator candidate = pilot.GetComponent<Animator>();
                current.runtimeAnimatorController = candidate.runtimeAnimatorController;
                Assert.That(candidate.avatar.isValid && candidate.isHuman, Is.True);
                foreach (Animator animator in new[] { current, candidate })
                {
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.Rebind();
                    animator.SetInteger("Step", -1);
                    animator.speed = 0f;
                }
                yield return null;
                int samples = 0;
                int clips = 0;
                float maximumDifference = 0f;
                foreach (AnimationClip clip in candidate.runtimeAnimatorController.animationClips.Distinct())
                {
                    if (!clip.name.StartsWith("mixamo-", StringComparison.Ordinal) &&
                        !clip.name.StartsWith("clumsy-", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    clips++;
                    for (int frame = 0; frame <= 8; frame++)
                    {
                        float phase = frame / 8f;
                        current.Play(clip.name, 0, phase);
                        candidate.Play(clip.name, 0, phase);
                        current.Update(0f);
                        candidate.Update(0f);
                        yield return null;
                        Assert.That(candidate.GetCurrentAnimatorStateInfo(0).IsName(clip.name), Is.True, clip.name);
                        Assert.That(current.GetCurrentAnimatorStateInfo(0).IsName(clip.name), Is.True, clip.name);
                        Assert.That(candidate.IsInTransition(0), Is.False, clip.name);
                        for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                        {
                            Transform a = current.GetBoneTransform((HumanBodyBones)i);
                            Transform b = candidate.GetBoneTransform((HumanBodyBones)i);
                            Assert.That(a == null, Is.EqualTo(b == null), ((HumanBodyBones)i).ToString());
                            if (a == null)
                            {
                                continue;
                            }
                            maximumDifference = Mathf.Max(maximumDifference, Vector3.Distance(
                                source.transform.InverseTransformPoint(a.position),
                                pilot.transform.InverseTransformPoint(b.position)));
                        }
                        foreach (var pair in meshes)
                        {
                            pair.Key.BakeMesh(pair.Value);
                            Assert.That(pair.Value.vertexCount, Is.GreaterThan(0));
                            Assert.That(pair.Value.vertices.All(v => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z)), Is.True, clip.name);
                        }
                        samples++;
                    }
                }
                Assert.That(clips, Is.EqualTo(17));
                Assert.That(maximumDifference, Is.LessThan(.001f));
                Directory.CreateDirectory("Evidence/Theatre/Ticket8-Yuna");
                File.WriteAllText("Evidence/Theatre/Ticket8-Yuna/playmode-pilot.txt",
                    FormattableString.Invariant($"clips={clips}\nsamples={samples}\nmaxBoneDifferenceMetres={maximumDifference:R}\n"));
            }
            finally
            {
                foreach (Mesh mesh in meshes.Values)
                {
                    UnityEngine.Object.Destroy(mesh);
                }
                UnityEngine.Object.Destroy(source);
                UnityEngine.Object.Destroy(pilot);
            }
        }
    }
}
#endif
