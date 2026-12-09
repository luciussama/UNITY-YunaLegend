using System;
using System.Collections.Generic;
using YunaLegend.Dialogue.Core;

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
    /// Pure deterministic 2.5D side-scrolling mini-stage for Casa 1 ("Sala de Brinquedo dos Gatos").
    /// Coordinates are normalized to the illustrated 16:9 backdrop (X in [0..1], Y in [0..1], Y=0 bottom, Y=1 top)
    /// so every platform aligns 1:1 with the painted cat scratching towers, shelves, rope bridges, and ceiling skylight.
    /// </summary>
    public sealed class CityCatRoomMiniStage
    {
        private const float MoveSpeed = 0.36f;
        private const float Gravity = -1.65f;
        private const float JumpVelocity = 0.82f;
        private const float CoyoteSeconds = 0.15f;

        private readonly IReadOnlyList<CityDialogueLine> _introLines;
        private readonly CityDialogueLine _exitLine;
        private readonly CatRoomPlatform[] _platforms;

        private float _coyoteTimer;
        private float _exitDialogueTimer;
        private bool _wasJumpHeld;

        public IReadOnlyList<CatRoomPlatform> Platforms => _platforms;
        public float ExitX => 0.68f;
        public float ExitY => 0.76f;

        public float YunaX { get; private set; }
        public float YunaY { get; private set; }
        public float VelX { get; private set; }
        public float VelY { get; private set; }
        public bool FacingRight { get; private set; }
        public bool IsGrounded { get; private set; }
        public float WalkCycle { get; private set; }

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
                    "Olha lá em cima no teto! Se você subir pulando pelos brinquedos, a gente escapa rapidinho e volta pra rua!")
            };

            _exitLine = new CityDialogueLine(
                DialogueVoice.Yuna,
                "Consegui! Agora sim, vamos achar o teatro de verdade!");

            // Aligned directly to the painted shelves, cat towers & rope bridges of casa1_cat_toy_room.png
            _platforms = new[]
            {
                new CatRoomPlatform(0.06f, 0.94f, 0.12f), // Wooden floor
                new CatRoomPlatform(0.29f, 0.47f, 0.24f), // Cat tree lower perch
                new CatRoomPlatform(0.46f, 0.65f, 0.34f), // Center-right lower wooden shelf
                new CatRoomPlatform(0.28f, 0.47f, 0.43f), // Cat tree upper perch
                new CatRoomPlatform(0.60f, 0.88f, 0.40f), // Lower rope bridge & right cushion shelf
                new CatRoomPlatform(0.44f, 0.64f, 0.54f), // Upper-mid beam shelf
                new CatRoomPlatform(0.58f, 0.88f, 0.62f)  // Top skylight ladder deck!
            };

            Reset();
        }

        public void Reset()
        {
            YunaX = 0.18f;
            YunaY = 0.12f;
            VelX = 0f;
            VelY = 0f;
            FacingRight = true;
            IsGrounded = true;
            WalkCycle = 0f;
            IntroIndex = 0;
            ReachedSkylight = false;
            IsComplete = false;
            _coyoteTimer = CoyoteSeconds;
            _exitDialogueTimer = 0f;
            _wasJumpHeld = false;
        }

        public void Step(float moveX, bool jumpPressed, bool advanceDialogue, float dt)
        {
            if (IsComplete || dt <= 0f)
            {
                return;
            }

            if (InIntro)
            {
                if (advanceDialogue)
                {
                    IntroIndex++;
                }
                return;
            }

            if (ReachedSkylight)
            {
                _exitDialogueTimer += dt;
                if (advanceDialogue || _exitDialogueTimer >= 3.2f)
                {
                    IsComplete = true;
                }
                return;
            }

            // Horizontal movement
            float clampedMove = Math.Max(-1f, Math.Min(1f, moveX));
            VelX = clampedMove * MoveSpeed;
            if (Math.Abs(clampedMove) > 0.05f)
            {
                FacingRight = clampedMove > 0f;
                WalkCycle += Math.Abs(VelX) * dt * 22f;
            }

            // Coyote time & jump trigger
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

            if (jumpEdge && _coyoteTimer > 0f)
            {
                VelY = JumpVelocity;
                IsGrounded = false;
                _coyoteTimer = 0f;
            }

            // Integrate & resolve 1-way platforms cleanly
            float prevY = YunaY;
            YunaX = Math.Max(0.08f, Math.Min(0.92f, YunaX + VelX * dt));
            VelY += Gravity * dt;
            float nextY = YunaY + VelY * dt;

            IsGrounded = false;
            if (VelY <= 0f)
            {
                for (int i = 0; i < _platforms.Length; i++)
                {
                    CatRoomPlatform p = _platforms[i];
                    if (YunaX >= p.MinX && YunaX <= p.MaxX && prevY >= p.Y - 0.015f && nextY <= p.Y)
                    {
                        nextY = p.Y;
                        VelY = 0f;
                        IsGrounded = true;
                        break;
                    }
                }
            }

            if (nextY < 0.12f)
            {
                nextY = 0.12f;
                VelY = 0f;
                IsGrounded = true;
            }

            YunaY = nextY;

            // Check moonlit ceiling skylight hatch arrival (ladder deck at X ~ 0.68, Y >= 0.61)
            float dxExit = YunaX - ExitX;
            if (Math.Abs(dxExit) <= 0.09f && YunaY >= 0.61f)
            {
                ReachedSkylight = true;
                VelX = 0f;
                VelY = 0f;
                _exitDialogueTimer = 0f;
            }
        }
    }
}
