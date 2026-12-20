using System;
using UnityEngine;
using UnityEngine.InputSystem;
using YunaLegend.Qa.Core;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.DarkRoom
{
    [RequireComponent(typeof(CharacterController))]
    public class Yuna25DPlayerController : MonoBehaviour
    {
        [Header("Locomocao Automatica (Runner 2.5D)")]
        [Tooltip("Velocidade constante da corrida")]
        [SerializeField] private float runSpeed = 5.2f;

        [Tooltip("Direcao atual da corrida: +1 para direita (Subida), -1 para esquerda (Volta Caotica)")]
        [SerializeField] private float runDirection = 1f;

        [Tooltip("Define se a corrida automatica esta ativa")]
        [SerializeField] private bool autoRunActive = false;

        [Header("Fisica de Salto Calibrada")]
        [SerializeField] private float jumpHeight = 3.0f;
        [SerializeField] private float gravity = 28f;
        [Tooltip("Tolerancia ao saltar logo apos deixar uma borda. Presets Normal/Easy em DarkRoomBalanceTuning.")]
        [SerializeField] private float coyoteTime = DarkRoomBalanceTuning.NormalCoyoteTime;
        [SerializeField] private float jumpBufferTime = DarkRoomBalanceTuning.NormalJumpBufferTime;

        [Header("Balanceamento (DarkRoomBalanceTuning)")]
        [Tooltip("Forca da auto-mira horizontal do salto: 0 = balistico puro, 1 = pouso ideal. Normal 0,55; Easy 0,75.")]
        [SerializeField] private float autoAimStrength = DarkRoomBalanceTuning.NormalAutoAimStrength;

        [Header("Limites de Derrota (Game Over por Queda / Esmagamento)")]
        [Tooltip("Altura Y do chao onde qualquer queda causa derrota")]
        [SerializeField] private float floorDeathY = -9.2f;

        [Header("Restricao de Eixo 2.5D")]
        [SerializeField] private float lockedZ = 0f;

        [Header("Audio SFX Dinamico")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip jumpSfx;
        [SerializeField] private AudioClip landSfx;
        [SerializeField] private AudioClip[] footstepWoodClips;
        [SerializeField] private AudioClip landPlushSfx;
        [SerializeField] private AudioClip drumBounceSfx;
        [SerializeField] private AudioClip comicFallThudSfx;

        private float footstepTimer;
        private int footstepCount;
        public DarkRoomSurfaceSoundKind LastPlayedStepSoundKind { get; private set; }
        public float LastPlayedStepFrequencyHz { get; private set; }
        public int TotalSurfaceFootstepsPlayed { get; private set; }
        public float FootstepInterval => 0.28f / Mathf.Max(0.5f, runSpeed / 3.6f);
        public float GaitPhase => Mathf.Repeat(footstepCount * .5f + .5f * (1f - footstepTimer / FootstepInterval), 1f);

        private CharacterController controller;
        private Vector3 velocity;
        private float coyoteCounter;
        private float jumpBufferCounter;
        private DarkRoomMobileControls mobileControls;
        private bool mobileStartCueVisible;

        public void SetMobileStartCueVisible(bool visible)
        {
            mobileStartCueVisible = visible;
        }

        public bool ConsumeMobileJump()
        {
            return mobileControls != null && mobileControls.ConsumeJump();
        }
        private bool jumpHeld;
        private bool wasGrounded;
        private bool isDead;
        private bool isCinematicFalling;
        private int lastLandedPlatformIndex = -1;

        public event Action OnGameOverTriggered;
        public event Action<int> OnPlatformLanded;
        public event Action OnCinematicFallLanded;

        private float stumbleDelay,stumblePose,stumblePoseDuration;
        private float landingStabilizeRemaining;
        private bool hadAirborneJump;
        private const float LandingStabilizeDuration = 0.145f;
        private Transform stumbleVisual;
        private YunaCharacterView characterView;
        private Vector3 visualRestPosition;
        private Quaternion visualRestRotation;
        public int CurrentSupportIndex => lastLandedPlatformIndex;
        public bool IsLandingStabilizing => landingStabilizeRemaining > 0f;
        public bool IsStumbling => stumbleDelay>0f||stumblePose>0f;
        public float StumbleDelayRemaining => stumbleDelay;
        public float StumblePoseAmount => stumbleDelay > 0f || stumblePoseDuration <= 0f || stumblePose <= 0f
            ? 0f : Mathf.Sin((1f - stumblePose / stumblePoseDuration) * Mathf.PI);
        public void BeginStumble(float delay,float recovery)
        {
            if(isDead)return;
            stumbleDelay=Mathf.Max(0f,delay);stumblePoseDuration=Mathf.Max(0f,recovery);stumblePose=stumblePoseDuration;
        }
        public void EndStumble()
        {
            stumbleDelay=stumblePose=0f;
            if(stumbleVisual!=null){stumbleVisual.localPosition=visualRestPosition;stumbleVisual.localRotation=visualRestRotation;}
        }
        private void LateUpdate()
        {
            if (characterView == null) characterView = GetComponentInChildren<YunaCharacterView>();
            if (characterView != null) return;
            if(stumbleVisual==null)
            {
                stumbleVisual=transform.Find("Body_Visual");
                if(stumbleVisual==null)return;
                visualRestPosition=stumbleVisual.localPosition;visualRestRotation=stumbleVisual.localRotation;
            }
            float pose=stumblePoseDuration>0f?Mathf.Sin((1f-stumblePose/stumblePoseDuration)*Mathf.PI):0f;
            if(stumblePose<=0f||stumbleDelay>0f)pose=0f;
            stumbleVisual.localRotation=Quaternion.AngleAxis(14f*pose,Vector3.right)*visualRestRotation;
            stumbleVisual.localPosition=visualRestPosition+Vector3.down*(.045f*pose);
        }

        public bool IsGrounded => controller != null && controller.isGrounded;
        public Vector3 Velocity => velocity;
        public float RunDirection { get => runDirection; set => SetRunDirection(value); }
        public bool IsCinematicFalling => isCinematicFalling;
        public bool AutoRunActive
        {
            get => autoRunActive;
            set
            {
                if (autoRunActive != value)
                {
                    jumpBufferCounter = 0f;
                    jumpHeld = false;
                    requireJumpRelease = true;
                    autoRunChangedFrame = Time.frameCount;
                }
                autoRunActive = value;
            }
        }
        private bool requireJumpRelease = true;
        private int autoRunChangedFrame = -1;

        public void PrepareForOpening(Vector3 position)
        {
            ResetPlayer(position);
            AutoRunActive = false;
        }
        public bool IsDead => isDead;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            mobileControls = GetComponent<DarkRoomMobileControls>() ?? gameObject.AddComponent<DarkRoomMobileControls>();
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
            if (audioSource != null)
            {
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
        }

        private bool floorLaunchAllowed;

        public float RunSpeed => runSpeed;
        public float JumpHeight => jumpHeight;
        public float AutoAimStrength => autoAimStrength;
        public float CoyoteTime => coyoteTime;
        public float JumpBufferTime => jumpBufferTime;

        /// <summary>
        /// Aplica o preset de dificuldade (auditoria 2026-12-20, item 9):
        /// auto-mira horizontal e janelas coyote/buffer por modo. A velocidade
        /// de corrida por fase continua vindo de DarkRoomProgressionManager,
        /// que multiplica o valor Normal por EasyRunSpeedMultiplier no Easy.
        /// </summary>
        public void ApplyDifficultyPreset(bool easyMode)
        {
            autoAimStrength = DarkRoomBalanceTuning.AutoAimStrength(easyMode);
            coyoteTime = DarkRoomBalanceTuning.CoyoteTime(easyMode);
            jumpBufferTime = DarkRoomBalanceTuning.JumpBufferTime(easyMode);
        }

        private DarkRoomPlatformMarker[] routePlatforms;
        private float lastSupportTop;
        private bool hasRouteSupport;
        private bool launchJumped;
        private float airborneHorizontalSpeed = -1f;
        private float? cinematicFallTargetX;

        public void AllowFloorLaunch(float x)
        {

            floorLaunchAllowed = true;
            launchJumped = false;
            hasRouteSupport = false;
            routePlatforms = FindObjectsByType<DarkRoomPlatformMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        public void ValidateMandatoryRoute()
        {
            if (isDead || isCinematicFalling || !autoRunActive || !floorDeathActive) return;
            if (routePlatforms == null)
                routePlatforms = FindObjectsByType<DarkRoomPlatformMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            int nextIndex = lastLandedPlatformIndex < 0 ? (runDirection > 0 ? 0 : 22) : lastLandedPlatformIndex + 1;
            float lowestReachableTop = lastSupportTop;
            foreach (var marker in routePlatforms)
            {
                if (marker == null || !marker.gameObject.activeInHierarchy || marker.spec.index != nextIndex) continue;
                lowestReachableTop = Mathf.Min(lastSupportTop, marker.Support.MinY);
                float farEdge = runDirection > 0f ? marker.Support.MaxX : marker.Support.MinX;
                if (runDirection * (transform.position.x - farEdge) > controller.radius)
                    TriggerDeath("A plataforma obrigatória ficou para trás.");
                break;
            }

            if (floorLaunchAllowed && launchJumped && controller.isGrounded && !hasRouteSupport)
                TriggerDeath("Yuna voltou ao chão sem alcançar a primeira plataforma.");
        }

        private void Update()
        {
            mobileControls?.SetGameplayVisible((autoRunActive || mobileStartCueVisible) && !isDead && !isCinematicFalling && Time.timeScale > 0f);
            if (Time.timeScale == 0f) return;
            if (isDead) return;

            // Queda cinematica real (sem controle horizontal do jogador, alinhando suavemente ao ponto de partida do retorno)
            if (isCinematicFalling)
            {
                if (cinematicFallTargetX.HasValue && Time.deltaTime > 0f)
                {
                    float nextX = Mathf.MoveTowards(transform.position.x, cinematicFallTargetX.Value, 3.5f * Time.deltaTime);
                    velocity.x = (nextX - transform.position.x) / Time.deltaTime;
                }
                else
                {
                    velocity.x = 0f;
                }
                velocity.y -= gravity * 2.2f * Time.deltaTime;
                controller.Move(velocity * Time.deltaTime);
                Enforce2DPlane();

                if ((controller.isGrounded && velocity.y <= 0f)
                    || transform.position.y <= DarkRoomPlatformGeometry.FloorSurfaceY)
                {
                    if (transform.position.y < DarkRoomPlatformGeometry.FloorSurfaceY)
                    {
                        bool wasEnabled = controller.enabled;
                        controller.enabled = false;
                        transform.position = new Vector3(transform.position.x, DarkRoomPlatformGeometry.FloorSurfaceY, 0f);
                        controller.enabled = wasEnabled;
                    }
                    isCinematicFalling = false;
                    cinematicFallTargetX = null;
                    velocity = new Vector3(0f, -5.0f, 0f);
                    PlaySound(comicFallThudSfx != null ? comicFallThudSfx : landSfx);
                    OnCinematicFallLanded?.Invoke();
                }
                return;
            }

            if (!autoRunActive) return;

            ReadJumpInput();
            TickMovement(Time.deltaTime);
        }

        public void ConfigureAudioClips(AudioClip jump, AudioClip landWood, AudioClip[] footsteps, AudioClip landPlush, AudioClip drumBounce, AudioClip comicFall)
        {
            jumpSfx = jump;
            landSfx = landWood;
            footstepWoodClips = footsteps;
            landPlushSfx = landPlush;
            drumBounceSfx = drumBounce;
            comicFallThudSfx = comicFall;
        }

        private void UpdateFootsteps(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (!autoRunActive || isDead || isCinematicFalling || !controller.isGrounded || landingStabilizeRemaining > 0f) return;

            footstepTimer -= deltaTime;
            if (footstepTimer <= 0f)
            {
                float interval = FootstepInterval;
                footstepTimer = interval;
                footstepCount++;
                PlaySurfaceStepAudio(lastLandedPlatformIndex, footstepCount, isLanding: false);
            }
        }

        public void PlaySurfaceStepAudio(int platformIndex, int stepIndex, bool isLanding)
        {
            AudioClip clip = isLanding
                ? DarkRoomSurfaceAudioSynthesizer.GetOrCreateLandingClip(platformIndex, stepIndex, out DarkRoomFootstepAudioSpec spec)
                : DarkRoomSurfaceAudioSynthesizer.GetOrCreateStepClip(platformIndex, stepIndex, out spec);

            LastPlayedStepSoundKind = spec.Kind;
            LastPlayedStepFrequencyHz = spec.FundamentalHz;
            if (!isLanding)
            {
                TotalSurfaceFootstepsPlayed++;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                    audioSource.playOnAwake = false;
                    audioSource.spatialBlend = 0f;
                }
            }

            if (audioSource != null && clip != null)
            {
                // Mantem pitch exato em notas musicais afinadas (xilofone, caixa de musica, cristal)
                bool isTunedMusicalSurface = spec.Kind == DarkRoomSurfaceSoundKind.XylophoneKey
                    || spec.Kind == DarkRoomSurfaceSoundKind.MusicBoxTine
                    || spec.Kind == DarkRoomSurfaceSoundKind.CrystalChandelier;
                audioSource.pitch = isTunedMusicalSurface ? 1.0f : UnityEngine.Random.Range(0.95f, 1.05f);
                audioSource.PlayOneShot(clip, isLanding ? 0.72f : 0.58f);
                audioSource.pitch = 1.0f;
            }
        }

        public void TickMovement(float deltaTime)
        {
            if (isDead || !autoRunActive || isCinematicFalling || deltaTime <= 0f) return;
            float delayed=Mathf.Min(stumbleDelay,deltaTime);
            stumbleDelay=Mathf.Max(0f,stumbleDelay-delayed);
            float activeTime=deltaTime-delayed;
            stumblePose=Mathf.Max(0f,stumblePose-activeTime);
            if (landingStabilizeRemaining > 0f)
            {
                landingStabilizeRemaining = Mathf.Max(0f, landingStabilizeRemaining - activeTime);
            }
            UpdateTimers(activeTime);
            UpdateFootsteps(activeTime);
            ApplyForwardRun();
            velocity.x*=activeTime/deltaTime;
            ApplyJumpAndGravity(deltaTime);

            // Midpoint displacement keeps the ballistic arc consistent across frame rates.
            Vector3 displacement = velocity * deltaTime;
            displacement.y += 0.5f * gravity * deltaTime * deltaTime;
            controller.Move(displacement);
            Enforce2DPlane();
            DetectLanding();
            ValidateMandatoryRoute();
            CheckFloorDeath();
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (isDead) return;
            var collidedPlatform = hit.collider.GetComponentInParent<DarkRoomPlatformMarker>();
            if (autoRunActive && floorDeathActive && !isCinematicFalling && velocity.y <= 0f
                && hit.normal.x * runDirection < -0.5f && hit.normal.y <= 0.5f
                && collidedPlatform != null && collidedPlatform.spec.index != lastLandedPlatformIndex
                && hit.collider.bounds.size.y >= 0.30f
                && transform.position.y < hit.collider.bounds.max.y - 0.35f)
            {
                TriggerDeath("Yuna não alcançou o topo da plataforma obrigatória.");
                return;
            }
            if (hit.normal.y > 0.5f)
            {

                // Progression is notified only after validating the mandatory landing below.

                var marker = hit.collider.GetComponentInParent<DarkRoomPlatformMarker>();
                if (marker != null && !isCinematicFalling && velocity.y <= 0f)
                {
                    int idx = marker.spec.index;
                    int expected = lastLandedPlatformIndex < 0 ? (runDirection > 0 ? 0 : 22) : lastLandedPlatformIndex + 1;
                    if (idx != lastLandedPlatformIndex && idx != expected)
                    {
                        TriggerDeath("Uma plataforma obrigatória foi pulada.");
                        return;
                    }
                    floorLaunchAllowed = false;
                    hasRouteSupport = true;
                    lastSupportTop = hit.point.y;
                    if (idx != lastLandedPlatformIndex)
                    {
                        lastLandedPlatformIndex = idx;
                        OnPlatformLanded?.Invoke(idx);
                    }
                }
            }
        }

        public void RestoreRouteSupport(int index)
        {
            lastLandedPlatformIndex = index;
            routePlatforms = FindObjectsByType<DarkRoomPlatformMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var marker in routePlatforms)
            {
                if (marker.spec.index != index) continue;
                lastSupportTop = marker.Support.PointNear(transform.position.x).y;
                hasRouteSupport = true;
                break;
            }
        }

        public void ResetLastPlatformIndex()
        {
            lastLandedPlatformIndex = -1;
        }

        public void StartCinematicFall(float? targetLandingX = null)
        {
            autoRunActive = false;
            isCinematicFalling = true;
            cinematicFallTargetX = targetLandingX;
            airborneHorizontalSpeed = -1f;
            floorDeathActive = false; // Nao letal nesta cena
            velocity = new Vector3(0f, -5.0f, 0f);
            footstepTimer = 0f;
            footstepCount = 0;
            GetComponentInChildren<YunaCharacterView>()?.ResetPose();
        }

        private void ApplyQaAutoJump()
        {
            if (routePlatforms == null)
            {
                routePlatforms = FindObjectsByType<DarkRoomPlatformMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            }

            bool hasCurrentEdge = false;
            float currentEdgeX = 0f;
            bool hasNext = false;
            float nextNearEdgeX = 0f;
            int nextIndex = lastLandedPlatformIndex < 0 ? (runDirection > 0f ? 0 : 22) : lastLandedPlatformIndex + 1;

            if (routePlatforms != null)
            {
                for (int i = 0; i < routePlatforms.Length; i++)
                {
                    DarkRoomPlatformMarker marker = routePlatforms[i];
                    if (marker == null || !marker.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    if (marker.spec.index == lastLandedPlatformIndex)
                    {
                        hasCurrentEdge = true;
                        currentEdgeX = runDirection > 0f ? marker.Support.MaxX : marker.Support.MinX;
                    }
                    else if (marker.spec.index == nextIndex)
                    {
                        hasNext = true;
                        nextNearEdgeX = runDirection > 0f ? marker.Support.MinX : marker.Support.MaxX;
                    }
                }
            }

            bool shouldJump = DarkRoomQaPilot.ShouldJump(
                transform.position.x,
                runDirection,
                runSpeed,
                IsGrounded,
                hasCurrentEdge,
                currentEdgeX,
                hasNext,
                nextNearEdgeX);

            if (shouldJump)
            {
                jumpBufferCounter = jumpBufferTime;
                jumpHeld = true;
                requireJumpRelease = false;
            }
            else if (IsGrounded)
            {
                jumpHeld = false;
            }
        }

        private void ReadJumpInput()
        {
            if (!autoRunActive)
            {
                jumpHeld = false;
                return;
            }

            if (WebQaRuntime.Current.AutoPlay)
            {
                ApplyQaAutoJump();
                return;
            }

            bool rawJumpHeld = mobileControls != null && mobileControls.Held;
            bool rawJumpPressed = mobileControls != null && mobileControls.ConsumeJump();

            if (Keyboard.current != null)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
                {
                    rawJumpPressed = true;
                }
                if (Keyboard.current.spaceKey.isPressed || Keyboard.current.upArrowKey.isPressed || Keyboard.current.wKey.isPressed)
                {
                    rawJumpHeld = true;
                }
            }

            if (Touchscreen.current == null && !Application.isMobilePlatform && Mouse.current != null)
            {
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    rawJumpPressed = true;
                }
                if (Mouse.current.leftButton.isPressed)
                {
                    rawJumpHeld = true;
                }
            }

            if (Gamepad.current != null)
            {
                if (Gamepad.current.buttonSouth.wasPressedThisFrame)
                {
                    rawJumpPressed = true;
                }
                if (Gamepad.current.buttonSouth.isPressed)
                {
                    rawJumpHeld = true;
                }
            }

            if (mobileControls == null && Touchscreen.current != null)
            {
                if (Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                {
                    rawJumpPressed = true;
                }
                if (Touchscreen.current.primaryTouch.press.isPressed)
                {
                    rawJumpHeld = true;
                }
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || (!Application.isMobilePlatform && Touchscreen.current == null && Input.GetMouseButtonDown(0)))
            {
                rawJumpPressed = true;
            }
            if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) || (!Application.isMobilePlatform && Touchscreen.current == null && Input.GetMouseButton(0)))
            {
                rawJumpHeld = true;
            }
            if (mobileControls == null && Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase == UnityEngine.TouchPhase.Began)
                {
                    rawJumpPressed = true;
                }
                if (touch.phase != UnityEngine.TouchPhase.Ended && touch.phase != UnityEngine.TouchPhase.Canceled)
                {
                    rawJumpHeld = true;
                }
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                rawJumpPressed = true;
            }
            if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W))
            {
                rawJumpHeld = true;
            }
            if (!Application.isMobilePlatform && Touchscreen.current == null && Input.GetMouseButtonDown(0))
            {
                rawJumpPressed = true;
            }
            if (!Application.isMobilePlatform && Touchscreen.current == null && Input.GetMouseButton(0))
            {
                rawJumpHeld = true;
            }
