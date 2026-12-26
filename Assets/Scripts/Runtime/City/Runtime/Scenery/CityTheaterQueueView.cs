using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Organic groups and route enclosures. All people share a small cache of baked
    /// adult poses and materials; no per-visitor skeleton or skinning runs every frame.
    /// </summary>
    public sealed class CityTheaterQueueView
    {
        private sealed class Visitor
        {
            public Transform Root;
            public MeshFilter Filter;
            public Vector3 ClosedPosition;
            public float FacingYaw;
            public int Variation;
            public float Phase;
            public float Scale;
            public float PartingSide;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private readonly List<Visitor> _visitors = new List<Visitor>();
        private readonly Mesh[] _idlePoses;
        private readonly Mesh[] _walkingPoses;
        private readonly float _clearance;
        private readonly CityMazeCatalog _groundCatalog;
        private Transform[] _cordonHalves;
        private float _lastOpen = -1f;
        private bool _wasMoving;

        public int VisitorCount => _visitors.Count;

        public sealed class SharedQueueAssets
        {
            public Mesh[] IdlePoses;
            public Mesh[] WalkingPoses;
            public Material[] Materials;
        }

        public static SharedQueueAssets PrepareSharedAssets(
            Transform parent, CityAdultRigHelper.SharedAdultRigTemplate template)
        {
            var scratch = new GameObject("QueuePoseBake").transform;
            scratch.SetParent(parent, false);
            var rig = CityAdultRigHelper.BuildAdultRig(scratch, template, 1f);
            var skinned = rig.RigRoot.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skinned == null)
            {
                DestroyScratch(scratch.gameObject);
                Debug.LogError("City theater queue requires the approved readable adult mesh.");
                return null;
            }

            var idle = new Mesh[8];
            var walking = new Mesh[4];
            for (int i = 0; i < idle.Length; i++)
            {
                var pose = CityYunaSkeletonSolver.Evaluate(0f, 0f, i * 1.17f, false, 0f, 0f);
                CityAdultRigHelper.ApplySkeletonPose(rig.Bones, rig.HipsBaseLocalPos, pose, 0f, 0f,
                    (i - 3.5f) * 5f, (i % 3 - 1) * 3f);
                idle[i] = BakePose(skinned, "TheaterQueueIdle_" + i);
            }
            for (int i = 0; i < walking.Length; i++)
            {
                float cycle = i * Mathf.PI * 0.5f;
                var pose = CityYunaSkeletonSolver.Evaluate(cycle, 0.7f, i * 0.25f, false, 0f, 0f);
                CityAdultRigHelper.ApplySkeletonPose(rig.Bones, rig.HipsBaseLocalPos, pose, cycle, 0.7f);
                walking[i] = BakePose(skinned, "TheaterQueueWalk_" + i);
            }

            Color[] tints =
            {
                new Color(0.82f, 0.80f, 0.82f, 1f),
                new Color(0.78f, 0.69f, 0.72f, 1f),
                new Color(0.72f, 0.77f, 0.82f, 1f),
                new Color(0.77f, 0.74f, 0.63f, 1f),
                new Color(0.63f, 0.72f, 0.67f, 1f),
                new Color(0.78f, 0.66f, 0.58f, 1f)
            };
            var materials = new Material[tints.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = new Material(template.AdultMaterial);
                materials[i].name = "TheaterQueueVisitor_" + i;
                materials[i].enableInstancing = true;
                materials[i].SetColor(BaseColorId, tints[i]);
            }
            DestroyScratch(scratch.gameObject);
            return new SharedQueueAssets { IdlePoses = idle, WalkingPoses = walking, Materials = materials };
        }

        private static void DestroyScratch(GameObject scratch)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(scratch);
            }
            else
            {
                Object.DestroyImmediate(scratch);
            }
        }

        private static Mesh BakePose(SkinnedMeshRenderer renderer, string name)
        {
            Mesh mesh = BakePoseCpu(renderer, name);
            if (mesh == null || !IsValidPoseGeometry(mesh))
            {
                // A pose bake must never abort scene construction: fall back to the
                // unskinned template mesh (bind pose) so visitors still render.
                Debug.LogWarning("City theater queue pose bake fell back to bind pose: " + name);
                mesh = Object.Instantiate(renderer.sharedMesh);
                mesh.name = name;
                mesh.RecalculateBounds();
            }
            return mesh;
        }

        private static bool IsValidPoseGeometry(Mesh mesh)
        {
            mesh.RecalculateBounds();
            Vector3 size = mesh.bounds.size;
            if (float.IsNaN(size.sqrMagnitude) || float.IsInfinity(size.sqrMagnitude)
                || size.y < 0.1f || mesh.subMeshCount == 0 || mesh.GetIndexCount(0) == 0)
            {
                return false;
            }
            foreach (Vector3 vertex in mesh.vertices)
            {
                if (float.IsNaN(vertex.x) || float.IsNaN(vertex.y) || float.IsNaN(vertex.z)
                    || float.IsInfinity(vertex.x) || float.IsInfinity(vertex.y) || float.IsInfinity(vertex.z))
                {
                    return false;
                }
            }
            return true;
        }

        // SkinnedMeshRenderer.BakeMesh produced NaN vertices in the Android player
        // for this runtime-built rig (bounds collapsed to -Infinity), while the
        // Editor baked correctly. Baking on CPU from the bone matrices is
        // deterministic in both: skin[v] = sum(w_i * boneWorld_i * bindpose_i * v),
        // expressed in rig-root local space like the baked result was.
        private static Mesh BakePoseCpu(SkinnedMeshRenderer renderer, string name)
        {
            Mesh source = renderer.sharedMesh;
            if (source == null || !source.isReadable || renderer.bones == null)
            {
                return null;
            }
            Vector3[] sourceVerts = source.vertices;
            Vector3[] sourceNormals = source.normals;
            BoneWeight[] weights = source.boneWeights;
            Matrix4x4[] bindposes = source.bindposes;
            Transform[] bones = renderer.bones;
            if (weights.Length != sourceVerts.Length || bindposes.Length < bones.Length)
            {
                return null;
            }
            Matrix4x4 rootInv = renderer.transform.parent != null
                ? renderer.transform.parent.worldToLocalMatrix
                : Matrix4x4.identity;
            var skin = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                skin[i] = bones[i] != null
                    ? rootInv * bones[i].localToWorldMatrix * bindposes[i]
                    : Matrix4x4.identity;
            }
            var verts = new Vector3[sourceVerts.Length];
            var normals = new Vector3[sourceVerts.Length];
            for (int v = 0; v < sourceVerts.Length; v++)
            {
                BoneWeight w = weights[v];
                Vector3 p = Vector3.zero;
                Vector3 n = Vector3.zero;
                p += w.weight0 * skin[w.boneIndex0].MultiplyPoint3x4(sourceVerts[v]);
                n += w.weight0 * skin[w.boneIndex0].MultiplyVector(sourceNormals[v]);
                p += w.weight1 * skin[w.boneIndex1].MultiplyPoint3x4(sourceVerts[v]);
                n += w.weight1 * skin[w.boneIndex1].MultiplyVector(sourceNormals[v]);
                p += w.weight2 * skin[w.boneIndex2].MultiplyPoint3x4(sourceVerts[v]);
                n += w.weight2 * skin[w.boneIndex2].MultiplyVector(sourceNormals[v]);
                p += w.weight3 * skin[w.boneIndex3].MultiplyPoint3x4(sourceVerts[v]);
                n += w.weight3 * skin[w.boneIndex3].MultiplyVector(sourceNormals[v]);
                verts[v] = p;
                normals[v] = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
            }
            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = source.uv;
            mesh.triangles = source.triangles;
            return mesh;
        }

        public CityTheaterQueueView(Transform parent, float span, float depth,
            SharedQueueAssets assets, float globalYaw, int seed = 17)
            : this(parent, CityOrganicCrowdLayout.CreateQueue(span, depth, seed), assets, globalYaw)
        {
        }

        public CityTheaterQueueView(Transform parent, IReadOnlyList<CityCrowdVisitorSpec> people,
            SharedQueueAssets assets, float globalYaw, CityMazeCatalog catalog = null)
        {
            _groundCatalog = catalog;
            _clearance = CityBlockerGeometry.QueueVisitorPartingDistance;
            if (assets == null)
            {
                return;
            }
            _idlePoses = assets.IdlePoses;
            _walkingPoses = assets.WalkingPoses;
            foreach (CityCrowdVisitorSpec spec in people)
            {
                AddVisitor(parent, spec, GroundHeight(parent, spec.X, spec.Z), globalYaw - parent.eulerAngles.y, assets);
            }
        }

        public CityTheaterQueueView(Transform parent, IReadOnlyList<CityCrowdVisitorSpec> people,
            SharedQueueAssets assets, CityMazeCatalog catalog)
        {
            if (assets == null)
            {
                return;
            }
            _idlePoses = assets.IdlePoses;
            _walkingPoses = assets.WalkingPoses;
            foreach (CityCrowdVisitorSpec spec in people)
            {
                AddVisitor(parent, spec, catalog.GetGroundElevation(spec.X, spec.Z) + 0.004f, 0f, assets);
            }
        }

        private float GroundHeight(Transform parent, float x, float z)
        {
            if (_groundCatalog == null)
            {
                return 0.004f;
            }
            Vector3 world = parent.TransformPoint(new Vector3(x, 0f, z));
            return _groundCatalog.GetGroundElevation(world.x, world.z) - parent.position.y + 0.004f;
        }

        public void InstallCordons(Transform parent, CityStreetBlocker spec)
        {
            _cordonHalves = new Transform[2];
            for (int half = 0; half < 2; half++)
            {
                var segment = CityBlockerGeometry.GetQueueCordonLocal(spec, 0f, half);
                _cordonHalves[half] = CityCordonView.Build(parent, new[] { segment });
            }
        }

        private void AddVisitor(Transform parent, CityCrowdVisitorSpec spec, float y,
            float baseYaw, SharedQueueAssets assets)
        {
            var person = new GameObject("FestivalVisitor_" + _visitors.Count,
                typeof(MeshFilter), typeof(MeshRenderer));
            person.transform.SetParent(parent, false);
            person.transform.localPosition = new Vector3(spec.X, y, spec.Z);
            person.transform.localScale = Vector3.one * spec.Scale;
            float yaw = baseYaw + spec.Yaw;
            person.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var filter = person.GetComponent<MeshFilter>();
            int variation = spec.Variation % _idlePoses.Length;
            filter.sharedMesh = _idlePoses[variation];
            var renderer = person.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = assets.Materials[spec.Variation % assets.Materials.Length];
            // Piloto estético (Sérgio, 2026-12-22): a multidão da praça passa
            // a projetar sombra — sem isso os spots dos postes e a lua não
            // desenham ninguém no chão. CrowdQueue só existe na praça.
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            _visitors.Add(new Visitor
            {
                Root = person.transform,
                Filter = filter,
                ClosedPosition = person.transform.localPosition,
                FacingYaw = yaw,
                Variation = variation,
                Phase = spec.Phase,
                PartingSide = spec.PartingSide,
                Scale = spec.Scale
            });
        }

        public void Sync(float openFactor, float elapsed)
        {
            if (_idlePoses == null)
            {
                return;
            }
            bool moving = _lastOpen >= 0f && Mathf.Abs(openFactor - _lastOpen) > 0.0001f;
            if (!moving && !_wasMoving && _lastOpen >= 0f)
            {
                return;
            }
            if (_cordonHalves != null)
            {
                for (int half = 0; half < 2; half++)
                {
                    float side = half == 0 ? -1f : 1f;
                    _cordonHalves[half].localPosition = Vector3.right * (side * CityBlockerGeometry.CrowdPartingDistance * openFactor);
                }
            }
            for (int i = 0; i < _visitors.Count; i++)
            {
                Visitor person = _visitors[i];
                float side = person.PartingSide;
                Vector3 position = person.ClosedPosition + Vector3.right * (side * _clearance * openFactor);
                if (_groundCatalog != null)
                {
                    position.y = GroundHeight(person.Root.parent, position.x, position.z);
                }
                person.Root.localPosition = position;
                person.Root.localRotation = Quaternion.Euler(0f,
                    moving ? (side > 0f ? 90f : -90f) : person.FacingYaw,
                    0f);
                Mesh pose = moving
                    ? _walkingPoses[(Mathf.FloorToInt(elapsed * 9f) + i) & 3]
                    : _idlePoses[person.Variation];
                if (person.Filter.sharedMesh != pose)
                {
                    person.Filter.sharedMesh = pose;
                }
            }
            _lastOpen = openFactor;
            _wasMoving = moving;
        }
    }
}
