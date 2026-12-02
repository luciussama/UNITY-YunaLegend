using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.Illustrated25D;
using YunaLegend.Picnic.Core;
using YunaLegend.Picnic.Runtime;

namespace YunaLegend.YunaIllustration.Editor
{
    /// <summary>
    /// Builds Unity 2D Animation assets (Prefab, AnimatorController, and 60 FPS AnimationClips)
    /// for Yuna's skeletal 2D rig in Stage 1 (Dark Room) using her original cream-dress &amp; single-ponytail art,
    /// and renders a multi-pose visual review sheet under Stage 1's RoomPenumbraT054 shader.
    /// </summary>
    public static class DarkRoomYunaRigBuilder
    {
        private const string RigAssetDir = "Assets/Art/Illustrated25D/Yuna/Rig2D";
        private const string PartsAssetDir = "Assets/Art/Illustrated25D/Yuna/Rig2D/Resources/DarkRoom/YunaRig2D";
        private const string ResourceRoot = DarkRoomYunaRigAdapter.DarkRoomResourceRoot;

        [MenuItem("YunaLegend/Fase 1 - Quarto Escuro/Reconstruir Rig 2D e Clipes", false, 15)]
        public static void BuildAll()
        {
            ConfigurePartImporters();
            BuildPrefabAndClips();
            Debug.Log("DARKROOM_YUNA_RIG2D_OK prefab, controller and 60 FPS clips built at " + RigAssetDir);
        }

        public static void SlicePartsBuildAndCaptureReview()
        {
            string brainDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".gemini", "antigravity", "brain", "6d8fb946-5b04-4b20-ac6a-4f4aba913b88");

            string partsSheet = Path.Combine(brainDir, "stage1_yuna_parts_sheet_1795968040642.jpg");
            string exprSheet = Path.Combine(brainDir, "stage1_yuna_expressions_sheet_1795967997577.jpg");

            if (File.Exists(partsSheet) && File.Exists(exprSheet))
            {
                SliceSheetsIntoResources(partsSheet, exprSheet);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigurePartImporters();
            BuildPrefabAndClips();

            string reviewOut = Path.Combine(brainDir, "stage1-yuna-original-dress-rig2d-review.png");
            CaptureDarkRoomPoseSheet(reviewOut);
            Debug.Log("DARKROOM_YUNA_RIG2D_REVIEW_OK -> " + reviewOut);
        }

        public static void BuildAllAndCaptureReview()
        {
            ConfigurePartImporters();
            BuildPrefabAndClips();
            string reviewOut = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".gemini", "antigravity", "brain", "6d8fb946-5b04-4b20-ac6a-4f4aba913b88",
                "stage1-yuna-original-dress-rig2d-review.png");
            CaptureDarkRoomPoseSheet(reviewOut);
            Debug.Log("DARKROOM_YUNA_RIG2D_REVIEW_OK -> " + reviewOut);
        }

        private static void SliceSheetsIntoResources(string partsSheetPath, string exprSheetPath)
        {
            Directory.CreateDirectory(PartsAssetDir);

            Texture2D partsTex = LoadRawTexture(partsSheetPath);
            Texture2D exprTex = LoadRawTexture(exprSheetPath);
            try
            {
                // Parts sheet layout (Unity texture origin is bottom-left: y=0 bottom, y=1 top):
                // Top row (y: 0.46..1.00): Head [0..0.35], Ponytail [0.35..0.60], TorsoDress [0.60..1.00]
                // Bottom row (y: 0.00..0.46): ArmFront [0..0.48], LegFront [0.48..1.00]
                SaveCleanPart(partsTex, 0.00f, 0.46f, 0.35f, 1.00f, Path.Combine(PartsAssetDir, "yuna_head_happy.png"), Color.white);
                SaveCleanPart(partsTex, 0.35f, 0.46f, 0.60f, 1.00f, Path.Combine(PartsAssetDir, "yuna_pigtail_back.png"), Color.white);
                SaveCleanPart(partsTex, 0.60f, 0.46f, 1.00f, 1.00f, Path.Combine(PartsAssetDir, "yuna_torso_dress.png"), Color.white);

                var backLimbTint = new Color(0.76f, 0.72f, 0.70f, 1f);
                SaveCleanPart(partsTex, 0.00f, 0.00f, 0.48f, 0.46f, Path.Combine(PartsAssetDir, "yuna_arm_front.png"), Color.white);
                SaveCleanPart(partsTex, 0.00f, 0.00f, 0.48f, 0.46f, Path.Combine(PartsAssetDir, "yuna_arm_back.png"), backLimbTint);
                SaveCleanPart(partsTex, 0.48f, 0.00f, 1.00f, 0.46f, Path.Combine(PartsAssetDir, "yuna_leg_front.png"), Color.white);
                SaveCleanPart(partsTex, 0.48f, 0.00f, 1.00f, 0.46f, Path.Combine(PartsAssetDir, "yuna_leg_back.png"), backLimbTint);

                // Expressions sheet: left = Scared, right = Panic
                SaveCleanPart(exprTex, 0.00f, 0.00f, 0.50f, 1.00f, Path.Combine(PartsAssetDir, "yuna_head_scared.png"), Color.white);
                SaveCleanPart(exprTex, 0.50f, 0.00f, 1.00f, 1.00f, Path.Combine(PartsAssetDir, "yuna_head_panic.png"), Color.white);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(partsTex);
                UnityEngine.Object.DestroyImmediate(exprTex);
            }
        }

