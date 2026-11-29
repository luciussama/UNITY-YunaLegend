using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.DarkRoom;
using YunaLegend.Illustrated25D;
using YunaLegend.Picnic.Core;
using YunaLegend.Picnic.Runtime;

namespace YunaLegend.YunaIllustration
{
    /// <summary>
    /// Thin Runtime adapter that drives the unified 16-joint 2D skeletal rig (<see cref="PicnicYunaRigView"/>)
    /// from Stage 1's 3D <see cref="Yuna25DPlayerController"/> without touching physics or colliders.
    /// </summary>
    [DefaultExecutionOrder(235)]
    public sealed class DarkRoomYunaRigAdapter : MonoBehaviour
    {
        private Yuna25DPlayerController player;
        private PicnicYunaRigView rigView;
        private readonly List<Renderer> visibleRenderers = new List<Renderer>(10);
        private readonly HashSet<Renderer> rigRendererSet = new HashSet<Renderer>();

        private bool isInstalled;
        private bool isVisible = true;
        private bool showIdle;
        private float clock;
        private float worldScale = DarkRoomYunaRigState.DarkRoomRigWorldScale;
        private bool hasLastPlayerX;
        private float lastPlayerX;
        private float accumulatedStrideWorld;
        private float smoothedLookPitchDeg;
        private float smoothedGroundedDropY;
        private float smoothedGroundSlopeDeg;
        private CharacterController playerCharacterController;
        private DarkRoomPlatformMarker[] cachedPlatforms;

        private bool cinematicOverride;
        private float overrideLean;
        private float overrideHeadTilt;
        private float overrideSquashX = 1f;
        private float overrideSquashY = 1f;

        public bool IsInstalled => isInstalled;
        public bool IsVisible => isVisible;
        public DarkRoomYunaMotionKind CurrentMotion { get; private set; } = DarkRoomYunaMotionKind.Idle;
        public IReadOnlyList<Renderer> VisibleRenderers => visibleRenderers;

        public bool OwnsRenderer(Renderer renderer)
        {
            return renderer != null && rigRendererSet.Contains(renderer);
        }

        public const string DarkRoomResourceRoot = "DarkRoom/YunaRig2D/";

        public bool TryInstall(
            Yuna25DPlayerController targetPlayer,
            int baseSortingOrder = 60,
            float scale = DarkRoomYunaRigState.DarkRoomRigWorldScale)
        {
            if (isInstalled)
            {
                return true;
            }

            if (targetPlayer == null)
            {
                return false;
            }

            player = targetPlayer;
            worldScale = scale;
            transform.SetParent(player.transform, false);
            transform.localPosition = Vector3.zero;
            transform.localScale = Vector3.one * worldScale;

            rigView = gameObject.AddComponent<PicnicYunaRigView>();
            if (!rigView.TryBuild(baseSortingOrder, DarkRoomResourceRoot, singlePonytail: true))
            {
                Destroy(rigView);
                rigView = null;
                return false;
            }

            visibleRenderers.Clear();
            rigRendererSet.Clear();

            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null)
                {
                    continue;
                }

                rigRendererSet.Add(r);

                // Stage 1 uses 2D penumbra lighting (PenumbraLightingT054) with no 3D directional light;
                // disable ShadowsOnly twin casters so they never interfere with penumbra binding or counts.
                if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                {
                    r.enabled = false;
                    r.gameObject.SetActive(false);
                    continue;
                }

                visibleRenderers.Add(r);
            }

            isInstalled = visibleRenderers.Count > 0;
            if (isInstalled)
            {
                ApplyCurrentPose(0f);
            }

