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
            transform.localPosition = Vector3.zero;

            var input = new DarkRoomYunaRigInput(
                isGrounded: player.IsGrounded,
                autoRunActive: player.AutoRunActive,
                showIdle: showIdle,
                isDead: player.IsDead,
                isStumbling: player.IsStumbling,
                stumbleDelayRemaining: player.StumbleDelayRemaining,
                stumblePoseAmount: player.StumblePoseAmount,
                isCinematicFalling: player.IsCinematicFalling,
                velocityX: player.Velocity.x,
                velocityY: player.Velocity.y,
                runDirection: player.RunDirection,
                gaitPhase: player.GaitPhase);

            DarkRoomYunaRigCommand cmd = DarkRoomYunaRigState.Evaluate(input);
            CurrentMotion = cmd.Motion;

            // Preserve the mandatory 80 ms local pause freeze during yielding furniture impact.
            if (cmd.FreezePose)
            {
                return;
            }

            PicnicYunaRigPose pose = BuildPicnicPose(cmd);
            if (cinematicOverride)
            {
                pose = ApplyCinematicOverride(pose);
            }

            rigView.ApplyPose(
                pose,
                facing: cmd.Facing,
                alpha: 1f,
                deltaTime: deltaTime,
                extraTiltDeg: cmd.ExtraTiltDeg,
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
