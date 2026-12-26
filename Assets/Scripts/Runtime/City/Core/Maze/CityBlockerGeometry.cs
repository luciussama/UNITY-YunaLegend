using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>Shared model dimensions and solid moving footprints. Values measured from approved OBJ assets.</summary>
    public static class CityBlockerGeometry
    {
        // Assets/Art/City/Resources/CityProps: full unscaled mesh extents, meters.
        public const float CarNativeLength = 1.98844f;
        public const float CarNativeWidth = 1.14784f;
        public const float CartNativeLength = 1.98876f;
        public const float CartNativeWidth = 1.26172f;
        public const float CrowdPartingDistance = 1.10f;
        public const float QueueVisitorPartingDistance = 0.22f;

        public static float GetUniformModelScale(CityStreetBlocker spec)
        {
            float span = 2f * Math.Max(spec.HalfWidth, spec.HalfDepth);
            return span / (spec.Kind == CityBlockerKind.VintageCar ? CarNativeLength : CartNativeLength);
        }

        public static void NormalizeModelFootprints(List<CityStreetBlocker> blockers)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                CityStreetBlocker s = blockers[i];
                if (s.Kind != CityBlockerKind.VintageCar && s.Kind != CityBlockerKind.FlowerCart)
                {
                    continue;
                }

                float halfShort = GetUniformModelScale(s)
                    * (s.Kind == CityBlockerKind.VintageCar ? CarNativeWidth : CartNativeWidth) * 0.5f;
                bool spansX = s.HalfWidth >= s.HalfDepth;
                blockers[i] = new CityStreetBlocker(
                    s.Id, s.Kind, s.CenterX, s.CenterZ,
                    spansX ? s.HalfWidth : halfShort, spansX ? halfShort : s.HalfDepth,
                    s.YawDegrees, s.ClearsWithEarmuffs, s.SlideOffsetX, s.SlideOffsetZ, s.District,
                    s.EarmuffClearStage, s.VisibleFromStage, s.IsDynamic, s.TriggerMinProgress,
                    s.StagingOffsetX, s.StagingOffsetZ, s.VisibleUntilStage, s.EarmuffClearUntilStage, s.MinOpenProgress,
                    null, 0f, s.PatrolAmplitudeX, s.PatrolAmplitudeZ, s.PatrolPeriodSeconds, s.PatrolPhaseSeconds);
            }
        }

        public static float GetSmoothOpen(float factor)
        {
            float t = Math.Max(0f, Math.Min(1f, factor));
            return t * t * (3f - 2f * t);
        }

        public static void GetClosedCenter(CityStreetBlocker spec, float arrival, out float x, out float z)
        {
            GetClosedCenter(spec, arrival, 0f, out x, out z);
        }

        public static void GetClosedCenter(CityStreetBlocker spec, float arrival, float timeSeconds,
            out float x, out float z)
        {
            float t = Math.Max(0f, Math.Min(1f, arrival));
            float inv = 1f - t;
            float remaining = spec.IsDynamic ? inv * inv * inv : 0f;
            x = spec.CenterX + spec.StagingOffsetX * remaining;
            z = spec.CenterZ + spec.StagingOffsetZ * remaining;
            if (spec.HasPatrol)
            {
                GetPatrolOffset(spec, timeSeconds, out float patrolX, out float patrolZ);
                x += patrolX;
                z += patrolZ;
            }
        }

        /// <summary>
        /// Deslocamento da patrulha no instante dado: onda triangular
        /// determinística — sobe de -amplitude a +amplitude em meio período
        /// e volta no outro meio. Função pura do tempo da simulação (sem
        /// RNG), para a colisão e a vista nunca divergirem.
        /// </summary>
        public static void GetPatrolOffset(CityStreetBlocker spec, float timeSeconds,
            out float offsetX, out float offsetZ)
        {
            offsetX = 0f;
            offsetZ = 0f;
            if (!spec.HasPatrol)
            {
                return;
            }

            float phase = (timeSeconds + spec.PatrolPhaseSeconds) / spec.PatrolPeriodSeconds;
            float cycle = phase - (float)Math.Floor(phase);
            float tri = cycle < 0.5f ? cycle * 4f - 1f : 3f - cycle * 4f;
            offsetX = spec.PatrolAmplitudeX * tri;
            offsetZ = spec.PatrolAmplitudeZ * tri;
        }

        public static void GetSingleBodyCenter(CityStreetBlocker spec, float arrival, float open,
            out float x, out float z)
        {
            GetSingleBodyCenter(spec, arrival, open, 0f, out x, out z);
        }

        public static void GetSingleBodyCenter(CityStreetBlocker spec, float arrival, float open,
            float timeSeconds, out float x, out float z)
        {
            GetClosedCenter(spec, arrival, timeSeconds, out x, out z);
            float shift = spec.IsDynamic && arrival < 0.99f ? 0f : GetSmoothOpen(open);
            x += spec.SlideOffsetX * shift;
            z += spec.SlideOffsetZ * shift;
        }

        public static CityCordonSegment GetQueueCordonLocal(CityStreetBlocker spec, float open, int half)
        {
            float span = Math.Max(spec.HalfWidth, spec.HalfDepth);
            float side = half == 0 ? -1f : 1f;
            float shift = side * CrowdPartingDistance * GetSmoothOpen(open);
            return new CityCordonSegment((half == 0 ? -span : spec.QueueSplitX) + shift, 0f,
                (half == 0 ? spec.QueueSplitX : span) + shift, 0f);
        }

        public static void GetQueuePassageCenter(CityStreetBlocker spec, out float x, out float z)
        {
            bool acrossX = spec.HalfWidth >= spec.HalfDepth;
            x = spec.CenterX + (acrossX ? spec.QueueSplitX : 0f);
            z = spec.CenterZ - (acrossX ? 0f : spec.QueueSplitX);
        }

        public static int GetBodyCount(CityStreetBlocker spec)
        {
            if (spec.Kind == CityBlockerKind.CrowdQueue)
            {
                return spec.WaitingPeople.Count + 2;
            }

            return spec.Kind == CityBlockerKind.CrowdCluster ? 2 : 1;
        }

        public static void GetBody(CityStreetBlocker spec, float arrival, float open, int body,
            out float x, out float z, out float halfWidth, out float halfDepth)
        {
            GetBody(spec, arrival, open, body, 0f, out x, out z, out halfWidth, out halfDepth);
        }

        public static void GetBody(CityStreetBlocker spec, float arrival, float open, int body,
            float timeSeconds, out float x, out float z, out float halfWidth, out float halfDepth)
        {
            halfWidth = spec.HalfWidth;
            halfDepth = spec.HalfDepth;
            if (spec.Kind == CityBlockerKind.CrowdQueue)
            {
                GetClosedCenter(spec, arrival, timeSeconds, out x, out z);
                bool acrossX = spec.HalfWidth >= spec.HalfDepth;
                if (body >= spec.WaitingPeople.Count)
                {
                    CityCordonSegment rope = GetQueueCordonLocal(spec, open, body - spec.WaitingPeople.Count);
                    float localCenter = (rope.AX + rope.BX) * 0.5f;
                    x += acrossX ? localCenter : 0f;
                    z += acrossX ? 0f : -localCenter;
                    float ropeHalfSpan = System.Math.Abs(rope.BX - rope.AX) * 0.5f + CityCordonSegment.Radius;
                    halfWidth = acrossX ? ropeHalfSpan : CityCordonSegment.Radius;
                    halfDepth = acrossX ? CityCordonSegment.Radius : ropeHalfSpan;
                    return;
                }
                CityCrowdVisitorSpec visitor = spec.WaitingPeople[body];
                float queueSide = visitor.PartingSide;
                float localX = visitor.X + queueSide * QueueVisitorPartingDistance * GetSmoothOpen(open);
                x += acrossX ? localX : visitor.Z;
                z += acrossX ? visitor.Z : -localX;
                halfWidth = CityCrowdVisitorSpec.BodyRadius;
                halfDepth = CityCrowdVisitorSpec.BodyRadius;
                return;
            }

            if (GetBodyCount(spec) == 1)
            {
                GetSingleBodyCenter(spec, arrival, open, timeSeconds, out x, out z);
                return;
            }

            GetClosedCenter(spec, arrival, timeSeconds, out x, out z);
            bool spansX = spec.HalfWidth >= spec.HalfDepth;
            float halfSpan = Math.Max(spec.HalfWidth, spec.HalfDepth);
            float innerOverlap = spec.Kind == CityBlockerKind.CrowdCluster && body == 1 ? 0.38f : 0f;
            float side = body == 0 ? -1f : 1f;
            float partDistance = CrowdPartingDistance;
            float center = side * (halfSpan - innerOverlap) * 0.5f + side * partDistance * GetSmoothOpen(open);
            float halfBodySpan = (halfSpan + innerOverlap) * 0.5f;
            if (spansX)
            {
                x += center;
                halfWidth = halfBodySpan;
            }
            else
            {
                // The view rotates its local X axis +90deg: local positive X becomes world negative Z.
                z -= center;
                halfDepth = halfBodySpan;
            }
        }
    }
}