            return isInstalled;
        }

        public void SetShowIdle(bool idle)
        {
            showIdle = idle;
        }

        public void SetVisible(bool visible)
        {
            isVisible = visible;
            for (int i = 0; i < visibleRenderers.Count; i++)
            {
                if (visibleRenderers[i] != null)
                {
                    visibleRenderers[i].enabled = visible;
                }
            }
        }

        public void SetCinematicOverride(
            bool active,
            float lean = 0f,
            float headTilt = 0f,
            float squashX = 1f,
            float squashY = 1f)
        {
            cinematicOverride = active;
            overrideLean = lean;
            overrideHeadTilt = headTilt;
            overrideSquashX = squashX;
            overrideSquashY = squashY;
        }

        public void EvaluateAt(float seconds)
        {
            clock = seconds;
            ApplyCurrentPose(0f);
        }

        private void LateUpdate()
        {
            if (!isInstalled || player == null || rigView == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            clock += dt;
            ApplyCurrentPose(dt);
        }

        public void ApplyCurrentPose(float deltaTime)
        {
            if (!isInstalled || player == null || rigView == null)
            {
                return;
            }

            // Counter-rotate against the 3D CharacterController's +/-90 deg yaw so the 2D rig faces the camera.
            transform.localRotation = Quaternion.AngleAxis(-player.transform.eulerAngles.y, Vector3.up);

            // Compensate CharacterController.skinWidth (0.08m) + 4px PNG sole padding (~0.006m) when grounded
            // so Yuna's shoes sit flush on every platform surface (0..37 + floor) and align with diagonal slopes.
            float targetDropY = ResolveGroundedSoleDropY(out float targetSlopeDeg);
            if (deltaTime > 0f && deltaTime < 0.25f)
            {
                float dropBlend = 1f - Mathf.Exp(-24f * deltaTime);
                smoothedGroundedDropY = Mathf.Lerp(smoothedGroundedDropY, targetDropY, dropBlend);
                float slopeBlend = 1f - Mathf.Exp(-14f * deltaTime);
                smoothedGroundSlopeDeg = Mathf.Lerp(smoothedGroundSlopeDeg, targetSlopeDeg, slopeBlend);
            }
            else
            {
                smoothedGroundedDropY = targetDropY;
                smoothedGroundSlopeDeg = targetSlopeDeg;
            }
            transform.localPosition = new Vector3(0f, smoothedGroundedDropY, 0f);

            // Tie stride phase strictly to actual grounded horizontal displacement so feet never slide
            // and legs only step while the character is genuinely advancing on the ground.
            float currentX = player.transform.position.x;
            if (!hasLastPlayerX || player.IsDead)
            {
                lastPlayerX = currentX;
                hasLastPlayerX = true;
                if (player.IsDead)
                {
                    accumulatedStrideWorld = 0f;
                }
            }
            else
            {
                float stepDx = Mathf.Abs(currentX - lastPlayerX);
                lastPlayerX = currentX;
                if (stepDx > 1.5f)
                {
                    // Reset cleanly on respawn/retry teleport
                    accumulatedStrideWorld = 0f;
                }
                else if (player.IsGrounded && !player.IsLandingStabilizing && !player.IsStumbling && stepDx > 0.0005f)
                {
                    accumulatedStrideWorld += stepDx;
                }
            }

            float lockedStridePhase = Mathf.Repeat(
                accumulatedStrideWorld / DarkRoomYunaRigState.StrideWorldUnitsPerCycle,
                1f);

            var input = new DarkRoomYunaRigInput(
                isGrounded: player.IsGrounded,
                autoRunActive: player.AutoRunActive && !player.IsLandingStabilizing,
                showIdle: showIdle,
                isDead: player.IsDead,
                isStumbling: player.IsStumbling,
                stumbleDelayRemaining: player.StumbleDelayRemaining,
                stumblePoseAmount: player.StumblePoseAmount,
                isCinematicFalling: player.IsCinematicFalling,
                velocityX: player.IsLandingStabilizing ? 0f : player.Velocity.x,
                velocityY: player.Velocity.y,
                runDirection: player.RunDirection,
                gaitPhase: lockedStridePhase);

            DarkRoomYunaRigCommand cmd = DarkRoomYunaRigState.Evaluate(input);
            CurrentMotion = cmd.Motion;

            // Preserve the mandatory 80 ms local pause freeze during yielding furniture impact.
            if (cmd.FreezePose)
            {
                return;
            }

            PicnicYunaRigPose pose = BuildPicnicPose(cmd);
            if (cmd.Motion == DarkRoomYunaMotionKind.Run)
            {
                float targetPitch = ResolveNextPlatformLookPitchDeg();
                if (deltaTime > 0f && deltaTime < 0.25f)
                {
                    float blend = 1f - Mathf.Exp(-12f * deltaTime);
                    smoothedLookPitchDeg = Mathf.Lerp(smoothedLookPitchDeg, targetPitch, blend);
                }
                else
                {
                    smoothedLookPitchDeg = targetPitch;
                }

                pose = ApplyRunLookAtPitch(pose, smoothedLookPitchDeg);
            }

            if (cinematicOverride)
            {
                pose = ApplyCinematicOverride(pose);
            }

            rigView.ApplyPose(
                pose,
                facing: cmd.Facing,
                alpha: 1f,
                deltaTime: deltaTime,
                extraTiltDeg: cmd.ExtraTiltDeg + smoothedGroundSlopeDeg * 0.55f,
                extraBounceY: cmd.ExtraBounceY,
                onGround: cmd.OnGround);
        }

        private PicnicYunaRigPose BuildPicnicPose(DarkRoomYunaRigCommand cmd)
        {
            float stridePx = cmd.StridePhase * PicnicYunaRigState.StridePixelsPerCycle;

            switch (cmd.Motion)
            {
                case DarkRoomYunaMotionKind.Dead:
                    return PicnicYunaRigState.Evaluate(
                        onGround: true,
                        vx: 0f,
                        vy: 0f,
                        terrain: PicnicTerrain.Wood,
                        discomfort: 0f,
                        time: clock,
                        hasBalancePose: false,
                        isPanic: true,
                        hurtRemaining: 1f);

                case DarkRoomYunaMotionKind.Stumble:
                    return PicnicYunaRigState.Evaluate(
                        onGround: true,
                        vx: Mathf.Max(140f, cmd.HorizontalSpeedPx),
                        vy: 0f,
                        terrain: PicnicTerrain.Gravel,
                        discomfort: 0.85f,
                        time: clock,
                        hasBalancePose: false,
                        isPanic: false,
                        hurtRemaining: 0f,
                        strideDistancePx: stridePx);

                case DarkRoomYunaMotionKind.JumpRise:
                case DarkRoomYunaMotionKind.JumpApex:
                case DarkRoomYunaMotionKind.Fall:
                    return PicnicYunaRigState.Evaluate(
                        onGround: false,
                        vx: cmd.HorizontalSpeedPx,
                        vy: cmd.VerticalVelocityPx,
                        terrain: PicnicTerrain.Wood,
                        discomfort: 0f,
                        time: clock,
                        hasBalancePose: false,
                        isPanic: false,
                        hurtRemaining: 0f);

                case DarkRoomYunaMotionKind.Run:
                    return PicnicYunaRigState.Evaluate(
                        onGround: true,
                        vx: cmd.HorizontalSpeedPx,
                        vy: 0f,
                        terrain: PicnicTerrain.Wood,
                        discomfort: 0f,
                        time: clock,
                        hasBalancePose: false,
                        isPanic: false,
                        hurtRemaining: 0f,
                        strideDistancePx: stridePx);

                case DarkRoomYunaMotionKind.Idle:
                default:
                    return PicnicYunaRigState.Evaluate(
                        onGround: true,
                        vx: 0f,
                        vy: 0f,
                        terrain: PicnicTerrain.Wood,
                        discomfort: 0f,
                        time: clock,
                        hasBalancePose: false,
                        isPanic: false,
                        hurtRemaining: 0f);
            }
        }

        private float ResolveGroundedSoleDropY(out float slopeDegrees)
        {
            slopeDegrees = 0f;
            if (player == null || !player.IsGrounded)
            {
                return 0f;
            }

            const float solePngPaddingWorld = 0.006f;
            var ray = new Ray(player.transform.position + Vector3.up * 0.40f, Vector3.down);
            if (Physics.Raycast(ray, out RaycastHit hit, 0.85f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y > 0.5f)
                {
                    slopeDegrees = Mathf.Clamp(Mathf.Atan2(-hit.normal.x, hit.normal.y) * Mathf.Rad2Deg, -16f, 16f);
                }

                float gap = player.transform.position.y - hit.point.y;
                if (gap >= 0f && gap <= 0.14f)
                {
                    return -(gap + solePngPaddingWorld);
                }
            }

            if (playerCharacterController == null)
            {
                playerCharacterController = player.GetComponent<CharacterController>();
            }

            float skin = playerCharacterController != null ? playerCharacterController.skinWidth : 0.08f;
            return -(skin + solePngPaddingWorld);
        }

        private float ResolveNextPlatformLookPitchDeg()
        {
            if (player == null)
            {
                return 2f;
            }

            if (cachedPlatforms == null || cachedPlatforms.Length == 0)
            {
                cachedPlatforms = FindObjectsByType<DarkRoomPlatformMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            }

            float dir = player.RunDirection >= 0f ? 1f : -1f;
            int nextIndex = player.CurrentSupportIndex < 0
                ? (dir > 0f ? 0 : 22)
                : player.CurrentSupportIndex + 1;

            if (cachedPlatforms != null)
            {
                for (int i = 0; i < cachedPlatforms.Length; i++)
                {
                    DarkRoomPlatformMarker marker = cachedPlatforms[i];
                    if (marker == null || !marker.gameObject.activeInHierarchy || marker.spec.index != nextIndex)
                    {
                        continue;
                    }

                    Vector3 target = marker.GetLandingPoint(dir, 0.12f);
                    float forwardDist = (target.x - player.transform.position.x) * dir;
                    float eyeY = player.transform.position.y + 0.95f;
                    float verticalDelta = target.y - eyeY;
                    return DarkRoomYunaRigState.ComputeLookAtPlatformHeadTiltDeg(forwardDist, verticalDelta);
                }
            }

            return 2f;
        }

        private static PicnicYunaRigPose ApplyRunLookAtPitch(PicnicYunaRigPose basePose, float lookPitchDeg)
        {
            // Counter torso lean + chest bend so the head faces directly at the next platform ahead.
            float compensatedHeadTilt = -basePose.TorsoLeanDeg - (basePose.ChestBendDeg * 0.72f) + lookPitchDeg;
            return new PicnicYunaRigPose(
                basePose.Motion,
                basePose.HipsBobY,
                basePose.TorsoLeanDeg,
                basePose.ChestBendDeg,
                basePose.SkirtSwayDeg,
                basePose.SkirtFlare,
                compensatedHeadTilt,
                basePose.FrontPigtailDeg,
                basePose.FrontPigtailTipDeg,
                basePose.BackPigtailDeg,
                basePose.BackPigtailTipDeg,
                basePose.FrontLegDeg,
                basePose.FrontKneeDeg,
                basePose.FrontAnkleDeg,
                basePose.BackLegDeg,
                basePose.BackKneeDeg,
                basePose.BackAnkleDeg,
                basePose.FrontArmDeg,
                basePose.FrontElbowDeg,
                basePose.BackArmDeg,
                basePose.BackElbowDeg,
                basePose.ScaleX,
                basePose.ScaleY,
                basePose.Expression);
        }

        private PicnicYunaRigPose ApplyCinematicOverride(PicnicYunaRigPose basePose)
        {
            return new PicnicYunaRigPose(
                basePose.Motion,
                basePose.HipsBobY,
                basePose.TorsoLeanDeg - overrideLean,
                basePose.ChestBendDeg,
                basePose.SkirtSwayDeg,
                basePose.SkirtFlare,
                basePose.HeadTiltDeg + overrideHeadTilt,
                basePose.FrontPigtailDeg,
                basePose.FrontPigtailTipDeg,
                basePose.BackPigtailDeg,
                basePose.BackPigtailTipDeg,
                basePose.FrontLegDeg,
                basePose.FrontKneeDeg,
                basePose.FrontAnkleDeg,
                basePose.BackLegDeg,
                basePose.BackKneeDeg,
                basePose.BackAnkleDeg,
                basePose.FrontArmDeg,
                basePose.FrontElbowDeg,
                basePose.BackArmDeg,
                basePose.BackElbowDeg,
                basePose.ScaleX * overrideSquashX,
                basePose.ScaleY * overrideSquashY,
                basePose.Expression);
        }
    }
}