#endif

            // Regra 4.1: comando que avanca o dialogo/abertura nao pode vazar como pulo no mesmo frame,
            // mas qualquer novo toque/pressionamento em frame posterior libera o pulo imediatamente.
            if (requireJumpRelease)
            {
                if (!rawJumpHeld)
                {
                    requireJumpRelease = false;
                    return;
                }
                if (rawJumpPressed && Time.frameCount > autoRunChangedFrame)
                {
                    requireJumpRelease = false;
                }
                else
                {
                    return;
                }
            }

            jumpHeld = rawJumpHeld;
            if (rawJumpPressed)
            {
                jumpBufferCounter = jumpBufferTime;
            }
        }

        private void UpdateTimers(float deltaTime)
        {
            if (controller.isGrounded)
            {
                coyoteCounter = coyoteTime;
            }
            else
            {
                coyoteCounter -= deltaTime;
            }

            jumpBufferCounter -= deltaTime;
        }

        private void ApplyForwardRun()
        {
            if (!autoRunActive)
            {
                velocity.x = 0f;
                return;
            }

            if (controller.isGrounded && velocity.y <= 0f)
            {
                airborneHorizontalSpeed = -1f;
            }

            // Interrupt forward sliding during the brief landing crouch stabilization so Yuna stays planted
            // until she rises and resumes stepping.
            if (controller.isGrounded && landingStabilizeRemaining > 0f)
            {
                velocity.x = 0f;
                float holdRotationY = runDirection >= 0 ? 90f : -90f;
                transform.rotation = Quaternion.Euler(0f, holdRotationY, 0f);
                return;
            }

            // Corrida constante no chao/plataforma; no ar usa a velocidade horizontal calibrada para encaixar no proximo objeto
            float activeHorizontalSpeed = (!controller.isGrounded && airborneHorizontalSpeed > 0f) ? airborneHorizontalSpeed : runSpeed;
            velocity.x = runDirection * activeHorizontalSpeed;

            // Orientacao visual: virada para a direita ou esquerda
            float targetRotationY = runDirection >= 0 ? 90f : -90f;
            transform.rotation = Quaternion.Euler(0f, targetRotationY, 0f);
        }

        private float ComputeJumpHorizontalSpeed()
        {
            // Mantem a arrancada inicial da Fase 1 no chao estritamente balistica base; aplica o alinhamento de pouso em toda a Volta (runDirection < 0) e em saltos entre plataformas
            if (runDirection > 0f && !hasRouteSupport)
            {
                return runSpeed;
            }

            if (routePlatforms == null || routePlatforms.Length == 0)
            {
                routePlatforms = FindObjectsByType<DarkRoomPlatformMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            }

            int nextIndex = lastLandedPlatformIndex < 0 ? (runDirection > 0f ? 0 : 22) : lastLandedPlatformIndex + 1;
            DarkRoomPlatformMarker targetMarker = null;
            foreach (var marker in routePlatforms)
            {
                if (marker != null && marker.gameObject.activeInHierarchy && marker.spec.index == nextIndex)
                {
                    targetMarker = marker;
                    break;
                }
            }

            if (targetMarker == null)
            {
                return runSpeed;
            }

            Vector3 landing = targetMarker.GetLandingPoint(runDirection, hasRouteSupport ? .12f : .10f);
            float targetTopY = landing.y;
            float dy = targetTopY - transform.position.y;
            if (dy >= jumpHeight - 0.05f)
            {
                return runSpeed;
            }

            float tUp = Mathf.Sqrt(2f * jumpHeight / gravity);
            float tDown = Mathf.Sqrt(2f * Mathf.Max(0.05f, jumpHeight - dy) / gravity);
            float tFlight = tUp + tDown;
            if (tFlight <= 0.01f)
            {
                return runSpeed;
            }

            float baseReach = runSpeed * tFlight;
            float distToCenter = runDirection * (landing.x - transform.position.x);
            float targetWidth = targetMarker.Support.RegionNear(landing.x).Width;

            if (!hasRouteSupport)
            {
                // Arrancada no chao na Etapa 3 (rumo a Plataforma 22): encaixa o salto no centro-entrada se o jogador saltar na janela de aproximacao
                if (distToCenter < 0.45f * baseReach || distToCenter > 1.35f * baseReach)
                {
                    return runSpeed;
                }

                float idealFloorReach = distToCenter;
                float desiredFloorReach = Mathf.Lerp(baseReach, idealFloorReach, autoAimStrength);
                return Mathf.Clamp(desiredFloorReach / tFlight, 0.65f * runSpeed, 1.25f * runSpeed);
            }

            // Salto entre plataformas: mira a zona central-frontal da proxima plataforma (12% antes do centro) para evitar salto curto ou overshoot
            if (distToCenter <= 0f || distToCenter > (1.60f * baseReach + 0.5f * targetWidth))
            {
                return runSpeed;
            }

            float idealReach = distToCenter;
            float desiredReach = Mathf.Lerp(baseReach, idealReach, autoAimStrength);
            float minMultiplier = runDirection < 0f ? 0.72f : 0.80f;
            float maxMultiplier = runDirection < 0f ? 1.32f : 1.22f;
            return Mathf.Clamp(desiredReach / tFlight, minMultiplier * runSpeed, maxMultiplier * runSpeed);
        }

        private void ApplyJumpAndGravity(float deltaTime)
        {
            if (controller.isGrounded && velocity.y < 0f)
            {
                velocity.y = -2f;
            }

            // A press commits the whole arc; releasing never cuts its height.
            if (stumbleDelay <= 0f && jumpBufferCounter > 0f && coyoteCounter > 0f)
            {
                landingStabilizeRemaining = 0f;
                hadAirborneJump = true;
                velocity.y = Mathf.Sqrt(2f * gravity * jumpHeight);
                airborneHorizontalSpeed = ComputeJumpHorizontalSpeed();
                velocity.x = runDirection * airborneHorizontalSpeed;
                if (floorLaunchAllowed) launchJumped = true;
                jumpBufferCounter = 0f;
                coyoteCounter = 0f;
                if (audioSource != null && jumpSfx != null)
                {
                    audioSource.pitch = Mathf.Lerp(0.95f, 1.25f, Mathf.Clamp01((runSpeed - 3.6f) / 2.4f));
                    audioSource.PlayOneShot(jumpSfx, 0.65f);
                    audioSource.pitch = 1.0f;
                }
            }

            velocity.y -= gravity * deltaTime;
        }

        private void Enforce2DPlane()
        {
            Vector3 pos = transform.position;
            if (Mathf.Abs(pos.z - lockedZ) > 0.001f)
            {
                pos.z = lockedZ;
                transform.position = pos;
            }
        }

        private void DetectLanding()
        {
            if (!controller.isGrounded && velocity.y < -2.5f)
            {
                hadAirborneJump = true;
            }

            if (!wasGrounded && controller.isGrounded)
            {
                if (hadAirborneJump && autoRunActive && !isDead && !isCinematicFalling)
                {
                    landingStabilizeRemaining = LandingStabilizeDuration;
                    hadAirborneJump = false;
                }
                footstepCount++;
                footstepTimer = FootstepInterval * 0.65f;
                PlaySurfaceStepAudio(lastLandedPlatformIndex, footstepCount, isLanding: true);
            }
            wasGrounded = controller.isGrounded;
        }

        public void SetRunSpeed(float speed)
        {
            runSpeed = speed;
        }

        public void SetJumpHeight(float height)
        {
            jumpHeight = height;
        }

        public void SetFloorDeathActive(bool active)
        {
            floorDeathActive = active;
        }

        private bool floorDeathActive = true;

        private void CheckFloorDeath()
        {
            if (!floorDeathActive) return;

            if (floorLaunchAllowed)
            {
                // Permite a arrancada inicial no chão no início da Fase 3 antes de atingir a Plataforma 22
                if (!hasRouteSupport)
                {
                    return;
                }
                floorLaunchAllowed = false;
            }

            // Qualquer queda no chao da sala e Game Over imediato
            if (transform.position.y <= floorDeathY || (hasRouteSupport && controller.isGrounded && transform.position.y <= -8.95f))
            {
                TriggerDeath("Yuna caiu no chao escuro do quarto!");
            }
        }

        public void TriggerDeath(string reason)
        {
            if (isDead) return;
            isDead = true;
            autoRunActive = false;
            velocity = new Vector3(0f, -5.0f, 0f);
            Debug.Log($"[GameOver]: {reason}");
            OnGameOverTriggered?.Invoke();
        }

        public void SetRunDirection(float dir)
        {
            runDirection = Mathf.Sign(dir);
        }

        public void ResetPlayer(Vector3 startPosition, float dir = 1f)
        {
            EndStumble();
            landingStabilizeRemaining = 0f;
            hadAirborneJump = false;
            if (controller == null) controller = GetComponent<CharacterController>();
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.position = startPosition;
            controller.enabled = wasEnabled;
            isDead = false;
            isCinematicFalling = false;
            cinematicFallTargetX = null;
            airborneHorizontalSpeed = -1f;
            lastLandedPlatformIndex = -1;
            runDirection = dir;
            velocity = new Vector3(0f, -5.0f, 0f);
            footstepTimer = 0f;
            footstepCount = 0;
            GetComponentInChildren<YunaCharacterView>()?.ResetPose();
            coyoteCounter = 0f;
            jumpBufferCounter = 0f;
            wasGrounded = false;
            floorLaunchAllowed = false;
            launchJumped = false;
            hasRouteSupport = false;
            routePlatforms = null;
            requireJumpRelease = true;
            autoRunChangedFrame = Time.frameCount;
            autoRunActive = true;
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
