using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.Illustrated25D;
using YunaLegend.Illustrated25D.Environment;
using YunaLegend.Picnic.Core;
using YunaLegend.Picnic.Runtime;

namespace YunaLegend.YunaIllustration.Editor
{
    /// <summary>
    /// Builds Unity 2D Animation assets (Prefab, AnimatorController, and 60 FPS AnimationClips)
    /// for Yuna's skeletal 2D rig in Stage 1 (Dark Room) and renders a pose verification sheet.
    /// </summary>
    public static class DarkRoomYunaRigBuilder
    {
        private const string RigAssetDir = "Assets/Art/Illustrated25D/Yuna/Rig2D";

        [MenuItem("YunaLegend/Fase 1 - Quarto Escuro/Reconstruir Rig 2D e Clipes", false, 15)]
        public static void BuildAll()
        {
            BuildPrefabAndClips();
            Debug.Log("DARKROOM_YUNA_RIG2D_OK prefab, controller and 60 FPS clips built at " + RigAssetDir);
        }

        public static void BuildAllAndCaptureReview()
        {
            BuildPrefabAndClips();
            string reviewOut = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".gemini", "antigravity", "brain", "6d8fb946-5b04-4b20-ac6a-4f4aba913b88",
                "stage1-yuna-rig2d-review.png");
            CaptureDarkRoomPoseSheet(reviewOut);
            Debug.Log("DARKROOM_YUNA_RIG2D_REVIEW_OK -> " + reviewOut);
        }

        private static void BuildPrefabAndClips()
        {
            Directory.CreateDirectory(RigAssetDir);

            AnimationClip idleClip = BuildClip("DarkRoom_Yuna_Idle", 2.24f, true, t =>
                PicnicYunaRigState.Evaluate(true, 0f, 0f, PicnicTerrain.Wood, 0f, t, false, false, 0f));
            AnimationClip runClip = BuildClip("DarkRoom_Yuna_Run", 1f / 2.25f, true, t =>
                PicnicYunaRigState.Evaluate(true, 210f, 0f, PicnicTerrain.Wood, 0f, t, false, false, 0f));
            AnimationClip jumpClip = BuildClip("DarkRoom_Yuna_JumpRise", 0.35f, false, t =>
                PicnicYunaRigState.Evaluate(false, 210f, -360f, PicnicTerrain.Wood, 0f, t, false, false, 0f));
            AnimationClip fallClip = BuildClip("DarkRoom_Yuna_Fall", 0.35f, false, t =>
                PicnicYunaRigState.Evaluate(false, 210f, 260f, PicnicTerrain.Wood, 0f, t, false, false, 0f));
            AnimationClip stumbleClip = BuildClip("DarkRoom_Yuna_Stumble", 0.28f, false, t =>
                PicnicYunaRigState.Evaluate(true, 160f, 0f, PicnicTerrain.Gravel, 0.85f, t, false, false, 0f));

            string controllerPath = RigAssetDir + "/DarkRoom_YunaRig2D.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            AnimatorState runState = sm.AddState("Run");
            runState.motion = runClip;
            AnimatorState jumpState = sm.AddState("JumpRise");
            jumpState.motion = jumpClip;
            AnimatorState fallState = sm.AddState("Fall");
            fallState.motion = fallClip;
            AnimatorState stumbleState = sm.AddState("Stumble");
            stumbleState.motion = stumbleClip;
            sm.defaultState = idleState;

            var host = new GameObject("DarkRoom_YunaRig2D");
            host.transform.localScale = Vector3.one * DarkRoomYunaRigState.DarkRoomRigWorldScale;
            var view = host.AddComponent<PicnicYunaRigView>();
            if (!view.TryBuild(60))
            {
                UnityEngine.Object.DestroyImmediate(host);
                throw new InvalidOperationException("Failed to build DarkRoom YunaRig2D from Resources/Picnic/YunaRig2D.");
            }

            foreach (Renderer r in host.GetComponentsInChildren<Renderer>(true))
            {
                if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                {
                    UnityEngine.Object.DestroyImmediate(r.gameObject);
                }
            }

            var animator = host.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            string prefabPath = RigAssetDir + "/DarkRoom_YunaRig2D.prefab";
            PrefabUtility.SaveAsPrefabAsset(host, prefabPath);
            UnityEngine.Object.DestroyImmediate(host);
            AssetDatabase.SaveAssets();
        }

