using UnityEngine;
using UnityEngine.InputSystem;

namespace YunaLegend.Theatre.Runtime
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public sealed class TheatrePlayerController : MonoBehaviour
    {
        private const float JumpBufferDuration = 0.12f;
        private const float FallRespawnY = -4f;

        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float jumpVelocity = 11f;
        [SerializeField] private float groundCheckRadius = 0.12f;
        [SerializeField] private float groundOffsetY = -0.85f;
        [SerializeField] private Vector3 respawnPoint = new Vector3(-10.6f, 1.0f, 0f);

        private Rigidbody2D body;
        private CapsuleCollider2D capsule;
        private float baseScaleX = 1f;
        private float externalMoveInput;
        private float keyboardMoveInput;
        private float jumpBufferTimer;

        public bool IsGrounded { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            capsule = GetComponent<CapsuleCollider2D>();

            body.gravityScale = 3f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            float absX = Mathf.Abs(transform.localScale.x);
            baseScaleX = absX > 0.0001f ? absX : 1f;
        }

        public void SetMoveInput(float axis)
        {
            externalMoveInput = Mathf.Clamp(axis, -1f, 1f);
        }

        public void PressJump()
        {
            jumpBufferTimer = JumpBufferDuration;
        }

        private void Update()
        {
            if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);
            }

            SampleKeyboardInput();

            float axis = GetEffectiveMoveAxis();
            if (Mathf.Abs(axis) > 0.01f)
            {
                Vector3 scale = transform.localScale;
                scale.x = baseScaleX * Mathf.Sign(axis);
                transform.localScale = scale;
            }
        }

        private void FixedUpdate()
        {
            if (transform.position.y < FallRespawnY)
            {
                transform.position = respawnPoint;
                body.linearVelocity = Vector2.zero;
                jumpBufferTimer = 0f;
                IsGrounded = false;
                return;
            }

            IsGrounded = CheckGrounded();

            float axis = GetEffectiveMoveAxis();
            float vy = body.linearVelocity.y;

            if (jumpBufferTimer > 0f && IsGrounded)
            {
                vy = jumpVelocity;
                jumpBufferTimer = 0f;
                IsGrounded = false;
            }

            body.linearVelocity = new Vector2(axis * moveSpeed, vy);
        }

        private float GetEffectiveMoveAxis()
        {
            return Mathf.Clamp(externalMoveInput + keyboardMoveInput, -1f, 1f);
        }

        private void SampleKeyboardInput()
        {
            float kb = 0f;
            bool jumpPressed = false;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed)
                {
                    kb -= 1f;
                }

                if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed)
                {
                    kb += 1f;
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    jumpPressed = true;
                }
            }
            else
            {
                if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A))
                {
                    kb -= 1f;
                }

                if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D))
                {
                    kb += 1f;
                }

                if (Input.GetKeyDown(KeyCode.Space))
                {
                    jumpPressed = true;
                }
            }

            keyboardMoveInput = Mathf.Clamp(kb, -1f, 1f);

            if (jumpPressed)
            {
                PressJump();
            }
        }

        private bool CheckGrounded()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(0f, groundOffsetY);
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, groundCheckRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit != null && hit != capsule && !hit.isTrigger)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
