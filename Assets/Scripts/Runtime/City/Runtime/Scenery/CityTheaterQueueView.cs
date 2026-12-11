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
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private readonly List<Visitor> _visitors = new List<Visitor>();
        private readonly Mesh[] _idlePoses;
        private readonly Mesh[] _walkingPoses;
        private readonly float _clearance;
        private float _lastOpen;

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
            SharedQueueAssets assets, float globalYaw, int seed = 17)
        {
            _clearance = CityBlockerGeometry.CrowdPartingDistance;
            if (assets == null)
            {
                return;
            }
            _idlePoses = assets.IdlePoses;
            _walkingPoses = assets.WalkingPoses;
            foreach (CityCrowdVisitorSpec spec in CityOrganicCrowdLayout.CreateQueue(span, depth, seed))
            {
                AddVisitor(parent, spec, 0.004f, globalYaw - parent.eulerAngles.y, assets);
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
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            _visitors.Add(new Visitor
            {
                Root = person.transform,
                Filter = filter,
                ClosedPosition = person.transform.localPosition,
                FacingYaw = yaw,
                Variation = variation,
                Phase = spec.Phase,
                Scale = spec.Scale
            });
        }

        public void Sync(float openFactor, float elapsed)
        {
            if (_idlePoses == null)
            {
                return;
            }
            bool moving = Mathf.Abs(openFactor - _lastOpen) > 0.0001f;
            for (int i = 0; i < _visitors.Count; i++)
            {
                Visitor person = _visitors[i];
                float individualTime = elapsed * (0.82f + person.Variation % 5 * 0.09f);
                float side = person.ClosedPosition.x < 0f ? -1f : 1f;
                person.Root.localPosition = person.ClosedPosition + Vector3.right * (side * _clearance * openFactor);
                person.Root.localRotation = Quaternion.Euler(0f,
                    moving ? (side > 0f ? 90f : -90f)
                        : person.FacingYaw + Mathf.Sin(individualTime * 0.41f + person.Phase) * 3f,
                    moving ? 0f : Mathf.Sin(individualTime * 0.57f + person.Phase) * 0.7f);
                person.Root.localScale = new Vector3(person.Scale,
                    person.Scale * (1f + Mathf.Sin(individualTime * 1.4f + person.Phase) * 0.003f), person.Scale);
                Mesh pose = moving
                    ? _walkingPoses[(Mathf.FloorToInt(elapsed * 9f) + i) & 3]
                    : _idlePoses[person.Variation];
                if (person.Filter.sharedMesh != pose)
                {
                    person.Filter.sharedMesh = pose;
                }
            }
            _lastOpen = openFactor;
        }
    }
}
