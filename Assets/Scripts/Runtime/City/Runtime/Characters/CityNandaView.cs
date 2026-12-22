using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders the real 3D cerulean-blue fairy Nanda imported from ToyRoom (nanda_extracted.obj + T_Nanda_Albedo.png)
    /// with her 8-bone skinned rig (fluttering wings, torso lean, head tracking Yuna, gentle floating arms & legs)
    /// and a soft, intimate cerulean fairy light accompanying Yuna through the nocturnal city.
    /// </summary>
    public sealed class CityNandaView
    {
        private readonly Transform _root;
        private readonly Transform _visualRoot;
        private readonly Light _auraLight;

        private readonly Transform _boneTorso;
        private readonly Transform _boneHead;
        private readonly Transform _boneWingL;
        private readonly Transform _boneWingR;
        private readonly Transform _boneArmL;
        private readonly Transform _boneArmR;
        private readonly Transform _boneLegL;
        private readonly Transform _boneLegR;

        private Vector3 _velocity;
        private float _wingPhase;
        private float _limbPhase;

        public CityNandaView(Transform parent, CityMazeCatalog catalog)
        {
            _root = new GameObject("Nanda_BlueFairy").transform;
            _root.SetParent(parent, false);
            _root.position = new Vector3(catalog.StartX + 1.1f, 1.85f, catalog.StartZ + 0.9f);

            _visualRoot = new GameObject("Nanda_FairyBody").transform;
            _visualRoot.SetParent(_root, false);

            if (TryBuildToyRoomNandaRig(
                    _visualRoot,
                    out _boneTorso,
                    out _boneHead,
                    out _boneWingL,
                    out _boneWingR,
                    out _boneArmL,
                    out _boneArmR,
                    out _boneLegL,
                    out _boneLegR))
            {
                _visualRoot.localScale = Vector3.one * 0.68f;
            }
            else
            {
                // Minimal fallback only if Resources mesh is unavailable
                Material fallbackMat = CityMeshAssets.CreateLitMaterial(
                    new Color(0.55f, 0.88f, 1.0f, 1f),
                    smoothness: 0.4f,
                    emission: new Color(0.18f, 0.56f, 0.82f, 1f));
                CityMeshAssets.CreateMeshPart("FallbackBody", _visualRoot, CityMeshAssets.Sphere, fallbackMat, Vector3.zero, Vector3.one * 0.28f, castShadows: false);
            }

            // Soft, intimate cerulean fairy light casting gentle dynamic shadows as she flutters around Yuna
            var lightGo = new GameObject("NandaBlueLight");
            lightGo.transform.SetParent(_root, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            _auraLight = lightGo.AddComponent<Light>();
            _auraLight.type = LightType.Point;
            _auraLight.color = new Color(0.36f, 0.86f, 1.0f);
            // Restored on 2026-12-22 to the pre-Phase-08 values: commit b3aa3fb had
            // cut the fairy light to 1.65 / 4.2 m, which read in playtest as "the
            // fairy's light stopped working" — Yuna stood in the dark at night.
            // Jardim16 (Sérgio, 2026-12-22): with the aesthetic pilot the phase
            // read TOO dark; he asked for the fairy light to carry more of the
            // scene — but diffuse, like an LED behind a diffuser: wider radius,
            // moderate intensity, no spotlight cone, no glare. Point light,
            // range 9 -> 14 m, intensity up modestly.
            _auraLight.intensity = 8.5f;
            _auraLight.range = 14.0f;
            _auraLight.shadows = LightShadows.None;
        }

        public void Sync(CityRun run, float dt)
        {
            float groundY = run.Catalog.GetGroundElevation(run.PlayerX, run.PlayerZ);
            Vector3 yunaFocus = new Vector3(run.PlayerX, groundY + 1.25f, run.PlayerZ);

            Vector3 targetPos;
            if (run.Phase == CityPhase.Ending || run.Phase == CityPhase.Complete)
            {
                float plazaY = run.Catalog.GetGroundElevation(run.Catalog.NandaPlazaX, run.Catalog.NandaPlazaZ);
                targetPos = new Vector3(
                    run.Catalog.NandaPlazaX,
                    plazaY + 1.55f + Mathf.Sin(run.ElapsedSeconds * 2.4f) * 0.14f,
                    run.Catalog.NandaPlazaZ);
            }
            else if (run.IsEarmuffActive)
            {
                // Lead gently ahead along the mapped path when "Fome de ouvido" clears the way
                CityWaypoint wp = run.Catalog.GoldenPath[run.GuidanceWaypointIndex];
                Vector3 toWp = new Vector3(wp.X - run.PlayerX, 0f, wp.Z - run.PlayerZ);
                if (toWp.magnitude > 2.8f)
                {
                    toWp = toWp.normalized * 2.8f;
                }

                targetPos = new Vector3(
                    run.PlayerX + toWp.x,
                    groundY + 1.75f + Mathf.Sin(run.ElapsedSeconds * 3.1f) * 0.16f,
                    run.PlayerZ + toWp.z);
            }
            else
            {
                // Accompany Yuna closely just beside and slightly above her shoulder
                targetPos = new Vector3(
                    run.PlayerX + 1.15f,
                    groundY + 1.78f + Mathf.Sin(run.ElapsedSeconds * 2.6f) * 0.14f,
                    run.PlayerZ + 0.95f);
            }

            if (dt > 0f)
            {
                _root.position = Vector3.SmoothDamp(_root.position, targetPos, ref _velocity, 0.26f, 12f, dt);
            }
            else
            {
                _root.position = targetPos;
            }

            float speedNormalized = Mathf.Clamp01(_velocity.magnitude / 2.6f);

            // Smoothly face flight direction when moving fast, or face Yuna warmly when hovering beside her
            Vector3 faceDir = speedNormalized > 0.35f
                ? new Vector3(_velocity.x, 0f, _velocity.z)
                : new Vector3(yunaFocus.x - _root.position.x, 0f, yunaFocus.z - _root.position.z);
            if (faceDir.sqrMagnitude > 0.002f)
            {
                Quaternion targetRot = Quaternion.LookRotation(faceDir.normalized, Vector3.up);
                _root.rotation = Quaternion.Slerp(_root.rotation, targetRot, Mathf.Clamp01(dt * 6.5f));
            }

            AnimateToyRoomFairy(speedNormalized, yunaFocus, run.IsEarmuffActive, dt);

            // Diffuse fairy glow (jardim16 values: wider, gentler targets)
            float targetIntensity = run.IsEarmuffActive ? 10.5f : 7.5f;
            _auraLight.intensity = Mathf.Lerp(_auraLight.intensity, targetIntensity, Mathf.Clamp01(dt * 4f));
        }

        private void AnimateToyRoomFairy(float speedNormalized, Vector3 yunaFocus, bool isGuidingAhead, float dt)
        {
            if (_boneTorso == null)
            {
                return;
            }

            _wingPhase += dt * Mathf.Lerp(18.0f, 26.0f, speedNormalized);
            float flap = Mathf.Sin(_wingPhase) * Mathf.Lerp(26.0f, 34.0f, speedNormalized);
            float wingRoll = Mathf.Cos(_wingPhase) * 6.0f;

            if (_boneWingL != null)
            {
                _boneWingL.localRotation = Quaternion.Euler(0f, 10f + flap, wingRoll);
            }

            if (_boneWingR != null)
            {
                _boneWingR.localRotation = Quaternion.Euler(0f, -10f - flap, -wingRoll);
            }

            _limbPhase += dt * Mathf.Lerp(2.8f, 8.2f, speedNormalized);

            float leanForward = Mathf.Lerp(4f, 16f, speedNormalized);
            float swayRoll = Mathf.Sin(_limbPhase * 0.5f) * 3.5f;
            _boneTorso.localRotation = Quaternion.Slerp(
                _boneTorso.localRotation,
                Quaternion.Euler(leanForward, 0f, swayRoll),
                Mathf.Clamp01(dt * 6f));

            if (_boneHead != null && _boneHead.parent != null)
            {
                Vector3 worldDir = yunaFocus - _boneHead.position;
                Quaternion desiredHeadRot = Quaternion.Euler(0f, 0f, Mathf.Sin(_limbPhase * 0.45f) * 3.5f);
                if (worldDir.sqrMagnitude > 0.002f)
                {
                    Vector3 localDir = _boneHead.parent.InverseTransformDirection(worldDir.normalized);
                    float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.15f, localDir.z)) * Mathf.Rad2Deg, -40f, 40f);
                    float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.7f, 0.7f)) * Mathf.Rad2Deg, -20f, 22f);
                    desiredHeadRot = Quaternion.Euler(pitch, yaw, Mathf.Sin(_limbPhase * 0.45f) * 3.0f);
                }

                _boneHead.localRotation = Quaternion.Slerp(_boneHead.localRotation, desiredHeadRot, Mathf.Clamp01(dt * 7f));
            }

            float armSwing = Mathf.Sin(_limbPhase) * Mathf.Lerp(7f, 22f, speedNormalized);
            if (_boneArmL != null)
            {
                _boneArmL.localRotation = Quaternion.Slerp(
                    _boneArmL.localRotation,
                    Quaternion.Euler(-armSwing, 0f, -6f - speedNormalized * 8f),
                    Mathf.Clamp01(dt * 7f));
            }

            if (_boneArmR != null)
            {
                float rightPitch = isGuidingAhead ? -26f : armSwing;
                float rightYaw = isGuidingAhead ? -10f : 0f;
                _boneArmR.localRotation = Quaternion.Slerp(
                    _boneArmR.localRotation,
                    Quaternion.Euler(rightPitch, rightYaw, 6f + speedNormalized * 8f),
                    Mathf.Clamp01(dt * 7f));
            }

            float legSwing = Mathf.Sin(_limbPhase * 0.9f) * Mathf.Lerp(5f, 14f, speedNormalized);
            if (_boneLegL != null)
            {
                _boneLegL.localRotation = Quaternion.Slerp(
                    _boneLegL.localRotation,
                    Quaternion.Euler(8f + legSwing, 0f, -3f),
                    Mathf.Clamp01(dt * 6f));
            }

            if (_boneLegR != null)
            {
                _boneLegR.localRotation = Quaternion.Slerp(
                    _boneLegR.localRotation,
                    Quaternion.Euler(8f - legSwing, 0f, 3f),
                    Mathf.Clamp01(dt * 6f));
            }
        }

        private static bool TryBuildToyRoomNandaRig(
            Transform fairyRoot,
            out Transform boneTorso,
            out Transform boneHead,
            out Transform boneWingL,
            out Transform boneWingR,
            out Transform boneArmL,
            out Transform boneArmR,
            out Transform boneLegL,
            out Transform boneLegR)
        {
            boneTorso = boneHead = boneWingL = boneWingR = boneArmL = boneArmR = boneLegL = boneLegR = null;

            GameObject prefab = Resources.Load<GameObject>("CityProps/prop_nanda_fairy");
            MeshFilter sourceMf = prefab != null ? prefab.GetComponentInChildren<MeshFilter>(true) : null;
            if (sourceMf == null || sourceMf.sharedMesh == null)
            {
                return false;
            }

            Texture2D albedo = Resources.Load<Texture2D>("CityProps/prop_nanda_fairy_albedo");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            Material mat;
            if (unlitShader != null)
            {
                mat = new Material(unlitShader);
                mat.SetColor("_BaseColor", new Color(0.92f, 0.97f, 1.0f, 1.0f));
                if (albedo != null)
                {
                    mat.SetTexture("_BaseMap", albedo);
                }
            }
            else
            {
                mat = CityMeshAssets.CreateLitMaterial(
                    new Color(0.88f, 0.96f, 1.0f, 1f),
                    albedo,
                    smoothness: 0.25f,
                    emission: new Color(0.10f, 0.30f, 0.45f, 1f));
            }

            var rigRoot = new GameObject("Nanda_GlbMesh").transform;
            rigRoot.SetParent(fairyRoot, false);
            rigRoot.localPosition = Vector3.zero;
            rigRoot.localRotation = Quaternion.identity;
            rigRoot.localScale = Vector3.one;

            boneTorso = CreateBone("Bone_Torso", rigRoot, Vector3.zero);
            boneHead = CreateBone("Bone_Head", boneTorso, new Vector3(0f, 0.19f, 0.04f));
            boneWingL = CreateBone("Bone_Wing_L", boneTorso, new Vector3(-0.07f, 0.10f, -0.05f));
            boneWingR = CreateBone("Bone_Wing_R", boneTorso, new Vector3(0.07f, 0.10f, -0.05f));
            boneArmL = CreateBone("Bone_Arm_L", boneTorso, new Vector3(-0.13f, 0.13f, 0.03f));
            boneArmR = CreateBone("Bone_Arm_R", boneTorso, new Vector3(0.13f, 0.13f, 0.03f));
            boneLegL = CreateBone("Bone_Leg_L", boneTorso, new Vector3(-0.045f, -0.17f, 0.04f));
            boneLegR = CreateBone("Bone_Leg_R", boneTorso, new Vector3(0.045f, -0.17f, 0.04f));

            Transform[] bones = { boneTorso, boneHead, boneWingL, boneWingR, boneArmL, boneArmR, boneLegL, boneLegR };
            Mesh mesh = Object.Instantiate(sourceMf.sharedMesh);
            mesh.name = "CityNanda_SkinnedMesh";

            if (mesh.isReadable)
            {
                Vector3[] verts = mesh.vertices;
                var weights = new BoneWeight[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    weights[i] = ComputeNandaBoneWeight(verts[i]);
                }

                mesh.boneWeights = weights;
                var bindposes = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    bindposes[i] = bones[i].worldToLocalMatrix * rigRoot.localToWorldMatrix;
                }

                mesh.bindposes = bindposes;

                var smr = rigRoot.gameObject.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = mesh;
                smr.sharedMaterial = mat;
                smr.bones = bones;
                smr.rootBone = boneTorso;
                smr.updateWhenOffscreen = true;
                smr.forceMatrixRecalculationPerRender = true;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else
            {
                var mf = rigRoot.gameObject.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = rigRoot.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return true;
        }

        private static Transform CreateBone(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            return go.transform;
        }

        private static BoneWeight ComputeNandaBoneWeight(Vector3 v)
        {
            // Exact ToyRoom 8-bone weight mapping: 0=Torso, 1=Head, 2=Wing_L, 3=Wing_R, 4=Arm_L, 5=Arm_R, 6=Leg_L, 7=Leg_R
            float wWing = 0f;
            if (v.y > -0.06f && v.y < 0.44f)
            {
                float backFactor = Mathf.InverseLerp(-0.01f, -0.07f, v.z);
                float sideFactor = Mathf.InverseLerp(0.16f, 0.24f, Mathf.Abs(v.x)) * Mathf.InverseLerp(0.06f, -0.02f, v.z);
                wWing = Mathf.Clamp01(Mathf.Max(backFactor, sideFactor));
            }

            if (wWing > 0.01f)
            {
                int wingBone = v.x < 0f ? 2 : 3;
                return MakeTwoBoneWeight(wingBone, wWing, 0, 1f - wWing);
            }

            if (v.y > 0.17f)
            {
                float wHead = Mathf.Clamp01(Mathf.InverseLerp(0.17f, 0.23f, v.y));
                return MakeTwoBoneWeight(1, wHead, 0, 1f - wHead);
            }

            if (v.y < -0.15f)
            {
                float wLeg = Mathf.Clamp01(Mathf.InverseLerp(-0.15f, -0.22f, v.y));
                int legBone = v.x < -0.01f ? 6 : 7;
                return MakeTwoBoneWeight(legBone, wLeg, 0, 1f - wLeg);
            }

            if (v.y > -0.02f && Mathf.Abs(v.x) > 0.13f)
            {
                float wArm = Mathf.Clamp01(Mathf.InverseLerp(0.13f, 0.19f, Mathf.Abs(v.x)));
                int armBone = v.x < 0f ? 4 : 5;
                return MakeTwoBoneWeight(armBone, wArm, 0, 1f - wArm);
            }

            return new BoneWeight { boneIndex0 = 0, weight0 = 1f };
        }

        private static BoneWeight MakeTwoBoneWeight(int primaryBone, float primaryWeight, int secondaryBone, float secondaryWeight)
        {
            float sum = primaryWeight + secondaryWeight;
            if (sum <= 0.0001f)
            {
                return new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            }

            return new BoneWeight
            {
                boneIndex0 = primaryBone,
                weight0 = primaryWeight / sum,
                boneIndex1 = secondaryBone,
                weight1 = secondaryWeight / sum
            };
        }
    }
}
