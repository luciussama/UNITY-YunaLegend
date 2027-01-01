using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace YunaLegend.EditorScripts
{
    /// <summary>Measures bind versus neutral Humanoid shoe axes before avatar calibration.</summary>
    public static class TheatreDanceFootAvatarCalibration
    {
        public static void ConfigureFootIk()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(TheatreDance3DImporter.ControllerAssetPath);
            AnimatorControllerLayer[] layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;
            foreach (var child in controller.layers[0].stateMachine.states)
            {
                if (child.state.name.StartsWith("mixamo-", StringComparison.Ordinal))
                {
                    child.state.iKOnFeet = false;
                    EditorUtility.SetDirty(child.state);
                }
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        public static void Diagnose()
        {
            foreach (string path in new[]
            {
                "Assets/Art/Theatre/Resources/TheatreDance/Models/yuna-rigada.fbx",
                "Assets/Art/Theatre/Resources/TheatreDance/Models/azul-rigada.fbx",
                "Assets/Art/Theatre/Resources/TheatreDance/Models/amarela-rigada.fbx",
                "Assets/Art/Theatre/Resources/TheatreDance/Animations/Mixamo/mixamo-01-hip-hop-dancing.fbx"
            })
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null)
                {
                    Debug.LogWarning("FOOT434 missing " + path);
                    continue;
                }
                var instance = UnityEngine.Object.Instantiate(model);
                var animator = instance.GetComponent<Animator>();
                LogAxes(path, "bind", instance, animator);
                using (var handler = new HumanPoseHandler(animator.avatar, instance.transform))
                {
                    var pose = new HumanPose { muscles = new float[HumanTrait.MuscleCount], bodyRotation = Quaternion.identity };
                    handler.SetHumanPose(ref pose);
                    LogAxes(path, "neutral", instance, animator);
                }
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void LogAxes(string path, string phase, GameObject instance, Animator animator)
        {
            foreach (bool left in new[] { true, false })
            {
                var foot = animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                var toe = animator.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                var axis = instance.transform.InverseTransformDirection((toe.position - foot.position).normalized);
                Debug.Log(FormattableString.Invariant($"FOOT434 {path} {phase} {(left ? "L" : "R")} axis={axis:F5} pitch={Mathf.Asin(axis.y) * Mathf.Rad2Deg:F3} yaw={Mathf.Atan2(axis.x,axis.z)*Mathf.Rad2Deg:F3} localRotation={foot.localRotation:F5} localPos={toe.localPosition:F5}"));
            }
        }
    }
}
