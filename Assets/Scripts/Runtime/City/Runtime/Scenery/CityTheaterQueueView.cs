using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Closely spaced visitors wait along a theater queue. All people share a small cache of baked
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
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private readonly List<Visitor> _visitors = new List<Visitor>();
        private readonly Mesh[] _idlePoses;
        private readonly Mesh[] _walkingPoses;
        private readonly float _clearance;
        private float _lastOpen;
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
                Object.Destroy(scratch.gameObject);
                Debug.LogError("City theater queue requires the approved readable adult mesh.");
                return null;
            }

            var idle = new Mesh[3];
            var walking = new Mesh[4];
            for (int i = 0; i < idle.Length; i++)
            {
                var pose = CityYunaSkeletonSolver.Evaluate(0f, 0f, i * 1.17f, false, 0f, 0f);
                CityAdultRigHelper.ApplySkeletonPose(rig.Bones, rig.HipsBaseLocalPos, pose, 0f, 0f,
                    (i - 1) * 6f, (i - 1) * 2f);
                idle[i] = BakePose(skinned, "TheaterQueueIdle_" + i);
            }
            for (int i = 0; i < walking.Length; i++)
            {
                float cycle = i * Mathf.PI * 0.5f;
                var pose = CityYunaSkeletonSolver.Evaluate(cycle, 0.7f, i * 0.25f, false, 0f, 0f);
                CityAdultRigHelper.ApplySkeletonPose(rig.Bones, rig.HipsBaseLocalPos, pose, cycle, 0.7f);
                walking[i] = BakePose(skinned, "TheaterQueueWalk_" + i);
            }

            var materials = new Material[3];
            Color[] tints =
            {
                new Color(0.82f, 0.80f, 0.82f, 1f),
                new Color(0.78f, 0.69f, 0.72f, 1f),
                new Color(0.72f, 0.77f, 0.82f, 1f)
            };
            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = new Material(template.AdultMaterial);
                materials[i].name = "TheaterQueueVisitor_" + i;
                materials[i].enableInstancing = true;
                materials[i].SetColor(BaseColorId, tints[i]);
            }
            Object.Destroy(scratch.gameObject);
            return new SharedQueueAssets { IdlePoses = idle, WalkingPoses = walking, Materials = materials };
        }

        private static Mesh BakePose(SkinnedMeshRenderer renderer, string name)
        {
            var mesh = new Mesh { name = name };
            renderer.BakeMesh(mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        public CityTheaterQueueView(Transform parent, float span, float depth,
            SharedQueueAssets assets, float globalYaw)
        {
            _clearance = span + 0.70f;
            if (assets == null)
            {
                return;
            }
            _idlePoses = assets.IdlePoses;
            _walkingPoses = assets.WalkingPoses;
            int columns = Mathf.Max(2, Mathf.CeilToInt(span / 0.55f));
            int rows = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(0f, depth - 0.44f) / 0.55f) + 1);
            float xExtent = Mathf.Max(0f, span * 0.5f - 0.22f);
            float zExtent = Mathf.Max(0f, depth * 0.5f - 0.22f);
            for (int row = 0; row < rows; row++)
            {
                float z = rows == 1 ? 0f : Mathf.Lerp(-zExtent, zExtent, (float)row / (rows - 1));
                for (int col = 0; col < columns; col++)
                {
                    float x = Mathf.Lerp(-xExtent, xExtent, (float)col / (columns - 1));
                    int variation = (col + row) % assets.IdlePoses.Length;
                    var person = new GameObject("TheaterVisitor_" + row + "_" + col,
                        typeof(MeshFilter), typeof(MeshRenderer));
                    person.transform.SetParent(parent, false);
                    person.transform.localPosition = new Vector3(x, 0.004f, z);
                    person.transform.localScale = Vector3.one * 1.08f;
                    float localYaw = globalYaw - parent.eulerAngles.y;
                    person.transform.localRotation = Quaternion.Euler(0f, localYaw, 0f);
                    var filter = person.GetComponent<MeshFilter>();
                    filter.sharedMesh = _idlePoses[variation];
                    var renderer = person.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = assets.Materials[variation];
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = true;
                    _visitors.Add(new Visitor
                    {
                        Root = person.transform,
                        Filter = filter,
                        ClosedPosition = person.transform.localPosition,
                        FacingYaw = localYaw,
                        Variation = variation
                    });
                }
            }
        }

        public void Sync(float openFactor, float elapsed)
        {
            if (_idlePoses == null)
            {
                return;
            }
            bool moving = Mathf.Abs(openFactor - _lastOpen) > 0.0001f;
            if (!moving && !_wasMoving)
            {
                return;
            }
            for (int i = 0; i < _visitors.Count; i++)
            {
                Visitor person = _visitors[i];
                float side = person.ClosedPosition.x < 0f ? -1f : 1f;
                person.Root.localPosition = person.ClosedPosition + Vector3.right * (side * _clearance * openFactor);
                person.Root.localRotation = Quaternion.Euler(0f,
                    moving ? (side > 0f ? 90f : -90f) : person.FacingYaw, 0f);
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
