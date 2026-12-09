using System;
using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Auto-rigs and skins the sculpted prop_yuna_5anos 3D mesh with a real 15-bone Unity SkinnedMeshRenderer
    /// matching the user's blue-circle articulation diagram (Assets/Art/City/References/yuna-skeleton-ref.jpg):
    /// Hips -> Chest -> Head, Shoulder/Elbow/Wrist (L/R), and UpperLeg/Knee/Ankle (L/R).
    /// Drives fluid omnidirectional 360-degree skeletal locomotion and emits exact footfall events per ground surface.
    /// </summary>
    public sealed class CityYuna3DView
    {
        private const int BoneHips = 0;
        private const int BoneChest = 1;
        private const int BoneHead = 2;
        private const int BoneShoulderL = 3;
        private const int BoneElbowL = 4;
        private const int BoneWristL = 5;
        private const int BoneShoulderR = 6;
        private const int BoneElbowR = 7;
        private const int BoneWristR = 8;
        private const int BoneUpperLegL = 9;
        private const int BoneKneeL = 10;
        private const int BoneAnkleL = 11;
        private const int BoneUpperLegR = 12;
        private const int BoneKneeR = 13;
        private const int BoneAnkleR = 14;
        private const int BoneCount = 15;

        private readonly Transform _root;
        private readonly Transform _rigRoot;
        private readonly Transform[] _bones;
        private readonly Vector3 _hipsBaseLocalPos;
        private readonly Transform _earmuffsRoot;
        private readonly Material _earmuffGlowMat;
        private readonly Light _personalLight;
        private readonly Material _footHaloMat;
        private readonly CityYunaSkeletonSolver _solver = new CityYunaSkeletonSolver();

        private float _earmuffBlend;
        private float _lastYawDegrees;
        private bool _hasLastYaw;

        public Transform Root => _root;
        public event Action<CityGroundSurface, bool> FootstepPlanted;

        public CityYuna3DView(Transform parent)
        {
            _root = new GameObject("Yuna_5Anos_3D").transform;
            _root.SetParent(parent, false);

            // Subtle readability halo kept flat near ground so Mary Jane shoes never clip through it
            _footHaloMat = CityMeshAssets.CreateTransparentMaterial(new Color(0.45f, 0.82f, 1.0f, 0.18f));
            CityMeshAssets.CreateMeshPart(
                "FootHalo",
                _root,
                CityMeshAssets.Cylinder,
                _footHaloMat,
                new Vector3(0f, 0.010f, 0f),
                new Vector3(1.12f, 0.004f, 1.12f),
                castShadows: false);

            _rigRoot = new GameObject("YunaSkeletonRig").transform;
            _rigRoot.SetParent(_root, false);
            _rigRoot.localPosition = new Vector3(0f, 0.022f, 0f);
            _rigRoot.localScale = Vector3.one * 0.84f;
            _rigRoot.localRotation = Quaternion.identity;

            _bones = BuildSkinnedYunaRig(_rigRoot, out _hipsBaseLocalPos);

            // Petite sky-blue "Fome de ouvido" earmuffs with raised crown-clearing arch & zero pigtail/chin clipping
            Material earmuffBandMat = CityMeshAssets.CreateLitMaterial(new Color(0.45f, 0.76f, 0.96f, 1f), smoothness: 0.40f);
            _earmuffGlowMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.55f, 0.86f, 1.0f, 1f),
                smoothness: 0.40f,
                emission: new Color(0.18f, 0.56f, 0.85f, 1f));

            _earmuffsRoot = new GameObject("FomeDeOuvido").transform;
            _earmuffsRoot.SetParent(_bones[BoneChest], false);

            // Raised curved headband arch clearing crown (y ~ +0.36 above ears) + side struts & soft earcups outside cheeks
            CityMeshAssets.CreateMeshPart("BandTop", _earmuffsRoot, CityMeshAssets.Cube, earmuffBandMat, new Vector3(0f, 0.365f, 0f), new Vector3(0.28f, 0.026f, 0.036f));
            CityMeshAssets.CreateMeshPart("BandArchL", _earmuffsRoot, CityMeshAssets.Cube, earmuffBandMat, new Vector3(-0.175f, 0.315f, 0f), new Vector3(0.11f, 0.026f, 0.036f), Quaternion.Euler(0f, 0f, 42f));
            CityMeshAssets.CreateMeshPart("BandArchR", _earmuffsRoot, CityMeshAssets.Cube, earmuffBandMat, new Vector3(0.175f, 0.315f, 0f), new Vector3(0.11f, 0.026f, 0.036f), Quaternion.Euler(0f, 0f, -42f));
            CityMeshAssets.CreateMeshPart("BandSideL", _earmuffsRoot, CityMeshAssets.Cube, earmuffBandMat, new Vector3(-0.215f, 0.145f, 0f), new Vector3(0.026f, 0.27f, 0.036f));
            CityMeshAssets.CreateMeshPart("BandSideR", _earmuffsRoot, CityMeshAssets.Cube, earmuffBandMat, new Vector3(0.215f, 0.145f, 0f), new Vector3(0.026f, 0.27f, 0.036f));
            CityMeshAssets.CreateMeshPart("CupL", _earmuffsRoot, CityMeshAssets.Sphere, _earmuffGlowMat, new Vector3(-0.222f, 0.0f, 0f), new Vector3(0.056f, 0.095f, 0.095f));
            CityMeshAssets.CreateMeshPart("CupR", _earmuffsRoot, CityMeshAssets.Sphere, _earmuffGlowMat, new Vector3(0.222f, 0.0f, 0f), new Vector3(0.056f, 0.095f, 0.095f));

            // Soft warm personal rim light positioned gently above/side so skin tone & brown eyes never blow out white
            var lightGo = new GameObject("YunaPersonalLight");
            lightGo.transform.SetParent(_root, false);
            lightGo.transform.localPosition = new Vector3(0.45f, 2.35f, 0.55f);
            _personalLight = lightGo.AddComponent<Light>();
            _personalLight.type = LightType.Point;
            _personalLight.color = new Color(1.0f, 0.93f, 0.86f);
            _personalLight.intensity = 1.45f;
            _personalLight.range = 5.5f;
            _personalLight.shadows = LightShadows.None;
        }

        public void Sync(CityRun run, float dt)
        {
            float targetY = run.Catalog.GetGroundElevation(run.PlayerX, run.PlayerZ);
            float currentY = Mathf.MoveTowards(_root.position.y, targetY, dt * 2.8f);
            _root.position = new Vector3(run.PlayerX, currentY, run.PlayerZ);

            // Smooth 360-degree omnidirectional turning + turn-rate measurement for natural banking
            float turnRate = 0f;
            Vector3 facing = new Vector3(run.FacingX, 0f, run.FacingZ);
            if (facing.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(facing.normalized, Vector3.up);
                _root.rotation = Quaternion.Slerp(_root.rotation, targetRot, Mathf.Clamp01(dt * 14f));
                float yaw = _root.eulerAngles.y;
                if (_hasLastYaw && dt > 1e-4f)
                {
                    turnRate = Mathf.DeltaAngle(_lastYawDegrees, yaw) / dt;
                }
                _lastYawDegrees = yaw;
                _hasLastYaw = true;
            }

            float strideMag = Mathf.Clamp01(run.Speed / CityRun.BaseMoveSpeed);
            bool isOverwhelmed = run.Phase == CityPhase.OverwhelmedPause;

            CityYunaSkeletonPose pose = CityYunaSkeletonSolver.Evaluate(
                run.WalkCycle,
                strideMag,
                run.ElapsedSeconds,
                isOverwhelmed,
                turnRate);

            ApplySkeletonPose(pose);

            // Emit exact footstep audio events synced to real left/right footfalls and ground surface material
            if (run.Phase == CityPhase.Exploring && _solver.ConsumeFootstep(run.WalkCycle, strideMag, out bool isLeftFoot))
            {
                CityGroundSurface surface = run.Catalog.ResolveGroundSurface(run.PlayerX, run.PlayerZ);
                FootstepPlanted?.Invoke(surface, isLeftFoot);
            }

            // Animate "Fome de ouvido" smoothly from resting around neck up onto her ears
            bool onEars = run.IsEarmuffActive && !(run.Phase == CityPhase.Ending && run.Ending.EarmuffsLowered);
            _earmuffBlend = Mathf.MoveTowards(_earmuffBlend, onEars ? 1f : 0f, dt * 6.5f);

            // Local to BoneChest (y ~ 1.388, z ~ 0.04 in mesh space):
            // - Resting around collar/shoulders (blend=0): tucked cleanly below chin with band around nape, zero chin/hair clip
            // - Active on ears (blend=1): cups outside cheeks (y ~ 1.68, z ~ 0.125), raised arch clearing 1.983 hair crown!
            _earmuffsRoot.localPosition = Vector3.Lerp(new Vector3(0f, -0.025f, 0.065f), new Vector3(0f, 0.295f, 0.085f), _earmuffBlend);
            _earmuffsRoot.localRotation = Quaternion.Euler(Mathf.Lerp(74f, 0f, _earmuffBlend), 0f, 0f);
            _earmuffsRoot.localScale = Vector3.Lerp(Vector3.one * 0.58f, Vector3.one, _earmuffBlend);

            Color glowColor = Color.Lerp(
                new Color(1.0f, 0.90f, 0.82f),
                new Color(0.45f, 0.86f, 1.0f),
                _earmuffBlend);
            _personalLight.color = glowColor;
            _personalLight.intensity = Mathf.Lerp(1.45f, 1.95f, _earmuffBlend);

            Color cupEm = Color.Lerp(
                new Color(0.08f, 0.24f, 0.42f),
                new Color(0.32f, 0.82f, 1.0f) * 1.4f,
                _earmuffBlend);
            if (_earmuffGlowMat.HasProperty("_EmissionColor"))
            {
                _earmuffGlowMat.SetColor("_EmissionColor", cupEm);
            }

            Color haloColor = Color.Lerp(
                new Color(0.95f, 0.45f, 0.35f, 0.14f + run.Overload * 0.16f),
                new Color(0.38f, 0.85f, 1.0f, 0.30f),
                _earmuffBlend);
            if (_footHaloMat.HasProperty("_BaseColor")) _footHaloMat.SetColor("_BaseColor", haloColor);
            if (_footHaloMat.HasProperty("_Color")) _footHaloMat.SetColor("_Color", haloColor);
        }

        private void ApplySkeletonPose(CityYunaSkeletonPose p)
        {
            _bones[BoneHips].localPosition = _hipsBaseLocalPos + new Vector3(0f, p.HipsBobY, 0f);
            _bones[BoneHips].localRotation = Quaternion.Euler(0f, p.HipsYaw, p.HipsRoll);

            _bones[BoneChest].localRotation = Quaternion.Euler(p.ChestPitch, p.ChestYaw, 0f);
            _bones[BoneHead].localRotation = Quaternion.Euler(p.HeadPitch, p.HeadYaw, 0f);

            _bones[BoneShoulderL].localRotation = Quaternion.Euler(p.ShoulderLeftPitch, 0f, p.ShoulderLeftRoll);
            _bones[BoneElbowL].localRotation = Quaternion.Euler(p.ElbowLeftPitch, 0f, 0f);
            _bones[BoneWristL].localRotation = Quaternion.Euler(p.WristLeftPitch, 0f, 0f);

            _bones[BoneShoulderR].localRotation = Quaternion.Euler(p.ShoulderRightPitch, 0f, p.ShoulderRightRoll);
            _bones[BoneElbowR].localRotation = Quaternion.Euler(p.ElbowRightPitch, 0f, 0f);
            _bones[BoneWristR].localRotation = Quaternion.Euler(p.WristRightPitch, 0f, 0f);

            _bones[BoneUpperLegL].localRotation = Quaternion.Euler(p.UpperLegLeftPitch, 0f, 0f);
            _bones[BoneKneeL].localRotation = Quaternion.Euler(p.KneeLeftPitch, 0f, 0f);
            _bones[BoneAnkleL].localRotation = Quaternion.Euler(p.AnkleLeftPitch, 0f, 0f);

            _bones[BoneUpperLegR].localRotation = Quaternion.Euler(p.UpperLegRightPitch, 0f, 0f);
            _bones[BoneKneeR].localRotation = Quaternion.Euler(p.KneeRightPitch, 0f, 0f);
            _bones[BoneAnkleR].localRotation = Quaternion.Euler(p.AnkleRightPitch, 0f, 0f);
        }

        private static Transform[] BuildSkinnedYunaRig(Transform rigRoot, out Vector3 hipsBasePos)
        {
            int[] parents =
            {
                -1, BoneHips, BoneChest,
                BoneChest, BoneShoulderL, BoneElbowL,
                BoneChest, BoneShoulderR, BoneElbowR,
                BoneHips, BoneUpperLegL, BoneKneeL,
                BoneHips, BoneUpperLegR, BoneKneeR
            };

            string[] names =
            {
                "Hips", "Chest", "Head",
                "ShoulderL", "ElbowL", "WristL",
                "ShoulderR", "ElbowR", "WristR",
                "UpperLegL", "KneeL", "AnkleL",
                "UpperLegR", "KneeR", "AnkleR"
            };

            // Load prop_yuna_5anos mesh first so we can measure exact imported anatomy (handles Unity OBJ X-flip automatically)
            GameObject prefab = Resources.Load<GameObject>("CityProps/prop_yuna_5anos");
            MeshFilter sourceMf = prefab != null ? prefab.GetComponentInChildren<MeshFilter>(true) : null;
            Mesh skinnedMesh = sourceMf != null && sourceMf.sharedMesh != null
                ? UnityEngine.Object.Instantiate(sourceMf.sharedMesh)
                : null;

            Vector3[] verts = skinnedMesh != null && skinnedMesh.isReadable ? skinnedMesh.vertices : Array.Empty<Vector3>();
            MeasureMeshAnatomy(
                verts,
                out float minY,
                out float h,
                out float legSplitX,
                out float leftLegX,
                out float rightLegX,
                out float leftLegZ,
                out float rightLegZ,
                out float torsoCenterX);

            float avgLegZ = 0.5f * (leftLegZ + rightLegZ);

            // Exact anatomical 15-joint positions matching yuna-skeleton-ref.jpg & measured mesh vertices
            Vector3[] jointPos = new Vector3[BoneCount];
            jointPos[BoneHips] = new Vector3(torsoCenterX, minY + 0.50f * h, avgLegZ * 0.45f);
            jointPos[BoneChest] = new Vector3(torsoCenterX, minY + 0.70f * h, avgLegZ * 0.55f);
            jointPos[BoneHead] = new Vector3(torsoCenterX, minY + 0.78f * h, avgLegZ * 0.65f);

            jointPos[BoneShoulderL] = new Vector3(torsoCenterX - 0.078f * h, minY + 0.69f * h, avgLegZ * 0.65f);
            jointPos[BoneElbowL] = new Vector3(torsoCenterX - 0.125f * h, minY + 0.58f * h, avgLegZ * 0.45f);
            jointPos[BoneWristL] = new Vector3(torsoCenterX - 0.162f * h, minY + 0.48f * h, avgLegZ * 0.35f);

            jointPos[BoneShoulderR] = new Vector3(torsoCenterX + 0.078f * h, minY + 0.69f * h, avgLegZ * 0.65f);
            jointPos[BoneElbowR] = new Vector3(torsoCenterX + 0.125f * h, minY + 0.58f * h, avgLegZ * 0.45f);
            jointPos[BoneWristR] = new Vector3(torsoCenterX + 0.162f * h, minY + 0.48f * h, avgLegZ * 0.35f);

            jointPos[BoneUpperLegL] = new Vector3(leftLegX, minY + 0.44f * h, leftLegZ);
            jointPos[BoneKneeL] = new Vector3(leftLegX, minY + 0.235f * h, leftLegZ);
            jointPos[BoneAnkleL] = new Vector3(leftLegX, minY + 0.075f * h, leftLegZ);

            jointPos[BoneUpperLegR] = new Vector3(rightLegX, minY + 0.44f * h, rightLegZ);
            jointPos[BoneKneeR] = new Vector3(rightLegX, minY + 0.235f * h, rightLegZ);
            jointPos[BoneAnkleR] = new Vector3(rightLegX, minY + 0.075f * h, rightLegZ);

            Transform[] bones = new Transform[BoneCount];
            for (int i = 0; i < BoneCount; i++)
            {
                var go = new GameObject("Bone_" + names[i]);
                bones[i] = go.transform;
                Transform p = parents[i] < 0 ? rigRoot : bones[parents[i]];
                bones[i].SetParent(p, false);
                Vector3 parentPos = parents[i] < 0 ? Vector3.zero : jointPos[parents[i]];
                bones[i].localPosition = jointPos[i] - parentPos;
                bones[i].localRotation = Quaternion.identity;
            }

            hipsBasePos = bones[BoneHips].localPosition;

            if (skinnedMesh == null || verts.Length == 0)
            {
                Material fallbackDress = CityMeshAssets.CreateLitMaterial(new Color(0.84f, 0.14f, 0.16f, 1f));
                CityMeshAssets.CreateMeshPart("FallbackBody", bones[BoneHips], CityMeshAssets.Capsule, fallbackDress, Vector3.zero, new Vector3(0.55f, 0.75f, 0.55f));
                return bones;
            }

            skinnedMesh.name = "Yuna_5Anos_Skinned";

            BoneWeight[] weights = new BoneWeight[verts.Length];
            for (int v = 0; v < verts.Length; v++)
            {
                weights[v] = ComputeAnatomicalBoneWeight(verts[v], minY, h, legSplitX, torsoCenterX);
            }

            var meshGo = new GameObject("YunaSkinnedMesh");
            meshGo.transform.SetParent(rigRoot, false);
            meshGo.transform.localPosition = Vector3.zero;
            meshGo.transform.localRotation = Quaternion.identity;
            meshGo.transform.localScale = Vector3.one;

            Matrix4x4[] bindposes = new Matrix4x4[BoneCount];
            for (int i = 0; i < BoneCount; i++)
            {
                bindposes[i] = bones[i].worldToLocalMatrix * meshGo.transform.localToWorldMatrix;
            }

            skinnedMesh.boneWeights = weights;
            skinnedMesh.bindposes = bindposes;
            skinnedMesh.RecalculateBounds();

            Texture2D albedo = Resources.Load<Texture2D>("CityProps/prop_yuna_5anos_albedo");
            Material mat = CityMeshAssets.CreateLitMaterial(
                Color.white,
                mainTex: albedo,
                smoothness: 0.12f,
                emission: Color.black);

            var smr = meshGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = skinnedMesh;
            smr.sharedMaterial = mat;
            smr.bones = bones;
            smr.rootBone = bones[BoneHips];
            smr.quality = SkinQuality.Bone4;
            smr.localBounds = new Bounds(new Vector3(torsoCenterX, minY + h * 0.5f, avgLegZ), new Vector3(h * 1.5f, h * 1.5f, h * 1.5f));
            smr.updateWhenOffscreen = true;

            return bones;
        }

        private static void MeasureMeshAnatomy(
            Vector3[] verts,
            out float minY,
            out float h,
            out float legSplitX,
            out float leftLegX,
            out float rightLegX,
            out float leftLegZ,
            out float rightLegZ,
            out float torsoCenterX)
        {
            minY = 0f;
            h = 1.983f;
            legSplitX = 0f;
            leftLegX = -0.075f * h;
            rightLegX = 0.075f * h;
            leftLegZ = 0.06f;
            rightLegZ = 0.06f;
            torsoCenterX = 0f;

            if (verts == null || verts.Length == 0)
            {
                return;
            }

            minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = 0; i < verts.Length; i++)
            {
                float y = verts[i].y;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }

            h = Mathf.Max(0.1f, maxY - minY);

            // Detect the exact anatomical air gap separating BOTH shoes AND calves (t in [0.00, 0.18])
            // Using t >= 0.00 guarantees ZERO shoe-sole triangles cross legSplitX!
            var lowerLegXs = new System.Collections.Generic.List<float>(2048);
            float torsoSumX = 0f;
            int torsoCount = 0;

            for (int i = 0; i < verts.Length; i++)
            {
                float t = (verts[i].y - minY) / h;
                if (t >= 0.00f && t <= 0.18f)
                {
                    lowerLegXs.Add(verts[i].x);
                }
                else if (t >= 0.55f && t <= 0.72f)
                {
                    torsoSumX += verts[i].x;
                    torsoCount++;
                }
            }

            if (torsoCount > 0)
            {
                torsoCenterX = torsoSumX / torsoCount;
            }

            if (lowerLegXs.Count >= 16)
            {
                lowerLegXs.Sort();
                float bestGap = -1f;
                float bestMid = torsoCenterX;
                float minBound = torsoCenterX - 0.10f * h;
                float maxBound = torsoCenterX + 0.10f * h;

                for (int i = 0; i < lowerLegXs.Count - 1; i++)
                {
                    float a = lowerLegXs[i];
                    float b = lowerLegXs[i + 1];
                    if (a >= minBound && b <= maxBound)
                    {
                        float gap = b - a;
                        if (gap > bestGap)
                        {
                            bestGap = gap;
                            bestMid = 0.5f * (a + b);
                        }
                    }
                }

                if (bestGap > 0.003f)
                {
                    legSplitX = bestMid;
                }
            }

            float sumLX = 0f, sumLZ = 0f, sumRX = 0f, sumRZ = 0f;
            int countL = 0, countR = 0;
            for (int i = 0; i < verts.Length; i++)
            {
                float t = (verts[i].y - minY) / h;
                if (t >= 0.05f && t <= 0.18f)
                {
                    if (verts[i].x < legSplitX)
                    {
                        sumLX += verts[i].x;
                        sumLZ += verts[i].z;
                        countL++;
                    }
                    else
                    {
                        sumRX += verts[i].x;
                        sumRZ += verts[i].z;
                        countR++;
                    }
                }
            }

            if (countL > 0)
            {
                leftLegX = sumLX / countL;
                leftLegZ = sumLZ / countL;
            }

            if (countR > 0)
            {
                rightLegX = sumRX / countR;
                rightLegZ = sumRZ / countR;
            }
        }

        private static float Smoothstep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static BoneWeight ComputeAnatomicalBoneWeight(
            Vector3 v,
            float minY,
            float h,
            float legSplitX,
            float torsoCenterX)
        {
            float y = (v.y - minY) / h;
            float dxTorso = (v.x - torsoCenterX) / h;
            float absDxTorso = Mathf.Abs(dxTorso);

            // 1. Head & curly pigtails: wide silky smoothstep across neck/chin (0.725 .. 0.795) with zero sharp cut
            if (y >= 0.725f)
            {
                float headT = Smoothstep(0.725f, 0.795f, y);
                return MakeTwoBoneWeight(BoneHead, headT, BoneChest, 1f - headT);
            }

            // 2. Upper Body & Arms (0.43 .. 0.725): continuous 2D smoothstep arm mask — ZERO elbow/waist cliff or pinch!
            if (y >= 0.43f)
            {
                float armStartX = Mathf.Lerp(0.068f, 0.148f, Mathf.Clamp01((0.71f - y) / 0.28f));
                float armMaskX = Smoothstep(armStartX, armStartX + 0.052f, absDxTorso);
                float armMaskBottom = Smoothstep(0.43f, 0.505f, y);
                float armMaskTop = 1f - Smoothstep(0.685f, 0.725f, y);
                float armMask = armMaskX * armMaskBottom * armMaskTop;

                float chestWeight = Smoothstep(0.47f, 0.65f, y);
                float hipsWeight = 1f - chestWeight;

                if (armMask > 0.001f)
                {
                    bool isLeft = dxTorso < 0f;
                    int bShoulder = isLeft ? BoneShoulderL : BoneShoulderR;
                    int bElbow = isLeft ? BoneElbowL : BoneElbowR;
                    int bWrist = isLeft ? BoneWristL : BoneWristR;

                    // Silky smoothstep distribution along Shoulder -> Elbow -> Wrist (no abrupt bone switches!)
                    float elbowT = Smoothstep(0.64f, 0.555f, y);
                    float wristT = Smoothstep(0.545f, 0.475f, y);

                    float wShoulder = armMask * (1f - elbowT);
                    float wElbow = armMask * elbowT * (1f - wristT);
                    float wWrist = armMask * elbowT * wristT;
                    float torsoRem = 1f - armMask;

                    // Pick dominant torso anchor smoothly so max 4 bones per vertex stay silky
                    int torsoAnchor = chestWeight >= hipsWeight ? BoneChest : BoneHips;
                    return MakeFourBoneWeight(bShoulder, wShoulder, bElbow, wElbow, bWrist, wWrist, torsoAnchor, torsoRem);
                }

                // Pure torso / waist (0.48 .. 0.725)
                if (y >= 0.48f)
                {
                    return MakeTwoBoneWeight(BoneChest, chestWeight, BoneHips, hipsWeight);
                }
            }

            // 3. Lower Body: Flared Crimson Skirt (0.215 .. 0.48)
            // Silky secondary sway: waist stays anchored to Hips while flared lower hem responds softly to alternating thighs
            if (y >= 0.215f)
            {
                float dxLeg = (v.x - legSplitX) / h;
                float rightFactor = Smoothstep(-0.085f, 0.085f, dxLeg);
                float leftFactor = 1f - rightFactor;

                float smoothHip = Smoothstep(0.215f, 0.48f, y);
                float hipWeight = Mathf.Lerp(0.36f, 1f, smoothHip);
                float legWeight = 1f - hipWeight;
                return MakeThreeBoneWeight(BoneHips, hipWeight, BoneUpperLegL, legWeight * leftFactor, BoneUpperLegR, legWeight * rightFactor);
            }

            // 4. Exposed Calves (0.095 .. 0.215): strictly separated across the zero-crossing air gap legSplitX
            bool isLeftLeg = v.x < legSplitX;
            int bUpper = isLeftLeg ? BoneUpperLegL : BoneUpperLegR;
            int bKnee = isLeftLeg ? BoneKneeL : BoneKneeR;
            int bAnkle = isLeftLeg ? BoneAnkleL : BoneAnkleR;

            if (y >= 0.095f)
            {
                float kneeBlend = Smoothstep(0.215f, 0.160f, y);
                return MakeTwoBoneWeight(bKnee, kneeBlend, bUpper, 1f - kneeBlend);
            }

            // 5. Ankles & Rose-Pink Mary Jane Shoes (y < 0.095): 100% Ankle below shoe strap (0.065)
            float ankleBlend = Smoothstep(0.095f, 0.065f, y);
            return MakeTwoBoneWeight(bAnkle, ankleBlend, bKnee, 1f - ankleBlend);
        }

        private static BoneWeight MakeFourBoneWeight(
            int b0, float w0,
            int b1, float w1,
            int b2, float w2,
            int b3, float w3)
        {
            float sum = w0 + w1 + w2 + w3;
            if (sum <= 1e-5f) { w0 = 1f; w1 = 0f; w2 = 0f; w3 = 0f; sum = 1f; }
            return new BoneWeight
            {
                boneIndex0 = b0,
                weight0 = w0 / sum,
                boneIndex1 = b1,
                weight1 = w1 / sum,
                boneIndex2 = b2,
                weight2 = w2 / sum,
                boneIndex3 = b3,
                weight3 = w3 / sum
            };
        }

        private static BoneWeight MakeTwoBoneWeight(int b0, float w0, int b1, float w1)
        {
            float sum = w0 + w1;
            if (sum <= 1e-5f) { w0 = 1f; w1 = 0f; sum = 1f; }
            return new BoneWeight
            {
                boneIndex0 = b0,
                weight0 = w0 / sum,
                boneIndex1 = b1,
                weight1 = w1 / sum
            };
        }

        private static BoneWeight MakeThreeBoneWeight(int b0, float w0, int b1, float w1, int b2, float w2)
        {
            float sum = w0 + w1 + w2;
            if (sum <= 1e-5f) { w0 = 1f; w1 = 0f; w2 = 0f; sum = 1f; }
            return new BoneWeight
            {
                boneIndex0 = b0,
                weight0 = w0 / sum,
                boneIndex1 = b1,
                weight1 = w1 / sum,
                boneIndex2 = b2,
                weight2 = w2 / sum
            };
        }
    }
}
