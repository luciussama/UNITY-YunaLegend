using System;
using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Shared 15-bone adult skeletal auto-rigger and pose applicator for prop_pedestrian_adult.obj.
    /// Reused by both roaming CityPedestrianView actors and CityStreetBlockersView CrowdCluster huddles
    /// so every adult pedestrian walks with real 180-degree alternating legs, knees, ankles, and counter-swinging arms.
    /// </summary>
    public static class CityAdultRigHelper
    {
        public const int BoneHips = 0;
        public const int BoneChest = 1;
        public const int BoneHead = 2;
        public const int BoneShoulderL = 3;
        public const int BoneElbowL = 4;
        public const int BoneWristL = 5;
        public const int BoneShoulderR = 6;
        public const int BoneElbowR = 7;
        public const int BoneWristR = 8;
        public const int BoneUpperLegL = 9;
        public const int BoneKneeL = 10;
        public const int BoneAnkleL = 11;
        public const int BoneUpperLegR = 12;
        public const int BoneKneeR = 13;
        public const int BoneAnkleR = 14;
        public const int BoneCount = 15;

        public sealed class SharedAdultRigTemplate
        {
            public Mesh SkinnedMesh;
            public Material AdultMaterial;
            public Material FallbackCoatMaterial;
            public Vector3[] JointPositions;
            public Bounds LocalBounds;
        }

        public sealed class AdultRigInstance
        {
            public Transform RigRoot;
            public Transform[] Bones;
            public Vector3 HipsBaseLocalPos;
            public Renderer SkinnedRenderer;

            /// <summary>Off-screen rigs keep their root transform but skip the skeletal solver and bone writes.</summary>
            public bool NeedsPoseUpdate => SkinnedRenderer == null || SkinnedRenderer.isVisible;
        }

        public static SharedAdultRigTemplate PrepareSharedTemplate()
        {
            GameObject prefab = Resources.Load<GameObject>("CityProps/prop_pedestrian_adult");
            MeshFilter sourceMf = prefab != null ? prefab.GetComponentInChildren<MeshFilter>(true) : null;
            Mesh skinnedMesh = sourceMf != null && sourceMf.sharedMesh != null
                ? UnityEngine.Object.Instantiate(sourceMf.sharedMesh)
                : null;

            Vector3[] verts = skinnedMesh != null && skinnedMesh.isReadable ? skinnedMesh.vertices : Array.Empty<Vector3>();
            MeasureAdultAnatomy(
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

            // Exact 15-bone adult proportions measured from prop_pedestrian_adult.obj
            var jointPos = new Vector3[BoneCount];
            jointPos[BoneHips] = new Vector3(torsoCenterX, minY + 0.50f * h, avgLegZ * 0.45f);
            jointPos[BoneChest] = new Vector3(torsoCenterX, minY + 0.72f * h, avgLegZ * 0.50f);
            jointPos[BoneHead] = new Vector3(torsoCenterX, minY + 0.82f * h, avgLegZ * 0.55f);

            jointPos[BoneShoulderL] = new Vector3(torsoCenterX - 0.105f * h, minY + 0.74f * h, avgLegZ * 0.45f);
            jointPos[BoneElbowL] = new Vector3(torsoCenterX - 0.135f * h, minY + 0.59f * h, avgLegZ * 0.35f);
            jointPos[BoneWristL] = new Vector3(torsoCenterX - 0.145f * h, minY + 0.46f * h, avgLegZ * 0.30f);

            jointPos[BoneShoulderR] = new Vector3(torsoCenterX + 0.105f * h, minY + 0.74f * h, avgLegZ * 0.45f);
            jointPos[BoneElbowR] = new Vector3(torsoCenterX + 0.135f * h, minY + 0.59f * h, avgLegZ * 0.35f);
            jointPos[BoneWristR] = new Vector3(torsoCenterX + 0.145f * h, minY + 0.46f * h, avgLegZ * 0.30f);

            jointPos[BoneUpperLegL] = new Vector3(leftLegX, minY + 0.46f * h, leftLegZ);
            jointPos[BoneKneeL] = new Vector3(leftLegX, minY + 0.25f * h, leftLegZ);
            jointPos[BoneAnkleL] = new Vector3(leftLegX, minY + 0.075f * h, leftLegZ);

            jointPos[BoneUpperLegR] = new Vector3(rightLegX, minY + 0.46f * h, rightLegZ);
            jointPos[BoneKneeR] = new Vector3(rightLegX, minY + 0.25f * h, rightLegZ);
            jointPos[BoneAnkleR] = new Vector3(rightLegX, minY + 0.075f * h, rightLegZ);

            var localBounds = new Bounds(
                new Vector3(torsoCenterX, minY + h * 0.5f, avgLegZ),
                new Vector3(h * 1.5f, h * 1.5f, h * 1.5f));

            Texture2D albedo = Resources.Load<Texture2D>("CityProps/prop_pedestrian_adult_albedo");
            Material adultMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.82f, 0.80f, 0.82f, 1f),
                mainTex: albedo,
                smoothness: 0.04f,
                emission: Color.black);
            Material fallbackCoatMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.11f, 0.13f, 0.20f, 1f),
                smoothness: 0.25f);

            if (skinnedMesh == null || verts.Length == 0)
            {
                skinnedMesh = null;
            }
            else
            {
                skinnedMesh.name = "Pedestrian_Adult_Skinned";

                var weights = new BoneWeight[verts.Length];
                for (int v = 0; v < verts.Length; v++)
                {
                    weights[v] = ComputeAdultBoneWeight(verts[v], minY, h, legSplitX, torsoCenterX);
                }

                var bindposes = new Matrix4x4[BoneCount];
                for (int i = 0; i < BoneCount; i++)
                {
                    // All bones start at jointPos[i] with identity rotation in rigRoot local space
                    bindposes[i] = Matrix4x4.TRS(-jointPos[i], Quaternion.identity, Vector3.one);
                }

                skinnedMesh.boneWeights = weights;
                skinnedMesh.bindposes = bindposes;
                skinnedMesh.RecalculateBounds();
            }

            return new SharedAdultRigTemplate
            {
                SkinnedMesh = skinnedMesh,
                AdultMaterial = adultMat,
                FallbackCoatMaterial = fallbackCoatMat,
                JointPositions = jointPos,
                LocalBounds = localBounds
            };
        }

        public static AdultRigInstance BuildAdultRig(
            Transform parent,
            SharedAdultRigTemplate template,
            float rigScale = 1.08f)
        {
            // Strictly forward (+Z): prop_pedestrian_adult.obj toes & hat brim already face +Z (NO 180-deg flip!)
            // Ground-hugging local Y = 0.004f keeps adult soles planted solidly on cobblestones (never airborne!)
            var rigRoot = new GameObject("PedestrianSkeletonRig").transform;
            rigRoot.SetParent(parent, false);
            rigRoot.localPosition = new Vector3(0f, 0.004f, 0f);
            rigRoot.localRotation = Quaternion.identity;
            rigRoot.localScale = Vector3.one * rigScale;

            Transform[] bones = BuildBoneHierarchy(rigRoot, template.JointPositions, out Vector3 hipsBasePos);

            Renderer skinnedRenderer = null;
            if (template.SkinnedMesh != null)
            {
                var meshGo = new GameObject("PedestrianSkinnedMesh");
                meshGo.transform.SetParent(rigRoot, false);
                meshGo.transform.localPosition = Vector3.zero;
                meshGo.transform.localRotation = Quaternion.identity;
                meshGo.transform.localScale = Vector3.one;

                var smr = meshGo.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = template.SkinnedMesh;
                smr.sharedMaterial = template.AdultMaterial;
                smr.bones = bones;
                smr.rootBone = bones[BoneHips];
                // The approved weights use all four slots; truncating to Bone2 can produce zero-sum vertices.
                // Stationary queues bake this once; moving rigs retain off-screen culling.
                smr.quality = SkinQuality.Bone4;
                Bounds padded = template.LocalBounds;
                padded.Expand(0.6f);
                smr.localBounds = padded;
                smr.updateWhenOffscreen = false;
                skinnedRenderer = smr;
            }
            else
            {
                CityMeshAssets.CreateMeshPart(
                    "FallbackBody",
                    bones[BoneHips],
                    CityMeshAssets.Capsule,
                    template.FallbackCoatMaterial,
                    Vector3.zero,
                    new Vector3(0.55f, 1.0f, 0.55f));
            }

            return new AdultRigInstance
            {
                RigRoot = rigRoot,
                Bones = bones,
                HipsBaseLocalPos = hipsBasePos,
                SkinnedRenderer = skinnedRenderer
            };
        }

        public static void ApplySkeletonPose(
            Transform[] bones,
            Vector3 hipsBaseLocalPos,
            CityYunaSkeletonPose p,
            float walkCycle,
            float stride,
            float extraHeadYawDegrees = 0f,
            float extraHeadPitchDegrees = 0f)
        {
            // Grounded adult double-support pelvis vertical arc: gently dips on full contact (|sin|=1) so BOTH shoes
            // stay grounded on the cobblestones, and rises smoothly on mid-stance passing (never airborne running!)
            float contactDip = -Mathf.Abs(Mathf.Sin(walkCycle)) * 0.032f * stride;
            float groundedBobY = p.HipsBobY * 0.45f + contactDip;
            bones[BoneHips].localPosition = hipsBaseLocalPos + new Vector3(p.HipsShiftX * 0.85f, groundedBobY, 0f);
            bones[BoneHips].localRotation = Quaternion.Euler(0f, p.HipsYaw * 0.78f, p.HipsRoll * 0.75f);

            float chestScaleX = 1f + (p.ChestBreathScale - 1f) * 0.65f;
            float chestScaleYZ = p.ChestBreathScale;
            bones[BoneChest].localRotation = Quaternion.Euler(p.ChestPitch * 0.85f, p.ChestYaw * 0.85f, p.ChestRoll * 0.75f);
            bones[BoneChest].localScale = new Vector3(chestScaleX, chestScaleYZ, chestScaleYZ);

            // Clear head-first turn anticipation (25-35 deg lead on turns, 0 deg straight gaze while walking straight)
            // + inverse breathing scale compensation so adult head & fedora hat stay 100% undistorted
            float adultHeadYaw = Mathf.Clamp(p.HeadYaw * 1.38f + extraHeadYawDegrees, -38f, 38f);
            float adultHeadPitch = p.HeadPitch * 0.85f + extraHeadPitchDegrees;
            bones[BoneHead].localRotation = Quaternion.Euler(adultHeadPitch, adultHeadYaw, p.HeadRoll);
            bones[BoneHead].localScale = new Vector3(1f / chestScaleX, 1f / chestScaleYZ, 1f / chestScaleYZ);

            // Dignified adult coat-arm counter-swing (prevents stretching welded coat-pocket triangles while clearly alternating!)
            bones[BoneShoulderL].localRotation = Quaternion.Euler(p.ShoulderLeftPitch * 0.56f, 0f, p.ShoulderLeftRoll * 0.70f);
            bones[BoneElbowL].localRotation = Quaternion.Euler(p.ElbowLeftPitch * 0.48f, 0f, 0f);
            bones[BoneWristL].localRotation = Quaternion.Euler(p.WristLeftPitch * 0.45f, 0f, 0f);

            bones[BoneShoulderR].localRotation = Quaternion.Euler(p.ShoulderRightPitch * 0.56f, 0f, p.ShoulderRightRoll * 0.70f);
            bones[BoneElbowR].localRotation = Quaternion.Euler(p.ElbowRightPitch * 0.48f, 0f, 0f);
            bones[BoneWristR].localRotation = Quaternion.Euler(p.WristRightPitch * 0.45f, 0f, 0f);

            // Grounded adult leg proportions (~+-23 deg thigh, ~39 deg smooth passing knee bend — never airborne 90-deg sprint!)
            bones[BoneUpperLegL].localRotation = Quaternion.Euler(p.UpperLegLeftPitch * 0.68f, p.UpperLegLeftYaw * 0.80f, p.UpperLegLeftRoll * 0.75f);
            bones[BoneKneeL].localRotation = Quaternion.Euler(p.KneeLeftPitch * 0.72f, 0f, 0f);
            bones[BoneAnkleL].localRotation = Quaternion.Euler(p.AnkleLeftPitch * 0.75f, p.AnkleLeftYaw * 0.80f, 0f);

            bones[BoneUpperLegR].localRotation = Quaternion.Euler(p.UpperLegRightPitch * 0.68f, p.UpperLegRightYaw * 0.80f, p.UpperLegRightRoll * 0.75f);
            bones[BoneKneeR].localRotation = Quaternion.Euler(p.KneeRightPitch * 0.72f, 0f, 0f);
            bones[BoneAnkleR].localRotation = Quaternion.Euler(p.AnkleRightPitch * 0.75f, p.AnkleRightYaw * 0.80f, 0f);
        }

        private static Transform[] BuildBoneHierarchy(Transform rigRoot, Vector3[] jointPos, out Vector3 hipsBasePos)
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

            var bones = new Transform[BoneCount];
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
            return bones;
        }

        private static void MeasureAdultAnatomy(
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
            h = 1.988f;
            legSplitX = 0f;
            leftLegX = -0.065f * h;
            rightLegX = 0.065f * h;
            leftLegZ = 0f;
            rightLegZ = 0f;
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

            // Detect exact air gap separating both shoes & calves (t in [0.00, 0.22]) -> 0 crossing faces!
            var lowerLegXs = new List<float>(2048);
            float torsoSumX = 0f;
            int torsoCount = 0;

            for (int i = 0; i < verts.Length; i++)
            {
                float t = (verts[i].y - minY) / h;
                if (t >= 0.00f && t <= 0.22f)
                {
                    lowerLegXs.Add(verts[i].x);
                }
                else if (t >= 0.58f && t <= 0.76f)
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
                if (t >= 0.05f && t <= 0.20f)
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

        private static BoneWeight ComputeAdultBoneWeight(
            Vector3 v,
            float minY,
            float h,
            float legSplitX,
            float torsoCenterX)
        {
            float y = (v.y - minY) / h;
            float dxTorso = (v.x - torsoCenterX) / h;
            float absDxTorso = Mathf.Abs(dxTorso);

            // 1. Head & Fedora Hat (0.785 .. 1.00): silky smoothstep across neck
            if (y >= 0.785f)
            {
                float headT = Smoothstep(0.785f, 0.840f, y);
                return MakeTwoBoneWeight(BoneHead, headT, BoneChest, 1f - headT);
            }

            // 2. Upper Body & Arms (0.38 .. 0.785): silky wide smoothstep across welded coat-sleeve seam (zero torn triangles!)
            if (y >= 0.38f)
            {
                float armStartX = Mathf.Lerp(0.088f, 0.118f, Mathf.Clamp01((0.75f - y) / 0.34f));
                float armMaskX = Smoothstep(armStartX, armStartX + 0.056f, absDxTorso);
                float armMaskBottom = Smoothstep(0.38f, 0.435f, y);
                float armMaskTop = 1f - Smoothstep(0.745f, 0.785f, y);
                float armMask = armMaskX * armMaskBottom * armMaskTop;

                float chestWeight = Smoothstep(0.48f, 0.68f, y);
                float hipsWeight = 1f - chestWeight;

                if (armMask > 0.001f)
                {
                    bool isLeft = dxTorso < 0f;
                    int bShoulder = isLeft ? BoneShoulderL : BoneShoulderR;
                    int bElbow = isLeft ? BoneElbowL : BoneElbowR;
                    int bWrist = isLeft ? BoneWristL : BoneWristR;

                    float elbowT = Smoothstep(0.64f, 0.56f, y);
                    float wristT = Smoothstep(0.54f, 0.46f, y);

                    float wShoulder = armMask * (1f - elbowT);
                    float wElbow = armMask * elbowT * (1f - wristT);
                    float wWrist = armMask * elbowT * wristT;
                    float torsoRem = 1f - armMask;

                    int torsoAnchor = chestWeight >= hipsWeight ? BoneChest : BoneHips;
                    return MakeFourBoneWeight(bShoulder, wShoulder, bElbow, wElbow, bWrist, wWrist, torsoAnchor, torsoRem);
                }

                if (y >= 0.48f)
                {
                    return MakeTwoBoneWeight(BoneChest, chestWeight, BoneHips, hipsWeight);
                }
            }

            // 3. Long Trench Coat & Thighs (0.215 .. 0.48): smooth hip-anchored coat hem swaying with alternating thighs
            if (y >= 0.215f)
            {
                float dxLeg = (v.x - legSplitX) / h;
                float rightFactor = Smoothstep(-0.070f, 0.070f, dxLeg);
                float leftFactor = 1f - rightFactor;

                float smoothHip = Smoothstep(0.215f, 0.48f, y);
                float hipWeight = Mathf.Lerp(0.35f, 1f, smoothHip);
                float legWeight = 1f - hipWeight;
                return MakeThreeBoneWeight(BoneHips, hipWeight, BoneUpperLegL, legWeight * leftFactor, BoneUpperLegR, legWeight * rightFactor);
            }

            // 4. Exposed Calves (0.095 .. 0.215): strictly separated across zero-crossing air gap legSplitX
            bool isLeftLeg = v.x < legSplitX;
            int bUpper = isLeftLeg ? BoneUpperLegL : BoneUpperLegR;
            int bKnee = isLeftLeg ? BoneKneeL : BoneKneeR;
            int bAnkle = isLeftLeg ? BoneAnkleL : BoneAnkleR;

            if (y >= 0.095f)
            {
                float kneeBlend = Smoothstep(0.215f, 0.155f, y);
                return MakeTwoBoneWeight(bKnee, kneeBlend, bUpper, 1f - kneeBlend);
            }

            // 5. Ankles & Shoes (y < 0.095)
            float ankleBlend = Smoothstep(0.095f, 0.060f, y);
            return MakeTwoBoneWeight(bAnkle, ankleBlend, bKnee, 1f - ankleBlend);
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
    }
}
