using System;

namespace YunaLegend.FlowerHouse.Core
{
    public enum FlowerHouseYunaAnimClip
    {
        Idle = 0,
        Walk = 1,
        Admire = 2
    }

    /// <summary>
    /// Frame-by-frame 2D sprite animation state for Yuna (Legend of Mana style — zero cutout limb rotation).
    /// </summary>
    public readonly struct FlowerHouseYunaAnimFrame
    {
        public readonly FlowerHouseYunaAnimClip Clip;
        public readonly FlowerHouseFacingDirection Facing;
        public readonly int FrameIndex;
        public readonly bool FlipHorizontal;
        public readonly float SubtleHopY;
        public readonly float ShadowScale;

        public FlowerHouseYunaAnimFrame(
            FlowerHouseYunaAnimClip clip,
            FlowerHouseFacingDirection facing,
            int frameIndex,
            bool flipHorizontal,
            float subtleHopY,
            float shadowScale)
        {
            Clip = clip;
            Facing = facing;
            FrameIndex = frameIndex;
            FlipHorizontal = flipHorizontal;
            SubtleHopY = subtleHopY;
            ShadowScale = shadowScale;
        }
    }

    /// <summary>
    /// Pure C# frame-by-frame animator for 5-year-old Yuna in "A Casa de Flores".
    /// Selects the cohesive hand-drawn sprite frame across 4 directions (Down, Up, Right, Left)
    /// and the dedicated joyful flower-admiring animation loop.
    /// </summary>
    public static class FlowerHouseYunaRigState
    {
        public const int FramesPerStrip = 8;

        public static FlowerHouseFacingDirection ResolveFacing(
            float moveX,
            float moveZ,
            FlowerHouseFacingDirection currentFacing)
        {
            float absX = Math.Abs(moveX);
            float absZ = Math.Abs(moveZ);
            if (absX < 0.08f && absZ < 0.08f)
            {
                return currentFacing;
            }

            bool currentlyHorizontal = currentFacing == FlowerHouseFacingDirection.Left
                || currentFacing == FlowerHouseFacingDirection.Right;

            float horizontalBias = currentlyHorizontal ? 1.15f : 0.87f;
            if (absX * horizontalBias >= absZ)
            {
                return moveX >= 0f ? FlowerHouseFacingDirection.Right : FlowerHouseFacingDirection.Left;
            }

            return moveZ >= 0f ? FlowerHouseFacingDirection.Up : FlowerHouseFacingDirection.Down;
        }

        public static FlowerHouseYunaAnimFrame EvaluateFrame(
            FlowerHouseFacingDirection facing,
            float skipCycle,
            float normalizedSpeed,
            GirlHerdingState herdingState,
            bool isAdmiring,
            float elapsedSeconds,
            bool faceTargetLeftWhenAdmiring = false)
        {
            float speed = normalizedSpeed < 0f ? 0f : (normalizedSpeed > 1f ? 1f : normalizedSpeed);

            if (isAdmiring)
            {
                // Dedicated 8-frame hand-drawn joyful flower-admiring loop (~9.5 FPS silky smooth)
                int frame = Math.Abs((int)Math.Floor(elapsedSeconds * 9.5f)) % FramesPerStrip;
                // Frames 4..6 are the joyful launch/peak-jump/landing arc -> subtle ground shadow shrink!
                float hopY = frame == 5 ? 0.08f : (frame == 4 || frame == 6 ? 0.03f : 0f);
                float shadowScale = frame == 5 ? 0.82f : (frame == 4 || frame == 6 ? 0.91f : 1.0f);
                return new FlowerHouseYunaAnimFrame(
                    FlowerHouseYunaAnimClip.Admire,
                    facing,
                    frame,
                    flipHorizontal: faceTargetLeftWhenAdmiring,
                    subtleHopY: hopY,
                    shadowScale: shadowScale);
            }

            bool flipWalk = facing == FlowerHouseFacingDirection.Left;

            if (speed < 0.06f)
            {
                return new FlowerHouseYunaAnimFrame(
                    FlowerHouseYunaAnimClip.Idle,
                    facing,
                    frameIndex: 2,
                    flipHorizontal: flipWalk,
                    subtleHopY: 0f,
                    shadowScale: 1.0f);
            }

            // Advance smoothly through all 8 hand-drawn walk/skip frames synchronized to ground stride (~10-12 FPS)
            float framesPerCycle = FramesPerStrip / (float)(Math.PI * 2.0);
            int walkFrame = Math.Abs((int)Math.Floor(skipCycle * framesPerCycle * 1.45f)) % FramesPerStrip;

            // Gentle buoyant hop on passing/high frames (2, 3, 6, 7) when skipping
            bool isSkip = herdingState == GirlHerdingState.FollowingFairy;
            bool isHighFrame = walkFrame == 2 || walkFrame == 3 || walkFrame == 6 || walkFrame == 7;
            float walkHop = isSkip && isHighFrame ? 0.055f * speed : 0.015f * speed;
            float walkShadow = 1.0f - walkHop * 1.4f;

            return new FlowerHouseYunaAnimFrame(
                FlowerHouseYunaAnimClip.Walk,
                facing,
                walkFrame,
                flipHorizontal: flipWalk,
                subtleHopY: walkHop,
                shadowScale: walkShadow);
        }
    }
}
