using System;
using System.Collections.Generic;
using YunaLegend.Dialogue.Core;
using YunaLegend.Cinematics.Core;

namespace YunaLegend.City.Core
{
    public readonly struct CatRoomPlatform
    {
        public float MinX { get; }
        public float MaxX { get; }
        public float Y { get; }

        public CatRoomPlatform(float minX, float maxX, float y)
        {
            MinX = minX;
            MaxX = maxX;
            Y = y;
        }
    }

    /// <summary>
    /// Pure deterministic 2.5D interior sequence for Casa 1 ("Sala de Brinquedo dos Gatos").
    /// Yuna walks on the foreground wooden floorboards (Y = FloorY, grounded with zero floating)
    /// to a rustic wooden ladder in her exact foreground plane (X = LadderX) and climbs rung-by-rung
    /// up into the moonlit ceiling skylight hatch.
    /// </summary>
    public sealed class CityCatRoomMiniStage
    {
        private const float MoveSpeed = 0.36f;
        private const float ClimbSpeed = 0.28f;
        private const float Gravity = -1.75f;
        private const float JumpVelocity = 0.78f;
        private const float CoyoteSeconds = 0.15f;
        private const float LadderGrabHalfWidth = 0.085f;

        private readonly IReadOnlyList<CityDialogueLine> _introLines;
        private readonly CityDialogueLine _exitLine;
        private readonly CatRoomPlatform[] _platforms;

        private float _coyoteTimer;
        private float _exitDialogueTimer;
        private float _introDialogueTimer;
        private bool _wasJumpHeld;

        public IReadOnlyList<CatRoomPlatform> Platforms => _platforms;
        public float FloorY => 0.055f;
        public float LadderX => 0.68f;
        public float ExitX => 0.68f;
        public float ExitY => 0.74f;