        private static AnimationClip BuildClip(
            string clipName,
            float duration,
            bool loop,
            Func<float, PicnicYunaRigPose> sampler)
        {
            var clip = new AnimationClip { name = clipName, frameRate = 60f };
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            const int samples = 24;
            var hipsY = new AnimationCurve();
            var torsoZ = new AnimationCurve();
            var chestZ = new AnimationCurve();
            var headZ = new AnimationCurve();
            var pigBackZ = new AnimationCurve();
            var pigFarZ = new AnimationCurve();
            var legFrontZ = new AnimationCurve();
            var legBackZ = new AnimationCurve();
            var armFrontZ = new AnimationCurve();
            var armBackZ = new AnimationCurve();

            for (int i = 0; i <= samples; i++)
            {
                float t = (duration * i) / samples;
                PicnicYunaRigPose p = sampler(t);
                hipsY.AddKey(t, 0.44f + p.HipsBobY);
                torsoZ.AddKey(t, p.TorsoLeanDeg);
                chestZ.AddKey(t, p.ChestBendDeg * 0.72f);
                headZ.AddKey(t, p.HeadTiltDeg);
                pigBackZ.AddKey(t, p.BackPigtailDeg);
                pigFarZ.AddKey(t, -p.FrontPigtailDeg * 0.85f);
                legFrontZ.AddKey(t, p.FrontLegDeg);
                legBackZ.AddKey(t, p.BackLegDeg);
                armFrontZ.AddKey(t, p.FrontArmDeg);
                armBackZ.AddKey(t, p.BackArmDeg);
            }

            const string hips = "YunaRig2D/Bone_Hips";
            const string torso = hips + "/Bone_Torso";
            const string chest = torso + "/Bone_Chest";
            const string head = chest + "/Bone_Head";

            clip.SetCurve(hips, typeof(Transform), "m_LocalPosition.y", hipsY);
            clip.SetCurve(torso, typeof(Transform), "localEulerAnglesRaw.z", torsoZ);
            clip.SetCurve(chest, typeof(Transform), "localEulerAnglesRaw.z", chestZ);
            clip.SetCurve(head, typeof(Transform), "localEulerAnglesRaw.z", headZ);
            clip.SetCurve(head + "/Bone_PigtailBack", typeof(Transform), "localEulerAnglesRaw.z", pigBackZ);
            clip.SetCurve(head + "/Bone_PigtailFar", typeof(Transform), "localEulerAnglesRaw.z", pigFarZ);
            clip.SetCurve(hips + "/Bone_LegFront", typeof(Transform), "localEulerAnglesRaw.z", legFrontZ);
            clip.SetCurve(hips + "/Bone_LegBack", typeof(Transform), "localEulerAnglesRaw.z", legBackZ);
            clip.SetCurve(chest + "/Bone_ArmFront", typeof(Transform), "localEulerAnglesRaw.z", armFrontZ);
            clip.SetCurve(chest + "/Bone_ArmBack", typeof(Transform), "localEulerAnglesRaw.z", armBackZ);

            string clipPath = RigAssetDir + "/" + clipName + ".anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
            {
                AssetDatabase.DeleteAsset(clipPath);
            }

            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        private static void CaptureDarkRoomPoseSheet(string outPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("ReviewCam", typeof(Camera));
            Camera cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.045f, 0.085f, 1f);
            cam.transform.position = new Vector3(0f, 0.05f, -10f);

            Shader penumbraShader = Shader.Find("YunaLegend/RoomPenumbraT054");

            float cyclePx = PicnicYunaRigState.StridePixelsPerCycle;
            var poses = new PicnicYunaRigPose[]
            {
                // Top row: 4-stage Jump articulation (1. Coiled Crouch, 2. Upward Launch, 3. Forward-Hunched Fall, 4. Impact Landing)
                PicnicYunaRigState.EvaluateJumpAnticipation(PicnicYunaExpression.Happy),
                PicnicYunaRigState.Evaluate(false, 210f, -440f, PicnicTerrain.Wood, 0f, 0.1f, false, false, 0f),
                PicnicYunaRigState.Evaluate(false, 210f, 260f, PicnicTerrain.Wood, 0f, 0.2f, false, false, 0f),
                PicnicYunaRigState.EvaluateJumpLanding(PicnicYunaExpression.Happy),
                // Bottom row: Run 0%, Run 50%, Idle, Stumble (Scared)
                PicnicYunaRigState.Evaluate(true, 210f, 0f, PicnicTerrain.Wood, 0f, 0f, false, false, 0f, cyclePx * 0.00f),
                PicnicYunaRigState.Evaluate(true, 210f, 0f, PicnicTerrain.Wood, 0f, 0f, false, false, 0f, cyclePx * 0.50f),
                PicnicYunaRigState.Evaluate(true, 0f, 0f, PicnicTerrain.Wood, 0f, 0.4f, false, false, 0f),
                PicnicYunaRigState.Evaluate(true, 160f, 0f, PicnicTerrain.Gravel, 0.85f, 0.14f, false, false, 0f, cyclePx * 0.55f),
            };

            for (int i = 0; i < poses.Length; i++)
            {
                int col = i % 4;
                int row = i / 4;
                float x = (col - 1.5f) * 1.45f;
                float y = row == 0 ? 0.35f : -1.45f;

                var host = new GameObject("DarkRoomYunaPose_" + i);
                host.transform.position = new Vector3(x, y, 0f);
                host.transform.localScale = Vector3.one * DarkRoomYunaRigState.DarkRoomRigWorldScale;
                var view = host.AddComponent<PicnicYunaRigView>();
                view.TryBuild(60 + i * 10);
                view.ApplyPose(poses[i], 1, 1f, 0f, onGround: row == 0 || i == 4 || i == 7);

                // Apply Stage 1's actual RoomPenumbraT054 shader (role 2) with Nanda blue light nearby!
                if (penumbraShader != null)
                {
                    foreach (Renderer r in host.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                        {
                            r.enabled = false;
                            continue;
                        }

                        var src = r.sharedMaterial;
                        var mat = new Material(penumbraShader);
                        if (src != null && src.mainTexture != null)
                        {
                            mat.mainTexture = src.mainTexture;
                        }
                        mat.SetFloat("_Sprite", r is SpriteRenderer ? 1f : 0f);
                        mat.SetFloat("_Role", 2f);
                        mat.SetFloat("_ZWrite", 0f);
                        mat.renderQueue = 3000;
                        r.sharedMaterial = mat;

                        var block = new MaterialPropertyBlock();
                        r.GetPropertyBlock(block);
                        block.SetVector("_MoonPosition", new Vector3(0f, 2.5f, 0f));
                        block.SetVector("_NandaPosition", new Vector3(x + 0.7f, y + 1.15f, 0f));
                        block.SetFloat("_MoonStrength", 0.85f);
                        block.SetFloat("_NandaStrength", 1.0f);
                        block.SetFloat("_Phosphor", 0.035f);
                        r.SetPropertyBlock(block);
                    }
                }
            }

            const int width = 1600;
            const int height = 900;
            var rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);

            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
