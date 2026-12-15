using UnityEngine;
using UnityEngine.InputSystem;
using YunaLegend.Arena.Core;

namespace YunaLegend.Arena.Runtime
{
    /// <summary>
    /// Camera 3D da Arena: enquadra Yuna e o inimigo ativo em perspectiva baixa (~7 graus),
    /// aproxima quando estao perto, abre o quadro em golpes longos e aplica tremor de impacto.
    /// </summary>
    public sealed class ArenaCameraController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float minWorldWidth = 6.2f;
        [SerializeField] private float maxWorldWidth = 17.6f;
        [SerializeField] private float smoothSpeed = 5.8f;

        private float shakeTimer;
        private float shakeDuration;
        private float shakeAmplitude;
        private Vector3 smoothedBasePos;
        private bool hasInitializedPos;
        private bool? mobileViewportOverride;
        private float smoothedMobileLookY;

        public void Configure(Camera cam)
        {
            targetCamera = cam;
        }

        public void SetMobileViewportOverride(bool? isMobile)
        {
            mobileViewportOverride = isMobile;
        }

        public void AddShake(float amplitude, float duration)
        {
            shakeAmplitude = Mathf.Max(shakeAmplitude, amplitude);
            shakeDuration = Mathf.Max(shakeDuration, duration);
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        public void UpdateFraming(ArenaCombatSimulation sim, float dt)
        {
            if (sim == null)
            {
                return;
            }

            if (targetCamera == null)
            {
                targetCamera = GetComponent<Camera>();
            }

            if (targetCamera == null)
            {
                return;
            }

            Vector3 pPos = ArenaCoordinateMapper.ToWorldPosition(sim.PlayerX, sim.PlayerY);
            Vector3 ePos = ArenaCoordinateMapper.ToWorldPosition(sim.EnemyX, sim.EnemyY);

            float aspect = Mathf.Max(0.45f, targetCamera.aspect);
            bool isMobile = mobileViewportOverride ?? (Application.isMobilePlatform || Touchscreen.current != null || aspect < 1.0f);
            bool longAttack = sim.EnemyState == ArenaEnemyState.Windup || sim.IsSpecialActive;

            ArenaEnemySpec enemySpec = sim.CurrentEnemySpec;
            float enemyWidthMeters = enemySpec != null
                ? enemySpec.BodyWidth * ArenaCoordinateMapper.PixelsToMeters
                : 2.40f;
            float enemyHeightMeters = enemySpec != null
                ? enemySpec.BodyHeight * ArenaCoordinateMapper.PixelsToMeters
                : 2.50f;

            targetCamera.orthographic = false;
            bool isPortrait = aspect < 1.0f;
            targetCamera.fieldOfView = isPortrait ? 44f : 34f;

            ArenaMobileCameraFrame frame = ArenaMobileCameraFraming.Evaluate(
                pPos.x,
                pPos.y,
                ePos.x,
                ePos.y,
                aspect,
                longAttack,
                enemyWidthMeters,
                enemyHeightMeters,
                isMobile);

            float centerX = frame.CenterX;
            float distance = frame.Distance;
            float lookY = frame.LookY;
            Vector3 targetPos = new Vector3(centerX, lookY + distance * 0.11f, -distance);

            if (!hasInitializedPos)
            {
                smoothedBasePos = targetPos;
                hasInitializedPos = true;
                smoothedMobileLookY = lookY;
            }
            else
            {
                float factor = ArenaMobileCameraFraming.SmoothingFactor(dt, smoothSpeed);
                smoothedBasePos = Vector3.Lerp(smoothedBasePos, targetPos, factor);
                smoothedMobileLookY = Mathf.Lerp(smoothedMobileLookY, lookY, factor);
            }

            // Aplica a tremida de impacto APOS o Lerp para manter nitidez e peso real no golpe
            Vector3 shakeOffset = Vector3.zero;
            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - dt);
                float decay = shakeDuration > 0.001f ? (shakeTimer / shakeDuration) : 0f;
                float currentAmp = shakeAmplitude * decay;
                shakeOffset = new Vector3(
                    Random.Range(-currentAmp, currentAmp),
                    Random.Range(-currentAmp, currentAmp),
                    0f);
                if (shakeTimer <= 0f)
                {
                    shakeAmplitude = 0f;
                    shakeDuration = 0f;
                }
            }

            transform.position = smoothedBasePos + shakeOffset;
            transform.LookAt(new Vector3(smoothedBasePos.x + shakeOffset.x * 0.35f, smoothedMobileLookY + shakeOffset.y * 0.35f, 0f));
        }
    }
}
