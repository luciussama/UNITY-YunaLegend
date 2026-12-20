using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Camera 2.5D lateral com antecipacao de olhar, enquadramento cinematografico na abertura
    /// e acompanhamento vertical suave durante a escalada e o voo planado na folha.
    /// </summary>
    public sealed class DreamWorldCameraController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float distanceZ = -11.5f;
        [SerializeField] private float smoothTime = 5.5f;
        [SerializeField] private bool forceMobileFraming;

        private const float FallLookDown = 0.72f;
        private const float FallSettleSeconds = 0.18f;
        private const float ExitClearance = 1.85f;
        private const float WebCameraHeight = 2.0f;
        private const float WebCameraDistance = -11.5f;

        private readonly Plane[] frustumPlanes = new Plane[6];
        private bool initialized;
        private bool holdingFall;
        private float fallSettle;
        private Vector3 fallAnchor;

        public bool HasViewport => targetCamera != null;

        public bool IsPlayerBelowFrame(DreamWorldSimulation sim)
        {
            if (!holdingFall || !HasViewport)
            {
                return false;
            }

            Vector3 top = DreamWorldCoordinates.ToWorldPoint(sim.X, sim.Y, -0.18f);
            top.y += ExitClearance;
            Vector3 viewport = targetCamera.WorldToViewportPoint(top);
            return viewport.z > 0f && viewport.y < 0f;
        }

        public bool IsClimberBelowFrame(Bounds bounds)
        {
            if (!holdingFall || !HasViewport)
            {
                return false;
            }

            GeometryUtility.CalculateFrustumPlanes(targetCamera, frustumPlanes);
            Plane bottom = frustumPlanes[2];
            Vector3 normal = bottom.normal;
            Vector3 extents = bounds.extents;
            float radius = Mathf.Abs(normal.x) * extents.x
                + Mathf.Abs(normal.y) * extents.y
                + Mathf.Abs(normal.z) * extents.z;
            return bottom.GetDistanceToPoint(bounds.center) + radius < 0f;
        }

        public void Configure(Camera cam)
        {
            targetCamera = cam;
        }

        public void SnapTo(DreamWorldSimulation sim)
        {
            if (sim == null)
            {
                return;
            }

            Vector3 desired = ComputeDesiredPosition(sim);
            transform.position = desired;
            transform.rotation = ComputeDesiredRotation(sim);
            initialized = true;
            holdingFall = false;
        }

        public void UpdateCamera(DreamWorldSimulation sim, float dt)
        {
            if (sim == null)
            {
                return;
            }

            if (!initialized)
            {
                SnapTo(sim);
                return;
            }

            if (sim.IsDropping || (holdingFall && sim.Phase == DreamWorldPhase.GameOver))
            {
                if (!holdingFall)
                {
                    holdingFall = true;
                    fallAnchor = transform.position;
                    fallSettle = 0f;
                }

                fallSettle = Mathf.Min(fallSettle + Mathf.Max(0f, dt), FallSettleSeconds);
                float easing = Mathf.SmoothStep(0f, 1f, fallSettle / FallSettleSeconds);
                transform.position = fallAnchor + Vector3.down * (FallLookDown * easing);
                return;
            }

            holdingFall = false;
            Vector3 desired = ComputeDesiredPosition(sim);
            float t = 1f - Mathf.Exp(-smoothTime * Mathf.Max(0.001f, dt));
            Vector3 nextPos = Vector3.Lerp(transform.position, desired, t);
            if (sim.CockroachFootstepImpact > 0.001f)
            {
                float advanceBoost = sim.Phase == DreamWorldPhase.CockroachAttack ? (sim.CockroachAttackAdvance * 0.36f) : 0f;
                float amp = (0.24f + advanceBoost) * sim.CockroachFootstepImpact;
                float shakeX = Mathf.Sin(sim.Time * 47f) * amp * 0.7f;
                float shakeY = Mathf.Cos(sim.Time * 61f) * amp;
                nextPos += new Vector3(shakeX, shakeY, 0f);
            }

            if (sim.CockroachStrikeImpact > 0.001f)
            {
                float strikeAmp = 0.68f * sim.CockroachStrikeImpact;
                float strikeX = Mathf.Sin(sim.Time * 73f) * strikeAmp * 0.85f;
                float strikeY = Mathf.Cos(sim.Time * 89f) * strikeAmp;
                nextPos += new Vector3(strikeX, strikeY, 0f);
            }

            transform.position = nextPos;
            transform.rotation = Quaternion.Slerp(transform.rotation, ComputeDesiredRotation(sim), t);
        }

        private Vector3 ComputeDesiredPosition(DreamWorldSimulation sim)
        {
            Vector3 yunaPos = DreamWorldCoordinates.ToWorldPoint(sim.X, sim.Y, 0f);
            float lookAheadX = 2.6f;
            float offsetY = 1.6f;
            float z = distanceZ;

            if (sim.Phase == DreamWorldPhase.Opening)
            {
                lookAheadX = -0.35f;
                offsetY = 1.45f;
                z = -8.6f;
            }
            else if (sim.Phase == DreamWorldPhase.Gliding || sim.Phase == DreamWorldPhase.GlideGust)
            {
                lookAheadX = 4.2f;
                offsetY = 0.6f;
                z = -13.5f;
            }
            else if (IsAtWebCrossing(sim))
            {
                return new Vector3(yunaPos.x + 1.1f, WebCameraHeight, WebCameraDistance);
            }
            else if (sim.Phase == DreamWorldPhase.NightmareIntro)
            {
                lookAheadX = 0.65f;
                offsetY = 1.45f;
                z = -9.4f;
            }
            else if (sim.Phase == DreamWorldPhase.NightmareReveal)
            {
                float dolly = Mathf.SmoothStep(0f, 1f, sim.NightmareRevealProgress);
                lookAheadX = Mathf.Lerp(0.65f, 1.55f, dolly);
                offsetY = Mathf.Lerp(1.45f, 1.75f, dolly);
                z = Mathf.Lerp(-9.4f, -7.6f, dolly);
            }
            else if (sim.Phase == DreamWorldPhase.CockroachAttack)
            {
                float adv = Mathf.SmoothStep(0f, 1f, sim.CockroachAttackAdvance);
                lookAheadX = Mathf.Lerp(1.25f, 0.25f, adv);
                offsetY = Mathf.Lerp(1.75f, 1.45f, adv);
                float zoomPunch = sim.CockroachStrikeImpact * 1.15f;
                z = Mathf.Lerp(-7.8f, -8.6f, adv) + zoomPunch;
            }
            else if (sim.IsInCockroachZone)
            {
                // Enquadramento claustrofobico aproximado: mostra apenas a proxima pedra/poca mantendo a barata visivel ao fundo.
                lookAheadX = 1.55f;
                offsetY = 1.75f;
                z = -7.6f;
            }
            else if (sim.Phase == DreamWorldPhase.Climbing)
            {
                lookAheadX = 2.8f;
                offsetY = 1.2f;
                z = -12.0f;
            }

            if (Application.isMobilePlatform || forceMobileFraming)
            {
                float aspect = targetCamera != null
                    ? targetCamera.aspect
                    : (Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f);
                float fov = targetCamera != null ? targetCamera.fieldOfView : 42f;
                DreamWorldMobileCameraFrame mobile = DreamWorldMobileCameraFraming.Evaluate(
                    sim.Phase,
                    lookAheadX,
                    offsetY,
                    z,
                    aspect,
                    fov);
                lookAheadX = mobile.LookAheadX;
                offsetY = mobile.OffsetY;
                z = mobile.DistanceZ;
            }

            return new Vector3(yunaPos.x + lookAheadX, yunaPos.y + offsetY, z);
        }

        private Quaternion ComputeDesiredRotation(DreamWorldSimulation sim)
        {
            if (IsAtWebCrossing(sim))
            {
                return Quaternion.identity;
            }

            float pitch = sim.Phase == DreamWorldPhase.Opening ? 4.5f : 3.2f;
            float yaw = sim.Phase == DreamWorldPhase.Gliding ? 3.5f : 2.0f;
            return Quaternion.Euler(pitch, yaw, 0f);
        }

        private static bool IsAtWebCrossing(DreamWorldSimulation sim)
        {
            DreamWorldPlatformSpec entrance = sim.Layout.FindCheckpoint(DreamWorldConfig.GlideCheckpointIndex - 1);
            foreach (DreamWorldPlatformSpec platform in sim.Layout.Platforms)
            {
                if (platform.Id == DreamWorldConfig.BeeWebRestPlatformId)
                {
                    entrance = platform;
                    break;
                }
            }

            DreamWorldPlatformSpec exit = sim.Layout.FindCheckpoint(DreamWorldConfig.GlideCheckpointIndex);
            return sim.X >= entrance.Left && sim.X < exit.Left;
        }
    }
}
