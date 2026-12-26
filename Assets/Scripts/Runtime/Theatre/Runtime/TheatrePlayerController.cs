using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using YunaLegend.Picnic.Core;
using YunaLegend.Picnic.Runtime;
using YunaLegend.Qa.Runtime;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public sealed class TheatrePlayerController : MonoBehaviour
    {
        public const string TheatreRigResourceRoot = "Theatre/YunaRig2D/";

        private const int DefaultRigSortingOrder = 10;
        private const float JumpBufferDuration = 0.12f;
        private const float FallRespawnY = -4f;
        private const float HorizontalWorldToPx = 40.3846f;
        private const float VerticalWorldToPx = 42f;
        private const float StrideWorldUnitsPerCycle = 1.85f;
        private const float RunVelocityThreshold = 0.12f;
        private const float RunHeadLookPitchDeg = 2f;

        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float jumpVelocity = 11f;
        [SerializeField] private float groundCheckRadius = 0.12f;
        [SerializeField] private float groundOffsetY = -0.70f;
        [SerializeField] private Vector3 respawnPoint = new Vector3(-10.6f, 1.0f, 0f);
        [SerializeField] private PicnicYunaRigView rigView;
        [SerializeField] private TheatreCurtainPoseView curtainPose;
        [SerializeField] private string rigResourceRoot = TheatreRigResourceRoot;
        [SerializeField] private TheatreActOneController actOne;
        [SerializeField] private Collider2D[] routeSupports = new Collider2D[0];
        private bool routeSupportsIgnored;

        private Rigidbody2D body;
        private CapsuleCollider2D capsule;
        private float baseScaleX = 1f;
        private Vector3 rigRestLocalPosition;
        private bool hasRigRestLocalPosition;
        private float externalMoveInput;
        private float keyboardMoveInput;
        private float qaMoveInput;
        private float jumpBufferTimer;
        private float jumpTargetX;
        private float jumpHorizontalSpeed;
        private bool launchFromMovingSupport;
        private float rideBaseY;
        private bool curtainEntryPending;
        private float curtainEntryElapsed;
        private bool curtainSliding;
        private float curtainSettleElapsed;
        private Vector2 curtainSettleFrom;
        private const float CurtainSettleSeconds = 0.22f;
        public bool CurtainSlideStarted { get; private set; }
        public bool CurtainSlideCompleted { get; private set; }
        public bool CurtainLandingReady => CurtainSlideCompleted && curtainSettleElapsed >= CurtainSettleSeconds + 0.18f;
        public float CurtainSlideDurationSeconds => actOne != null ? actOne.Machine.SlidingElapsedSeconds : 0f;
        private bool sliding;
        private Vector2 slideFrom;
        private Vector2 slideTo;
        private float slideElapsed;
        private bool wasGrounded;
        private bool suppressCheckpointLanding;
        private readonly ContactPoint2D[] supportContacts = new ContactPoint2D[16];

        public event System.Action<bool> Landed;
        public event System.Action JumpInput;
        public TheatreActOneController ActOne => actOne;
        private int facing = 1;
        private float animClock;
        private bool hasLastX;
        private float lastX;
        private float accumulatedStrideWorld;
        private TheatreActOneQaPilot qaPilot;

        public bool IsGrounded { get; private set; }

        public bool IsGroundedOnStageFloor { get; private set; }

        public bool IsGroundedOnFurniture { get; private set; }

        public float ExternalMoveInput
        {
            get { return externalMoveInput; }
        }

        public bool HasPendingJump
        {
            get { return jumpBufferTimer > 0f; }
        }

        public PicnicYunaRigView RigView
        {
            get { return rigView; }
        }

        public string RigResourceRoot
        {
            get { return rigResourceRoot; }
        }

        public PicnicYunaMotionKind CurrentRigMotion { get; private set; } = PicnicYunaMotionKind.Idle;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            capsule = GetComponent<CapsuleCollider2D>();

            body.gravityScale = TheatreRhythmRules.Gravity / Mathf.Abs(Physics2D.gravity.y);
            jumpVelocity = TheatreRhythmRules.JumpVelocity;
            moveSpeed = TheatreRhythmRules.MoveSpeed;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            float absX = Mathf.Abs(transform.localScale.x);
            baseScaleX = absX > 0.0001f ? absX : 1f;

            IsGrounded = CheckGrounded();
            EnsureRigReady();
            if (rigView != null)
            {
                rigRestLocalPosition = rigView.transform.localPosition;
                hasRigRestLocalPosition = true;
            }
            UpdateRigPose(0f);
        }

        public void SetMoveInput(float axis)
        {
            externalMoveInput = 0f;
        }

        public void PressJump()
        {
            if (YunaLegend.Presentation.NarrativeCommandInput.GameplayInputBlocked)
            {
                return;
            }
            JumpInput?.Invoke();
        }

        public void ExecuteRhythmJump()
        {
            int destination = actOne != null ? actOne.Machine.JumpCount : TheatreRhythmRoute.NextIndex(transform.position.x);
            launchFromMovingSupport = actOne != null && TheatreRhythmRoute.IsMoving(destination - 1);
            jumpTargetX = TheatreRhythmRoute.X(destination);
            curtainEntryPending = actOne != null && TheatreCurtainSlide.IsEntry(destination);
            curtainEntryElapsed = 0f;
            if (actOne != null && TheatreRhythmRoute.IsRopeDestination(destination))
            {
                sliding = true;
                slideFrom = transform.position;
                slideTo = new Vector2(jumpTargetX, transform.position.y
                    + TheatreRhythmRoute.Top(destination) - TheatreRhythmRoute.Top(destination - 1));
                slideElapsed = 0f;
                jumpBufferTimer = 0f;
                IsGrounded = false;
                wasGrounded = false;
                IsGroundedOnFurniture = false;
                IsGroundedOnStageFloor = false;
                WebQaRuntime.LogEvent("theatre_act1_rope_slide", "destination=" + destination);
                return;
            }
            jumpHorizontalSpeed = (jumpTargetX - transform.position.x) / (float)TheatreRhythmRules.FlightSeconds;
            jumpBufferTimer = (float)TheatreRhythmRules.FlightSeconds + JumpBufferDuration;
        }

        public void TeleportToCheckpoint(Vector3 targetPosition)
        {
            SetRouteSupportsIgnored(false);
            transform.position = targetPosition;
            if (body != null)
            {
                body.position = targetPosition;
                body.linearVelocity = Vector2.zero;
            }

            curtainEntryPending = false;
            curtainSliding = false;
            CurtainSlideCompleted = false;
            if (capsule == null)
            {
                capsule = GetComponent<CapsuleCollider2D>();
            }
            capsule.enabled = true;
            sliding = false;
            launchFromMovingSupport = false;
            rideBaseY = targetPosition.y;
            jumpBufferTimer = 0f;
            accumulatedStrideWorld = 0f;
            hasLastX = false;
            facing = 1;
            qaPilot?.Reset();

            IsGrounded = CheckGrounded();
            wasGrounded = true;
            suppressCheckpointLanding = true;
            UpdateRigPose(0f);
        }

        public void TeleportToStageFall(Vector3 targetPosition)
        {
            SetRouteSupportsIgnored(false);
            curtainEntryPending = false;
            curtainSliding = false;
            CurtainSlideCompleted = false;
            if (capsule == null)
            {
                capsule = GetComponent<CapsuleCollider2D>();
            }
            capsule.enabled = true;
            sliding = false;
            launchFromMovingSupport = false;
            transform.position = targetPosition;
            if (body != null)
            {
                body.position = targetPosition;
                body.linearVelocity = Vector2.zero;
            }
            jumpBufferTimer = 0f;
            accumulatedStrideWorld = 0f;
            hasLastX = false;
            facing = 1;
            qaPilot?.Reset();
            IsGrounded = false;
            IsGroundedOnFurniture = false;
            IsGroundedOnStageFloor = false;
            suppressCheckpointLanding = false;
            wasGrounded = false;
            UpdateRigPose(0f);
        }

        public static string NormalizeResourceRoot(string root)
        {
            string value = string.IsNullOrWhiteSpace(root) ? TheatreRigResourceRoot : root.Trim();
            return value.EndsWith("/") ? value : value + "/";
        }

        public bool EnsureRigReady()
        {
            if (rigView == null)
            {
                rigView = GetComponentInChildren<PicnicYunaRigView>();
            }

            if (rigView == null)
            {
                return false;
            }

            Animator animator = rigView.GetComponent<Animator>();
            if (animator != null)
            {
                animator.enabled = false;
            }

            if (!rigView.IsBuilt)
            {
                for (int i = rigView.transform.childCount - 1; i >= 0; i--)
                {
                    GameObject staleChild = rigView.transform.GetChild(i).gameObject;
                    staleChild.SetActive(false);
                    if (Application.isPlaying)
                    {
                        Destroy(staleChild);
                    }
                }

                string normalizedRoot = NormalizeResourceRoot(rigResourceRoot);
                if (!rigView.TryBuild(DefaultRigSortingOrder, normalizedRoot, singlePonytail: true))
                {
                    return false;
                }

                Renderer[] renderers = rigView.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null)
                    {
                        continue;
                    }

                    if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                    {
                        r.enabled = false;
                        r.gameObject.SetActive(false);
                        continue;
                    }

                    var sr = r as SpriteRenderer;
                    if (sr != null && sr.sprite != null && sr.sprite.texture != null)
                    {
                        Shader spriteShader = Shader.Find("Sprites/Default");
                        if (spriteShader != null)
                        {
                            var headMat = new Material(spriteShader)
                            {
                                name = "TheatreRigHead_Mat",
                                mainTexture = sr.sprite.texture
                            };
                            sr.sharedMaterial = headMat;
                        }
                    }
                }
            }

            return rigView.IsBuilt;
        }

        private void Update()
        {
            if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);
            }

            SampleKeyboardInput();
            SampleQaAutoPlay(Time.deltaTime);

            float axis = GetEffectiveMoveAxis();
            if (Mathf.Abs(axis) > 0.01f)
            {
                facing = axis < 0f ? -1 : 1;

                if (rigView == null)
                {
                    Vector3 scale = transform.localScale;
                    scale.x = baseScaleX * facing;
                    transform.localScale = scale;
                }
            }
        }

        private void FixedUpdate()
        {
            if (actOne != null && actOne.State == TheatreActOneState.Sliding)
            {
                AdvanceCurtain();
                return;
            }
            if (CurtainSlideCompleted)
            {
                SettleCurtainLanding();
                return;
            }
            if (curtainEntryPending && actOne != null && actOne.State == TheatreActOneState.Traversal)
            {
                curtainEntryElapsed += Time.fixedDeltaTime;
                if (curtainEntryElapsed >= TheatreRhythmRules.FlightSeconds)
                {
                    curtainEntryPending = false;
                    jumpBufferTimer = 0f;
                    actOne.Machine.ReportJumpLanded();
                    body.gravityScale = 0f;
                    body.linearVelocity = Vector2.zero;
                    var entry = TheatreCurtainSlide.Sample(0f);
                    body.position = new Vector2(entry.X, entry.Y - 0.55f);
                    return;
                }
            }
            if (sliding)
            {
                if (actOne != null && actOne.State == TheatreActOneState.Traversal)
                {
                    AdvanceSlide();
                    return;
                }
                sliding = false;
            }
            if (transform.position.y < FallRespawnY)
            {
                if (actOne != null && actOne.State == TheatreActOneState.Traversal)
                {
                    Landed?.Invoke(true);
                }
                return;
            }

            SetRouteSupportsIgnored(actOne != null && !actOne.Machine.RouteSupportsEnabled);
            IsGrounded = CheckGrounded();
            if (IsGrounded && !wasGrounded)
            {
                if (actOne != null && actOne.State == TheatreActOneState.Traversal && IsGroundedOnFurniture && actOne.Machine.JumpInProgress)
                {
                    body.position = new Vector2(jumpTargetX, body.position.y);
                    body.linearVelocity = Vector2.zero;
                    rideBaseY = body.position.y - TheatreMovingSupport.OffsetAt(
                        actOne.Machine.JumpCount, actOne.Clock, actOne.MusicTimeSeconds);
                    actOne.Machine.ReportJumpLanded();
                }
                if (!suppressCheckpointLanding)
                {
                    Landed?.Invoke(IsGroundedOnStageFloor);
                }
            }
            if (IsGrounded)
            {
                suppressCheckpointLanding = false;
            }
            wasGrounded = IsGrounded;
            if (actOne != null && (actOne.Machine.IsWaiting || (actOne.State != TheatreActOneState.Traversal && actOne.State != TheatreActOneState.Falling)))
            {
                body.gravityScale = 0f;
                body.linearVelocity = Vector2.zero;
                jumpBufferTimer = 0f;
                int support = actOne.Machine.JumpCount;
                if (actOne.Machine.IsWaiting && TheatreRhythmRoute.IsMoving(support))
                {
                    body.position = new Vector2(body.position.x, rideBaseY
                        + TheatreMovingSupport.OffsetAt(support, actOne.Clock, actOne.MusicTimeSeconds));
                    IsGrounded = true;
                    IsGroundedOnFurniture = true;
                    IsGroundedOnStageFloor = false;
                    wasGrounded = true;
                }
                return;
            }

            body.gravityScale = TheatreRhythmRules.Gravity / Mathf.Abs(Physics2D.gravity.y);
            float axis = GetEffectiveMoveAxis();
            float vy = body.linearVelocity.y;

            if (jumpBufferTimer > 0f && (IsGrounded || launchFromMovingSupport) && (actOne == null || actOne.State == TheatreActOneState.Traversal))
            {
                vy = jumpVelocity + TheatreRhythmRules.Gravity * Time.fixedDeltaTime * 0.5f;
                WebQaRuntime.LogEvent("theatre_act1_jump_launch", "destination="
                    + (actOne != null ? actOne.Machine.JumpCount : -1) + ";moving_origin=" + launchFromMovingSupport);
                launchFromMovingSupport = false;
                jumpBufferTimer = 0f;
                IsGrounded = false;
                wasGrounded = false;
                IsGroundedOnStageFloor = false;
                IsGroundedOnFurniture = false;
            }

            body.linearVelocity = new Vector2(actOne != null && actOne.State == TheatreActOneState.Traversal ? jumpHorizontalSpeed : axis * moveSpeed, vy);
        }

        private void AdvanceCurtain()
        {
            body.gravityScale = 0f;
            body.linearVelocity = Vector2.zero;
            capsule.enabled = false;
            if (!curtainSliding)
            {
                curtainSliding = true;
                CurtainSlideStarted = true;
                CurtainSlideCompleted = false;
                curtainSettleElapsed = 0f;
                WebQaRuntime.LogEvent("theatre_act1_curtain_started", "durationSeconds=4.5;checkpoint=ato1-meio-5;musicPlaying=" + actOne.MusicPlaying);
            }
            bool completed = actOne.Machine.AdvanceSliding(Time.fixedDeltaTime);
            var sample = TheatreCurtainSlide.Sample(actOne.Machine.SlidingElapsedSeconds);
            body.position = new Vector2(sample.X, sample.Y - 0.55f);
            IsGrounded = false;
            IsGroundedOnFurniture = false;
            IsGroundedOnStageFloor = false;
            wasGrounded = false;
            if (completed)
            {
                curtainSliding = false;
                CurtainSlideCompleted = true;
                curtainSettleFrom = body.position;
                WebQaRuntime.LogEvent("theatre_act1_curtain_completed", "durationSeconds="
                    + actOne.Machine.SlidingElapsedSeconds.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                    + ";musicPlaying=" + actOne.MusicPlaying);
            }
        }

        private void SettleCurtainLanding()
        {
            body.gravityScale = 0f;
            body.linearVelocity = Vector2.zero;
            curtainSettleElapsed = Mathf.Min(CurtainSettleSeconds + 0.18f, curtainSettleElapsed + Time.fixedDeltaTime);
            var end = TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds);
            float t = Mathf.SmoothStep(0f, 1f, curtainSettleElapsed / CurtainSettleSeconds);
            body.position = Vector2.Lerp(curtainSettleFrom, new Vector2(end.X, end.Y - groundOffsetY), t);
            IsGrounded = true;
            IsGroundedOnFurniture = true;
            IsGroundedOnStageFloor = false;
            wasGrounded = true;
        }

        private void AdvanceSlide()
        {
            body.gravityScale = 0f;
            body.linearVelocity = Vector2.zero;
            slideElapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(slideElapsed / (float)TheatreRhythmRules.FlightSeconds);
            body.position = Vector2.Lerp(slideFrom, slideTo, t);
            if (t < 1f)
            {
                return;
            }
            sliding = false;
            rideBaseY = body.position.y;
            actOne.Machine.ReportJumpLanded();
            IsGrounded = true;
            IsGroundedOnFurniture = true;
            IsGroundedOnStageFloor = false;
            wasGrounded = true;
            WebQaRuntime.LogEvent("theatre_act1_rope_landed", "destination=" + actOne.Machine.JumpCount);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            animClock += dt;
            UpdateRigPose(dt);
            if (curtainPose != null)
            {
                bool hanging = actOne != null && actOne.State == TheatreActOneState.Sliding;
                var sample = TheatreCurtainSlide.Sample(actOne != null ? actOne.Machine.SlidingElapsedSeconds : 0f);
                curtainPose.Present(hanging, IsGrounded && !CurtainSlideCompleted,
                    new Vector2(sample.X, sample.Y), new Vector2(sample.TangentX, sample.TangentY));
            }
        }

        public void UpdateRigPose(float deltaTime)
        {
            if (!EnsureRigReady())
            {
                return;
            }

            if (!hasRigRestLocalPosition)
            {
                rigRestLocalPosition = rigView.transform.localPosition;
                hasRigRestLocalPosition = true;
            }
            float currentX = transform.position.x;
            if (!hasLastX)
            {
                lastX = currentX;
                hasLastX = true;
            }
            else
            {
                float stepDx = Mathf.Abs(currentX - lastX);
                lastX = currentX;
                if (stepDx > 1.5f)
                {
                    accumulatedStrideWorld = 0f;
                }
                else if (IsGrounded && stepDx > 0.0005f)
                {
                    accumulatedStrideWorld += stepDx;
                }
            }

            Vector2 velocity = body != null ? body.linearVelocity : Vector2.zero;
            float axis = GetEffectiveMoveAxis();
            if (Mathf.Abs(axis) > 0.01f)
            {
                facing = axis < 0f ? -1 : 1;
            }
            else if (Mathf.Abs(velocity.x) > RunVelocityThreshold)
            {
                facing = velocity.x < 0f ? -1 : 1;
            }

            bool onGround = IsGrounded;
            float absVx = Mathf.Abs(velocity.x);
            PicnicYunaRigPose pose;

            if (!onGround)
            {
                float airSpeedPx = absVx * HorizontalWorldToPx;
                float vyScreenDownPx = -velocity.y * VerticalWorldToPx;
                pose = PicnicYunaRigState.Evaluate(
                    onGround: false,
                    vx: airSpeedPx,
                    vy: vyScreenDownPx,
                    terrain: PicnicTerrain.Wood,
                    discomfort: 0f,
                    time: animClock,
                    hasBalancePose: false,
                    isPanic: false,
                    hurtRemaining: 0f);
            }
            else if (absVx > RunVelocityThreshold)
            {
                float runSpeedPx = Mathf.Max(140f, absVx * HorizontalWorldToPx);
                float stridePhase = Mathf.Repeat(accumulatedStrideWorld / StrideWorldUnitsPerCycle, 1f);
                float stridePx = stridePhase * PicnicYunaRigState.StridePixelsPerCycle;
                PicnicYunaRigPose rawRun = PicnicYunaRigState.Evaluate(
                    onGround: true,
                    vx: runSpeedPx,
                    vy: 0f,
                    terrain: PicnicTerrain.Wood,
                    discomfort: 0f,
                    time: animClock,
                    hasBalancePose: false,
                    isPanic: false,
                    hurtRemaining: 0f,
                    strideDistancePx: stridePx);
                pose = ApplyRunLookAheadHeadTilt(rawRun, RunHeadLookPitchDeg);
            }
            else
            {
                pose = PicnicYunaRigState.Evaluate(
                    onGround: true,
                    vx: 0f,
                    vy: 0f,
                    terrain: PicnicTerrain.Wood,
                    discomfort: 0f,
                    time: animClock,
                    hasBalancePose: false,
                    isPanic: false,
                    hurtRemaining: 0f);
            }

            CurrentRigMotion = pose.Motion;
            rigView.ApplyPose(
                pose,
                facing: facing,
                alpha: 1f,
                deltaTime: deltaTime,
                onGround: onGround);

            bool waiting = actOne != null && actOne.Machine != null && actOne.Machine.IsWaiting;
            float waitingPulse = waiting ? TheatreRhythmRules.Pulse(actOne.Clock, actOne.MusicTimeSeconds, true) : 0f;
            rigView.transform.localPosition = rigRestLocalPosition + Vector3.up * (0.025f * waitingPulse);
            SyncRigHeadMaterialTexture();
        }

        private void SyncRigHeadMaterialTexture()
        {
            if (rigView == null)
            {
                return;
            }

            SpriteRenderer headSr = rigView.GetComponentInChildren<SpriteRenderer>();
            if (headSr != null
                && headSr.sprite != null
                && headSr.sharedMaterial != null
                && headSr.sharedMaterial.name == "TheatreRigHead_Mat"
                && headSr.sharedMaterial.mainTexture != headSr.sprite.texture)
            {
                headSr.sharedMaterial.mainTexture = headSr.sprite.texture;
            }
        }

        private static PicnicYunaRigPose ApplyRunLookAheadHeadTilt(PicnicYunaRigPose basePose, float lookPitchDeg)
        {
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

        private float GetEffectiveMoveAxis()
        {
            if (actOne != null && actOne.State == TheatreActOneState.Traversal)
            {
                return 0f;
            }
            if (actOne != null && actOne.State == TheatreActOneState.Falling)
            {
                return 0.35f;
            }
            return 0f;
        }

        private void SampleQaAutoPlay(float dt)
        {
            if (!WebQaRuntime.Current.AutoPlay)
            {
                qaMoveInput = 0f;
                return;
            }

            if (actOne == null)
            {
                actOne = FindFirstObjectByType<TheatreActOneController>();
            }

            if (qaPilot == null)
            {
                qaPilot = new TheatreActOneQaPilot(actOne != null ? actOne.Clock : null, ResolveQaScenario());
            }

            var obs = new TheatreActOneQaObservation(
                actOne != null ? actOne.State : TheatreActOneState.Traversal,
                actOne != null ? actOne.MusicTimeSeconds : 0.0,
                transform.position.x,
                transform.position.y,
                IsGroundedOnStageFloor,
                IsGroundedOnFurniture,
                actOne != null ? actOne.Machine.JumpCount : 0,
                actOne != null ? actOne.Machine.RequiredBeatIndex : 1,
                actOne != null && actOne.Machine.AutoLaunchBeatIndex >= 0,
                CurtainSlideStarted, CurtainSlideCompleted, CurtainSlideDurationSeconds);

            TheatreActOneQaCommand cmd = qaPilot.Decide(obs, dt);
            qaMoveInput = Mathf.Clamp(cmd.MoveAxis, -1f, 1f);
            if (cmd.JumpPressed)
            {
                PressJump();
            }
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

                if (keyboard.spaceKey.wasPressedThisFrame
                    || keyboard.enterKey.wasPressedThisFrame)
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

                if (Input.GetKeyDown(KeyCode.Space)
                    || Input.GetKeyDown(KeyCode.Return))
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

        private static string ResolveQaScenario()
        {
            string url = Application.absoluteURL;
            int query = url.IndexOf('?');
            if (query < 0)
            {
                return string.Empty;
            }
            foreach (string pair in url.Substring(query + 1).Split('&'))
            {
                if (pair.StartsWith("qa_theatre="))
                {
                    return System.Uri.UnescapeDataString(pair.Substring("qa_theatre=".Length));
                }
            }
            return string.Empty;
        }

        private void SetRouteSupportsIgnored(bool ignored)
        {
            if (capsule == null || routeSupportsIgnored == ignored)
            {
                return;
            }
            foreach (Collider2D support in routeSupports)
            {
                if (support != null)
                {
                    Physics2D.IgnoreCollision(capsule, support, ignored);
                }
            }
            routeSupportsIgnored = ignored;
        }

        private bool CheckGrounded()
        {
            // Contacts from the preceding simulation can survive the launch step.
            // A rising body cannot touch down, even if its old manifold still exists.
            if (body != null && body.linearVelocity.y > 0.15f)
            {
                IsGroundedOnFurniture = false;
                IsGroundedOnStageFloor = false;
                return false;
            }

            bool furniture = false;
            bool floor = false;
            int count = capsule.GetContacts(supportContacts);
            for (int i = 0; i < count; i++)
            {
                ContactPoint2D contact = supportContacts[i];
                if (contact.normal.y < 0.5f)
                {
                    continue;
                }
                Collider2D support = contact.collider == capsule ? contact.otherCollider : contact.collider;
                if (support == null || support.isTrigger)
                {
                    continue;
                }
                if (support.usedByEffector)
                {
                    furniture = true;
                }
                else
                {
                    floor = true;
                }
            }
            IsGroundedOnFurniture = furniture;
            IsGroundedOnStageFloor = floor && !furniture;
            return furniture || floor;
        }
    }
}
