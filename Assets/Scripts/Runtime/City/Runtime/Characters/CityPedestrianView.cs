using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders roaming nocturnal adult pedestrians using the shared 15-bone CityAdultRigHelper
    /// driven by the pure Core CityYunaSkeletonSolver: 180-degree alternating legs/knees/ankles, counter-swinging
    /// arms/elbows/wrists, organic head-first non-tank turns, straight gaze, and rhythmic chest breathing.
    /// </summary>
    public sealed class CityPedestrianView
    {
        private sealed class PedEntry
        {
            public Transform Root;
            public CityAdultRigHelper.AdultRigInstance Rig;
            public float CurrentYawDegrees;
            public float YawVelocity;
            public bool HasYaw;
            public float SmoothedTurnRate;
            public float SmoothedHeadingDelta;
            public float SmoothedStride;
            public float PivotWalkOffset;
        }

        private readonly List<PedEntry> _entries = new List<PedEntry>();

        public CityPedestrianView(Transform parent, CityMazeCatalog catalog)
        {
            var root = new GameObject("CityPedestrians").transform;
            root.SetParent(parent, false);

            CityAdultRigHelper.SharedAdultRigTemplate sharedTemplate = CityAdultRigHelper.PrepareSharedTemplate();

            for (int i = 0; i < catalog.Pedestrians.Count; i++)
            {
                CityPedestrianSpec spec = catalog.Pedestrians[i];
                var pedRoot = new GameObject(spec.Id).transform;
                pedRoot.SetParent(root, false);

                CityAdultRigHelper.AdultRigInstance rig = CityAdultRigHelper.BuildAdultRig(
                    pedRoot,
                    sharedTemplate,
                    rigScale: 1.08f);

                _entries.Add(new PedEntry
                {
                    Root = pedRoot,
                    Rig = rig
                });
            }
        }

        public void Sync(CityRun run)
        {
            float dt = Time.deltaTime > 0f ? Mathf.Min(Time.deltaTime, 0.05f) : 0.016f;
            Sync(run, dt);
        }

        public void Sync(CityRun run, float dt)
        {
            if (dt <= 0f)
            {
                dt = 0.016f;
            }

            var states = run.Pedestrians;
            for (int i = 0; i < _entries.Count && i < states.Count; i++)
            {
                PedEntry entry = _entries[i];
                CityPedestrianState state = states[i];

                float pedY = run.Catalog.GetGroundElevation(state.X, state.Z);
                entry.Root.position = new Vector3(state.X, pedY, state.Z);

                // Organic non-tank turn: SmoothDampAngle lets head lead FIRST -> chest -> hips -> feet pivot/step
                float turnHeadingDelta = 0f;
                Vector3 dir = new Vector3(state.FacingX, 0f, state.FacingZ);
                if (dir.sqrMagnitude > 0.001f)
                {
                    float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    if (!entry.HasYaw)
                    {
                        entry.CurrentYawDegrees = targetYaw;
                        entry.YawVelocity = 0f;
                        entry.HasYaw = true;
                    }
                    else
                    {
                        float prevYaw = entry.CurrentYawDegrees;
                        entry.CurrentYawDegrees = Mathf.SmoothDampAngle(
                            entry.CurrentYawDegrees,
                            targetYaw,
                            ref entry.YawVelocity,
                            0.20f,
                            360f,
                            dt);
                        float rawTurnRate = Mathf.DeltaAngle(prevYaw, entry.CurrentYawDegrees) / dt;
                        entry.SmoothedTurnRate = Mathf.Lerp(entry.SmoothedTurnRate, rawTurnRate, Mathf.Clamp01(dt * 12f));
                        float rawDelta = Mathf.DeltaAngle(entry.CurrentYawDegrees, targetYaw);
                        entry.SmoothedHeadingDelta = Mathf.Lerp(entry.SmoothedHeadingDelta, rawDelta, Mathf.Clamp01(dt * 16f));
                        turnHeadingDelta = entry.SmoothedHeadingDelta;
                    }

                    entry.Root.rotation = Quaternion.Euler(0f, entry.CurrentYawDegrees, 0f);
                }
                else
                {
                    entry.SmoothedTurnRate = Mathf.Lerp(entry.SmoothedTurnRate, 0f, Mathf.Clamp01(dt * 10f));
                    entry.SmoothedHeadingDelta = Mathf.Lerp(entry.SmoothedHeadingDelta, 0f, Mathf.Clamp01(dt * 12f));
                    turnHeadingDelta = entry.SmoothedHeadingDelta;
                }

                float rawStride = Mathf.Clamp01(state.SpeedNormalized);
                entry.SmoothedStride = Mathf.MoveTowards(
                    entry.SmoothedStride,
                    rawStride,
                    dt * (rawStride > entry.SmoothedStride ? 7.0f : 5.5f));

                // Subtle pivot-step when turning from pause/reversal so feet step into the turn instead of sliding
                if (rawStride < 0.25f && Mathf.Abs(entry.SmoothedTurnRate) > 15f)
                {
                    entry.PivotWalkOffset += dt * Mathf.Abs(entry.SmoothedTurnRate) * 0.045f;
                }

                float effectiveWalkCycle = state.WalkPhase + entry.PivotWalkOffset;
                if (!entry.Rig.NeedsPoseUpdate)
                {
                    continue;
                }

                // Reuse the exact shared pure Core 15-bone skeletal solver
                CityYunaSkeletonPose pose = CityYunaSkeletonSolver.Evaluate(
                    effectiveWalkCycle,
                    entry.SmoothedStride,
                    run.ElapsedSeconds + i * 0.73f,
                    isOverwhelmed: false,
                    entry.SmoothedTurnRate,
                    turnHeadingDelta);

                CityAdultRigHelper.ApplySkeletonPose(
                    entry.Rig.Bones,
                    entry.Rig.HipsBaseLocalPos,
                    pose,
                    effectiveWalkCycle,
                    entry.SmoothedStride);
            }
        }
    }
}