        public float YunaX { get; private set; }
        public float YunaY { get; private set; }
        public float VelX { get; private set; }
        public float VelY { get; private set; }
        public bool FacingRight { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsClimbingLadder { get; private set; }
        public bool IsNearLadder => Math.Abs(YunaX - LadderX) <= LadderGrabHalfWidth;
        public float WalkCycle { get; private set; }
        public float ClimbCycle { get; private set; }

        public int IntroIndex { get; private set; }
        public bool InIntro => IntroIndex < _introLines.Count;
        public bool ReachedSkylight { get; private set; }
        public bool IsComplete { get; private set; }

        public bool HasVisibleDialogue => InIntro || (ReachedSkylight && !IsComplete);

        public CityDialogueLine CurrentDialogue =>
            InIntro ? _introLines[IntroIndex] : _exitLine;

        public CityCatRoomMiniStage()
        {
            _introLines = new[]
            {
                new CityDialogueLine(
                    DialogueVoice.Yuna,
                    "Ué… aqui não tem palco! Só um monte de brinquedos de gatinho!",
                    "SALA DOS GATOS"),
                new CityDialogueLine(
                    DialogueVoice.Nanda,
                    "Ih, entramos na casa errada, Yuna! Esse não é o teatro — e a porta atrás da gente travou!"),
                new CityDialogueLine(
                    DialogueVoice.Nanda,
                    "Olha aquela escada de madeira ali! Sobe por ela até a claraboia no teto que a gente volta rapidinho pra rua!")
            };

            _exitLine = new CityDialogueLine(
                DialogueVoice.Yuna,
                "Consegui! Agora sim, vamos achar o teatro de verdade!");

            // Single clean foreground floor plane aligned with the wooden floorboards
            _platforms = new[]
            {
                new CatRoomPlatform(0.06f, 0.94f, FloorY)
            };

            Reset();
        }

        public void Reset()
        {
            YunaX = 0.22f;
            YunaY = FloorY;
            VelX = 0f;
            VelY = 0f;
            FacingRight = true;
            IsGrounded = true;
            IsClimbingLadder = false;
            WalkCycle = 0f;
            ClimbCycle = 0f;
            IntroIndex = 0;
            ReachedSkylight = false;
            IsComplete = false;
            _coyoteTimer = CoyoteSeconds;
            _exitDialogueTimer = 0f;
            _introDialogueTimer = 0f;
            _wasJumpHeld = false;
        }

        public void Step(float moveX, bool jumpPressed, bool advanceDialogue, float dt)
        {
            Step(moveX, jumpPressed ? 1f : 0f, jumpPressed, advanceDialogue, dt);
        }

        public void Step(float moveX, float moveY, bool jumpPressed, bool advanceDialogue, float dt)
        {
            if (IsComplete || dt <= 0f)
            {
                return;
            }

            if (InIntro)
            {
                _introDialogueTimer += dt;
                if (CinematicCommandController.ShouldAdvanceDialogue(CurrentDialogue.Text, _introDialogueTimer, advanceDialogue))
                {
                    IntroIndex++;
                    _introDialogueTimer = 0f;
                }
                return;
            }

            if (ReachedSkylight)
            {
                _exitDialogueTimer += dt;
                if (CinematicCommandController.ShouldAdvanceDialogue(CurrentDialogue.Text, _exitDialogueTimer, advanceDialogue))
                {
                    IsComplete = true;
                }
                return;
            }

            float clampedMoveX = Math.Max(-1f, Math.Min(1f, moveX));
            bool climbUpPressed = moveY > 0.25f || jumpPressed;
            bool climbDownPressed = moveY < -0.25f;

            // Grab foreground ladder when standing near it and pressing Up / Jump
            if (!IsClimbingLadder && IsNearLadder && climbUpPressed)
            {
                IsClimbingLadder = true;
                IsGrounded = false;
                VelX = 0f;
                VelY = 0f;
            }

            if (IsClimbingLadder)
            {
                StepLadderClimb(clampedMoveX, climbUpPressed, climbDownPressed, dt);
                return;
            }

            // Foreground floor horizontal movement
            VelX = clampedMoveX * MoveSpeed;
            if (Math.Abs(clampedMoveX) > 0.05f)
            {
                FacingRight = clampedMoveX > 0f;
                WalkCycle += Math.Abs(VelX) * dt * 22f;
            }

            // Coyote time & playful jump on the floor
            if (IsGrounded)
            {
                _coyoteTimer = CoyoteSeconds;
            }
            else
            {
                _coyoteTimer -= dt;
            }

            bool jumpEdge = jumpPressed && !_wasJumpHeld;
            _wasJumpHeld = jumpPressed;

            if (jumpEdge && _coyoteTimer > 0f && !IsNearLadder)
            {
                VelY = JumpVelocity;
                IsGrounded = false;
                _coyoteTimer = 0f;
            }

            YunaX = Math.Max(0.08f, Math.Min(0.92f, YunaX + VelX * dt));
            VelY += Gravity * dt;
            float nextY = YunaY + VelY * dt;

            if (nextY <= FloorY)
            {
                nextY = FloorY;
                VelY = 0f;
                IsGrounded = true;
            }
            else
            {
                IsGrounded = false;
            }

            YunaY = nextY;
        }

        private void StepLadderClimb(float moveX, bool climbUp, bool climbDown, float dt)
        {
            // Smoothly center Yuna onto the foreground ladder rails
            float dxLadder = LadderX - YunaX;
            float maxSlide = dt * 1.4f;
            YunaX += Math.Max(-maxSlide, Math.Min(maxSlide, dxLadder));

            float climbDir = climbUp ? 1f : (climbDown ? -1f : 0f);
            VelX = 0f;
            VelY = climbDir * ClimbSpeed;

            if (Math.Abs(climbDir) > 0.01f)
            {
                YunaY += VelY * dt;
                ClimbCycle += Math.Abs(climbDir) * dt * 6.5f;
            }

            // Dismount cleanly back onto the wooden floor when climbing down or stepping sideways at the bottom
            if (YunaY <= FloorY)
            {
                YunaY = FloorY;
                IsClimbingLadder = false;
                IsGrounded = true;
                VelY = 0f;
                return;
            }

            if (YunaY <= FloorY + 0.08f && Math.Abs(moveX) > 0.35f && !climbUp)
            {
                IsClimbingLadder = false;
                IsGrounded = false;
                VelY = 0f;
                return;
            }

            // Reached the moonlit ceiling skylight hatch!
            if (YunaY >= ExitY)
            {
                YunaY = ExitY;
                ReachedSkylight = true;
                VelX = 0f;
                VelY = 0f;
                _exitDialogueTimer = 0f;
            }
        }
    }
}