        private static Texture2D LoadRawTexture(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(bytes, false);
            return tex;
        }

        private static void SaveCleanPart(
            Texture2D source,
            float uMin,
            float vMin,
            float uMax,
            float vMax,
            string outPath,
            Color tint)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(uMin * source.width), 0, source.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(vMin * source.height), 0, source.height - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(uMax * source.width), x0 + 1, source.width);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(vMax * source.height), y0 + 1, source.height);
            int w = x1 - x0;
            int h = y1 - y0;

            Color[] raw = source.GetPixels(x0, y0, w, h);
            var px = new Color32[w * h];
            for (int i = 0; i < raw.Length; i++)
            {
                px[i] = raw[i];
            }

            // 1. Flood-fill background starting from all 4 border edges of the crop.
            // Only near-white pixels reachable from the outside become transparent,
            // preserving 100% opaque cream dress, white socks, and eye sclera inside the dark-sepia outlines!
            var isBg = new bool[w * h];
            var queue = new Queue<int>(w * 2 + h * 2);

            void TrySeed(int x, int y)
            {
                int idx = y * w + x;
                if (isBg[idx]) return;
                Color32 c = px[idx];
                if (IsBackgroundWhite(c, 232))
                {
                    isBg[idx] = true;
                    queue.Enqueue(idx);
                }
            }

            for (int x = 0; x < w; x++)
            {
                TrySeed(x, 0);
                TrySeed(x, h - 1);
            }
            for (int y = 0; y < h; y++)
            {
                TrySeed(0, y);
                TrySeed(w - 1, y);
            }

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int cx = cur % w;
                int cy = cur / w;
                if (cx > 0) TrySeed(cx - 1, cy);
                if (cx + 1 < w) TrySeed(cx + 1, cy);
                if (cy > 0) TrySeed(cx, cy - 1);
                if (cy + 1 < h) TrySeed(cx, cy + 1);
            }

            // 2. Apply alpha, soft 1px anti-alias fringe cleanup against white halos, and optional back-limb tint
            int minX = w;
            int minY = h;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (isBg[idx])
                    {
                        px[idx] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color32 c = px[idx];
                    bool touchesBg = (x > 0 && isBg[idx - 1])
                        || (x + 1 < w && isBg[idx + 1])
                        || (y > 0 && isBg[idx - w])
                        || (y + 1 < h && isBg[idx + w]);

                    byte alpha = 255;
                    if (touchesBg)
                    {
                        float lum = (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f) / 255f;
                        if (lum > 0.82f)
                        {
                            float t = Mathf.InverseLerp(0.98f, 0.82f, lum);
                            alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(t) * 255f);
                        }
                    }

                    if (alpha > 8)
                    {
                        c.r = (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * tint.r), 0, 255);
                        c.g = (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * tint.g), 0, 255);
                        c.b = (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * tint.b), 0, 255);
                        c.a = alpha;
                        px[idx] = c;

                        if (x < minX) minX = x;
                        if (y < minY) minY = y;
                        if (x > maxX) maxX = x;
                        if (y > maxY) maxY = y;
                    }
                    else
                    {
                        px[idx] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                throw new InvalidOperationException("No foreground pixels found while slicing " + outPath);
            }

            const int pad = 4;
            int outW = (maxX - minX + 1) + pad * 2;
            int outH = (maxY - minY + 1) + pad * 2;
            var cropped = new Color32[outW * outH];
            for (int y = minY; y <= maxY; y++)
            {
                int dy = (y - minY) + pad;
                for (int x = minX; x <= maxX; x++)
                {
                    int dx = (x - minX) + pad;
                    cropped[dy * outW + dx] = px[y * w + x];
                }
            }

            var outTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            outTex.SetPixels32(cropped);
            outTex.Apply(false, false);
            File.WriteAllBytes(outPath, outTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(outTex);
        }

        private static bool IsBackgroundWhite(Color32 c, int threshold)
        {
            int maxC = Math.Max(c.r, Math.Max(c.g, c.b));
            int minC = Math.Min(c.r, Math.Min(c.g, c.b));
            return minC >= threshold && (maxC - minC) <= 22;
        }

        private static void ConfigurePartImporters()
        {
            if (!Directory.Exists(PartsAssetDir))
            {
                return;
            }

            string[] partFiles = Directory.GetFiles(PartsAssetDir, "*.png");
            foreach (string path in partFiles)
            {
                string assetPath = path.Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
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
            if (!view.TryBuild(60, ResourceRoot, singlePonytail: true))
            {
                UnityEngine.Object.DestroyImmediate(host);
                throw new InvalidOperationException("Failed to build DarkRoom YunaRig2D from Resources/" + ResourceRoot);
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
                view.TryBuild(60 + i * 10, ResourceRoot, singlePonytail: true);
                bool poseOnGround = row == 1 || i == 0 || i == 3;
                if (i == 1)
                {
                    // Advance past takeoff anticipation crouch so pose 1 displays the full upward JumpRise stretch.
                    view.ApplyPose(poses[i], 1, 1f, 0.20f, onGround: false);
                }
                view.ApplyPose(poses[i], 1, 1f, 0f, onGround: poseOnGround);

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
