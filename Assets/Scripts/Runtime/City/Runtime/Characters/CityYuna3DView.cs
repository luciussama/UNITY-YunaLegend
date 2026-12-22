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
        // The source model (prop_yuna_5anos) was sculpted with the face turned
        // ~27 degrees off the body's forward axis — measured on the imported mesh
        // (see CityYunaModelFaceTests, which re-measures the asset and fails if
        // this constant stops matching). This compensation is applied at the head
        // bone so solver-zero means the face truly looks forward. It is the root
        // cause of the recurring "torcicolo": every earlier fix tuned the head
        // math while the turn lived in the asset itself. If the model is ever
        // replaced, update this constant to the newly measured value.
        public const float ModelFaceYawCompensationDegrees = -26.6f;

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
        private readonly CityYunaSkeletonSolver _solver = new CityYunaSkeletonSolver();

        private float _earmuffBlend;
        private float _currentYawDegrees;
        private float _yawVelocity;
        private float _smoothedTurnRate;
        private float _smoothedHeadingDelta;
        private float _smoothedStride;
        private float _pivotWalkOffset;
        private bool _hasLastYaw;

        public Transform Root => _root;
        public event Action<CityGroundSurface, bool> FootstepPlanted;

        public CityYuna3DView(Transform parent)
        {
            _root = new GameObject("Yuna_5Anos_3D").transform;
            _root.SetParent(parent, false);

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

            // Smooth 9-segment elliptical headband arch hugging ~0.025m above hair crown (rx=0.222, ry=0.325) + soft earcups
            const int arcSegments = 9;
            const float arcRx = 0.222f;
            const float arcRy = 0.325f;
            const float arcZOffset = -0.012f;
            for (int i = 0; i < arcSegments; i++)
            {
                float t = (float)i / (arcSegments - 1);
                float deg = Mathf.Lerp(-76f, 76f, t);
                float rad = deg * Mathf.Deg2Rad;
                float px = Mathf.Sin(rad) * arcRx;
                float py = Mathf.Cos(rad) * arcRy;
                // Tangent vector along ellipse (d/d_rad): dx = cos(rad)*rx, dy = -sin(rad)*ry
                float tangentDeg = Mathf.Atan2(-Mathf.Sin(rad) * arcRy, Mathf.Cos(rad) * arcRx) * Mathf.Rad2Deg;
                CityMeshAssets.CreateMeshPart(
                    "BandArc_" + i,
                    _earmuffsRoot,
                    CityMeshAssets.Cube,
                    earmuffBandMat,
                    new Vector3(px, py, arcZOffset),
                    new Vector3(0.095f, 0.022f, 0.032f),
                    Quaternion.Euler(0f, 0f, tangentDeg));
            }
            CityMeshAssets.CreateMeshPart("CupL", _earmuffsRoot, CityMeshAssets.Sphere, _earmuffGlowMat, new Vector3(-0.222f, 0.0f, 0f), new Vector3(0.056f, 0.095f, 0.095f));
            CityMeshAssets.CreateMeshPart("CupR", _earmuffsRoot, CityMeshAssets.Sphere, _earmuffGlowMat, new Vector3(0.222f, 0.0f, 0f), new Vector3(0.056f, 0.095f, 0.095f));
        }

        public void Sync(CityRun run, float dt)
        {
            float targetY = run.Catalog.GetGroundElevation(run.PlayerX, run.PlayerZ);
            float currentY = Mathf.MoveTowards(_root.position.y, targetY, dt * 2.8f);
            _root.position = new Vector3(run.PlayerX, currentY, run.PlayerZ);

            // Smooth organic turning (no tank-like snap) + heading anticipation for head -> chest -> hips -> feet
            float turnHeadingDelta = 0f;
            Vector3 facing = new Vector3(run.FacingX, 0f, run.FacingZ);
            if (facing.sqrMagnitude > 0.001f)
            {
                float targetYaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
                if (!_hasLastYaw)
                {
                    _currentYawDegrees = targetYaw;
                    _yawVelocity = 0f;
                    _hasLastYaw = true;
                }
                else
                {
                    float prevYaw = _currentYawDegrees;
                    // Body turns organically (0.22s, 300 deg/s) so head leads FIRST -> chest -> hips -> pivot steps
                    _currentYawDegrees = Mathf.SmoothDampAngle(_currentYawDegrees, targetYaw, ref _yawVelocity, 0.22f, 300f, dt);
                    float rawTurnRate = dt > 1e-4f ? Mathf.DeltaAngle(prevYaw, _currentYawDegrees) / dt : 0f;
                    _smoothedTurnRate = Mathf.Lerp(_smoothedTurnRate, rawTurnRate, Mathf.Clamp01(dt * 12f));
                    float rawDelta = Mathf.DeltaAngle(_currentYawDegrees, targetYaw);
                    _smoothedHeadingDelta = Mathf.Lerp(_smoothedHeadingDelta, rawDelta, Mathf.Clamp01(dt * 18f));
                    turnHeadingDelta = _smoothedHeadingDelta;
                }

                _root.rotation = Quaternion.Euler(0f, _currentYawDegrees, 0f);
            }
            else
            {
                _smoothedTurnRate = Mathf.Lerp(_smoothedTurnRate, 0f, Mathf.Clamp01(dt * 10f));
                _smoothedHeadingDelta = Mathf.Lerp(_smoothedHeadingDelta, 0f, Mathf.Clamp01(dt * 12f));
                turnHeadingDelta = _smoothedHeadingDelta;
            }

            float rawStride = Mathf.Clamp01(run.Speed / CityRun.BaseMoveSpeed);
            _smoothedStride = Mathf.MoveTowards(_smoothedStride, rawStride, dt * (rawStride > _smoothedStride ? 7.5f : 5.5f));

            // Advance a subtle pivot-step cycle when turning sharply from slow/idle so feet step into the turn instead of sliding
            if (rawStride < 0.25f && Mathf.Abs(_smoothedTurnRate) > 15f)
            {
                _pivotWalkOffset += dt * Mathf.Abs(_smoothedTurnRate) * 0.045f;
            }

            float effectiveWalkCycle = run.WalkCycle + _pivotWalkOffset;
            bool isOverwhelmed = run.Phase == CityPhase.OverwhelmedPause;
            CitySensoryFrame sensory = CitySensoryEvaluator.Evaluate(run);

            CityYunaSkeletonPose pose = CityYunaSkeletonSolver.Evaluate(
                effectiveWalkCycle,
                _smoothedStride,
                run.ElapsedSeconds,
                isOverwhelmed,
                _smoothedTurnRate,
                turnHeadingDelta,
                sensory.YunaTension);

            ApplySkeletonPose(pose);

            // Emit exact footstep audio events synced to real left/right footfalls and ground surface material
            if (run.Phase == CityPhase.Exploring && _solver.ConsumeFootstep(effectiveWalkCycle, _smoothedStride, out bool isLeftFoot))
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

            Color cupEm = Color.Lerp(
                new Color(0.08f, 0.24f, 0.42f),
                new Color(0.32f, 0.82f, 1.0f) * 1.4f,
                _earmuffBlend);
            if (_earmuffGlowMat.HasProperty("_EmissionColor"))
            {
                _earmuffGlowMat.SetColor("_EmissionColor", cupEm);
            }
        }

        private void ApplySkeletonPose(CityYunaSkeletonPose p)
        {
            _bones[BoneHips].localPosition = _hipsBaseLocalPos + new Vector3(p.HipsShiftX, p.HipsBobY, 0f);
            _bones[BoneHips].localRotation = Quaternion.Euler(0f, p.HipsYaw, p.HipsRoll);

            float chestScaleX = 1f + (p.ChestBreathScale - 1f) * 0.65f;
            float chestScaleYZ = p.ChestBreathScale;
            _bones[BoneChest].localRotation = Quaternion.Euler(p.ChestPitch, p.ChestYaw, p.ChestRoll);
            _bones[BoneChest].localScale = new Vector3(chestScaleX, chestScaleYZ, chestScaleYZ);

            // Compensate chest breathing scale on the head so face, eyes, and pigtails stay 100% undistorted.
            // ModelFaceYawCompensationDegrees cancels the source model's built-in face
            // turn (see the constant's note) so solver-zero means truly looking forward.
            _bones[BoneHead].localRotation = Quaternion.Euler(p.HeadPitch, p.HeadYaw + ModelFaceYawCompensationDegrees, p.HeadRoll);
            _bones[BoneHead].localScale = new Vector3(1f / chestScaleX, 1f / chestScaleYZ, 1f / chestScaleYZ);

            _bones[BoneShoulderL].localRotation = Quaternion.Euler(p.ShoulderLeftPitch, 0f, p.ShoulderLeftRoll);
            _bones[BoneElbowL].localRotation = Quaternion.Euler(p.ElbowLeftPitch, 0f, 0f);
            _bones[BoneWristL].localRotation = Quaternion.Euler(p.WristLeftPitch, 0f, 0f);

            _bones[BoneShoulderR].localRotation = Quaternion.Euler(p.ShoulderRightPitch, 0f, p.ShoulderRightRoll);
            _bones[BoneElbowR].localRotation = Quaternion.Euler(p.ElbowRightPitch, 0f, 0f);
            _bones[BoneWristR].localRotation = Quaternion.Euler(p.WristRightPitch, 0f, 0f);

            _bones[BoneUpperLegL].localRotation = Quaternion.Euler(p.UpperLegLeftPitch, p.UpperLegLeftYaw, p.UpperLegLeftRoll);
            _bones[BoneKneeL].localRotation = Quaternion.Euler(p.KneeLeftPitch, 0f, 0f);
            _bones[BoneAnkleL].localRotation = Quaternion.Euler(p.AnkleLeftPitch, p.AnkleLeftYaw, 0f);

            _bones[BoneUpperLegR].localRotation = Quaternion.Euler(p.UpperLegRightPitch, p.UpperLegRightYaw, p.UpperLegRightRoll);
            _bones[BoneKneeR].localRotation = Quaternion.Euler(p.KneeRightPitch, 0f, 0f);
            _bones[BoneAnkleR].localRotation = Quaternion.Euler(p.AnkleRightPitch, p.AnkleRightYaw, 0f);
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
                new Color(0.84f, 0.80f, 0.78f, 1f),
                mainTex: albedo,
                smoothness: 0.05f,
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

            // 2. Upper Body & Arms (0.39 .. 0.725): full armMask=1.0 all the way down through elbow & hand (y >= 0.43) so hand never pins to hips!
            if (y >= 0.39f)
            {
                float armStartX = Mathf.Lerp(0.062f, 0.145f, Mathf.Clamp01((0.70f - y) / 0.28f));
                float armMaskX = Smoothstep(armStartX, armStartX + 0.022f, absDxTorso);
                float armMaskBottom = Smoothstep(0.39f, 0.435f, y);
                float armMaskTop = 1f - Smoothstep(0.685f, 0.725f, y);
                // Keep rear skirt flare (z < -0.05*h below waist) strictly out of forearm/hand weights
                float armMaskZ = Mathf.Lerp(Smoothstep(-0.05f * h, 0.02f * h, v.z), 1f, Smoothstep(0.50f, 0.57f, y));
                float armMask = armMaskX * armMaskBottom * armMaskTop * armMaskZ;

                float chestWeight = Smoothstep(0.47f, 0.65f, y);
                float hipsWeight = 1f - chestWeight;

                if (armMask > 0.001f)
                {
                    bool isLeft = dxTorso < 0f;
                    int bShoulder = isLeft ? BoneShoulderL : BoneShoulderR;
                    int bElbow = isLeft ? BoneElbowL : BoneElbowR;
                    int bWrist = isLeft ? BoneWristL : BoneWristR;

                    // Silky smoothstep distribution along Shoulder -> Elbow -> Wrist (no abrupt bone switches or Z-kink!)
                    float elbowT = Smoothstep(0.62f, 0.55f, y);
                    float wristT = Smoothstep(0.53f, 0.46f, y);

                    float wShoulder = armMask * (1f - elbowT);
                    float wElbow = armMask * elbowT * (1f - wristT);
                    float wWrist = armMask * elbowT * wristT;
                    float torsoRem = 1f - armMask;

                    int torsoAnchor = chestWeight >= hipsWeight ? BoneChest : BoneHips;
                    return MakeFourBoneWeight(bShoulder, wShoulder, bElbow, wElbow, bWrist, wWrist, torsoAnchor, torsoRem);
                }

                // Pure torso / waist (0.48 .. 0.725)
                if (y >= 0.48f)
                {
                    return MakeTwoBoneWeight(BoneChest, chestWeight, BoneHips, hipsWeight);
                }
            }

            // 3. Lower Body: Flared Crimson Skirt (0.195 .. 0.48)
            // Silky secondary sway: waist stays anchored to Hips while flared lower hem responds softly to alternating thighs
            if (y >= 0.195f)
            {
                float dxLeg = (v.x - legSplitX) / h;
                float rightFactor = Smoothstep(-0.085f, 0.085f, dxLeg);
                float leftFactor = 1f - rightFactor;

                float smoothHip = Smoothstep(0.195f, 0.48f, y);
                float hipWeight = Mathf.Lerp(0.38f, 1f, smoothHip);
                float legWeight = 1f - hipWeight;
                return MakeThreeBoneWeight(BoneHips, hipWeight, BoneUpperLegL, legWeight * leftFactor, BoneUpperLegR, legWeight * rightFactor);
            }

            // 4. Exposed Calves (0.095 .. 0.195): strictly separated across the zero-crossing air gap legSplitX
            bool isLeftLeg = v.x < legSplitX;
            int bUpper = isLeftLeg ? BoneUpperLegL : BoneUpperLegR;
            int bKnee = isLeftLeg ? BoneKneeL : BoneKneeR;
            int bAnkle = isLeftLeg ? BoneAnkleL : BoneAnkleR;

            if (y >= 0.095f)
            {
                float kneeBlend = Smoothstep(0.195f, 0.145f, y);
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
