using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Controlador visual e atmosferico 3D da Sequencia Final "A Barata" no Jardim dos Sonhos:
    /// - Barata colossal ocupando quase todo o fundo entre as arvores mortas 3D, caminhando continuamente.
    /// - 2 SpotLights URP potentes nos olhos vermelhos projetando sombras fortes reais sobre pedras, troncos e lama.
    /// - Cones volumetricos 3D ("God Rays") vermelhos saindo dos olhos ate o solo, deixando o campo de visao claro.
    /// - Transicao vertical organica na queda do ceu e impacto das patas (poeira, tremor da floresta e ondulacao).
    /// </summary>
    public sealed class DreamWorldCockroachEscapePresenter : MonoBehaviour
    {
        private static readonly Color CrimsonEyePatrol = new Color(1f, 0.08f, 0.06f, 1f);
        private static readonly Color CrimsonEyeAlert = new Color(1f, 0.28f, 0.14f, 1f);
        private static readonly Color CrimsonBeamPatrol = new Color(1f, 0.08f, 0.06f, 0.52f);
        private static readonly Color CrimsonBeamAlert = new Color(1f, 0.18f, 0.10f, 0.78f);
        private static readonly Color CrimsonSpotPatrol = new Color(1f, 0.10f, 0.07f, 0.62f);
        private static readonly Color CrimsonSpotAlert = new Color(1f, 0.24f, 0.12f, 0.85f);

        private static readonly Color NightmareAmbient = new Color(0.048f, 0.012f, 0.016f, 1f);
        private static readonly Color NightmareFog = new Color(0.024f, 0.006f, 0.010f, 1f);

        private const float CockroachWorldZ = 4.65f;
        private const float CockroachHeightAboveGround = 4.45f;
        private const float SpotWorldZ = -0.14f;

        [SerializeField] private Transform cockroachRoot;
        [SerializeField] private Transform leftEyeAnchor;
        [SerializeField] private Transform rightEyeAnchor;
        [SerializeField] private Renderer leftEyeRenderer;
        [SerializeField] private Renderer rightEyeRenderer;
        [SerializeField] private Transform leftBeamRoot;
        [SerializeField] private Transform rightBeamRoot;
        [SerializeField] private Renderer leftBeamRenderer;
        [SerializeField] private Renderer rightBeamRenderer;
        [SerializeField] private Transform groundSpotRoot;
        [SerializeField] private Renderer groundSpotRenderer;
        [SerializeField] private Light leftEyeSpotLight;
        [SerializeField] private Light rightEyeSpotLight;
        [SerializeField] private Light moonDirectionalLight;
        [SerializeField] private Transform skyBackdropRoot;
        [SerializeField] private Transform moonParallaxRoot;
        [SerializeField] private Transform cloudLayerRoot;
        [SerializeField] private Transform abyssFogRoot;
        [SerializeField] private Transform mudRippleRoot;
        [SerializeField] private Transform[] puddleRipples;
        [SerializeField] private Transform[] tremorProps;
        [SerializeField] private ParticleSystem footstepDustParticles;
        [SerializeField] private ParticleSystem mudSplashParticles;

        private MaterialPropertyBlock eyeBlock;
        private MaterialPropertyBlock beamBlock;
        private MaterialPropertyBlock spotBlock;

        private bool capturedDefaults;
        private Color defaultAmbient;
        private Color defaultFog;
        private Color defaultCameraBg;
        private bool defaultFogEnabled;
        private float defaultFogDensity;
        private float defaultMoonIntensity;
        private Vector3[] tremorBasePositions;
        private Quaternion[] tremorBaseRotations;
        private Vector3[] rippleBaseScales;
        private int lastFootstepCount;
        private int lastMudSplashCount;

        public void Configure(
            Transform cockroach,
            Transform leftEye,
            Transform rightEye,
            Renderer leftEyeRend,
            Renderer rightEyeRend,
            Transform leftBeam,
            Transform rightBeam,
            Renderer leftBeamRend,
            Renderer rightBeamRend,
            Transform groundSpot,
            Renderer groundSpotRend,
            Light leftSpot,
            Light rightSpot,
            Light moonLight,
            Transform skyRoot,
            Transform moonRoot,
            Transform cloudRoot,
            Transform fogRoot,
            Transform mudRipple,
            Transform[] mudPuddleRipples,
            Transform[] forestTremorProps,
            ParticleSystem dustParticles,
            ParticleSystem splashParticles)
        {
            cockroachRoot = cockroach;
            leftEyeAnchor = leftEye;
            rightEyeAnchor = rightEye;
            leftEyeRenderer = leftEyeRend;
            rightEyeRenderer = rightEyeRend;
            leftBeamRoot = leftBeam;
            rightBeamRoot = rightBeam;
            leftBeamRenderer = leftBeamRend;
            rightBeamRenderer = rightBeamRend;
            groundSpotRoot = groundSpot;
            groundSpotRenderer = groundSpotRend;
            leftEyeSpotLight = leftSpot;
            rightEyeSpotLight = rightSpot;
            moonDirectionalLight = moonLight;
            skyBackdropRoot = skyRoot;
            moonParallaxRoot = moonRoot;
            cloudLayerRoot = cloudRoot;
            abyssFogRoot = fogRoot;
            mudRippleRoot = mudRipple;
            puddleRipples = mudPuddleRipples;
            tremorProps = forestTremorProps;
            footstepDustParticles = dustParticles;
            mudSplashParticles = splashParticles;
        }

        private void CaptureBaselineIfNeeded()
        {
            if (capturedDefaults)
            {
                return;
            }

            capturedDefaults = true;
            defaultAmbient = RenderSettings.ambientLight;
            defaultFog = RenderSettings.fogColor;
            defaultCameraBg = Camera.main != null ? Camera.main.backgroundColor : new Color(0.03f, 0.06f, 0.14f, 1f);
            defaultFogEnabled = RenderSettings.fog;
            defaultFogDensity = RenderSettings.fogDensity;
            defaultMoonIntensity = moonDirectionalLight != null ? moonDirectionalLight.intensity : 0.85f;

            if (tremorProps != null)
            {
                tremorBasePositions = new Vector3[tremorProps.Length];
                tremorBaseRotations = new Quaternion[tremorProps.Length];
                for (int i = 0; i < tremorProps.Length; i++)
                {
                    if (tremorProps[i] != null)
                    {
                        tremorBasePositions[i] = tremorProps[i].localPosition;
                        tremorBaseRotations[i] = tremorProps[i].localRotation;
                    }
                }
            }

            if (puddleRipples != null)
            {
                rippleBaseScales = new Vector3[puddleRipples.Length];
                for (int i = 0; i < puddleRipples.Length; i++)
                {
                    if (puddleRipples[i] != null)
                    {
                        rippleBaseScales[i] = puddleRipples[i].localScale;
                    }
                }
            }
        }

        public void UpdateEscape(DreamWorldSimulation sim)
        {
            if (sim == null || cockroachRoot == null)
            {
                return;
            }

            CaptureBaselineIfNeeded();

            bool descending = sim.Phase == DreamWorldPhase.GlideLanding && sim.Y > 980f;
            bool visible = sim.IsInCockroachZone
                || descending
                || (sim.Phase == DreamWorldPhase.GameOver && sim.X >= DreamWorldConfig.MudEscapeStartX - 200f);

            UpdateNightmareAtmosphere(sim, visible);
            SetActiveSafe(cockroachRoot, visible);
            SetActiveSafe(leftBeamRoot, visible);
            SetActiveSafe(rightBeamRoot, visible);
            SetActiveSafe(groundSpotRoot, visible);
            if (leftEyeSpotLight != null && leftEyeSpotLight.enabled != visible)
            {
                leftEyeSpotLight.enabled = visible;
            }

            if (rightEyeSpotLight != null && rightEyeSpotLight.enabled != visible)
            {
                rightEyeSpotLight.enabled = visible;
            }

            UpdateMudSubmergeAndSplash(sim);

            if (!visible)
            {
                lastFootstepCount = sim.CockroachFootstepCount;
                lastMudSplashCount = sim.MudSplashCount;
                return;
            }

            float t = sim.Time;
            float alert = sim.CockroachDetectionLevel;
            float pulse = sim.CockroachEyePulse;
            float impact = sim.CockroachFootstepImpact;

            // Colossal cockroach walks continuously left/right among the 3D dead trees.
            float baseFloorWorldY = DreamWorldCoordinates.ToWorldY(DreamWorldConfig.MudEscapeGroundTop);
            float roachWorldX = DreamWorldCoordinates.ToWorldX(sim.CockroachX);
            float walkBobY = Mathf.Abs(Mathf.Sin(sim.CockroachWalkPhase)) * 0.28f;
            float walkRollZ = Mathf.Sin(sim.CockroachWalkPhase) * 2.2f;
            cockroachRoot.position = new Vector3(
                roachWorldX,
                baseFloorWorldY + CockroachHeightAboveGround + walkBobY - (impact * 0.14f),
                CockroachWorldZ);
            cockroachRoot.rotation = Quaternion.Euler(0f, 0f, walkRollZ);

            float groundScriptY = DreamWorldLayout.MudTerrainTopAt(sim.CockroachBeamX);
            float groundWorldY = DreamWorldCoordinates.ToWorldY(groundScriptY);
            float beamTargetX = DreamWorldCoordinates.ToWorldX(sim.CockroachBeamX);

            // Aim BOTH volumetric 3D God Ray cones & powerful shadow-casting SpotLights from each eye to the playable mud!
            Vector3 leftTarget = new Vector3(beamTargetX - 0.35f, groundWorldY + 0.05f, 0.0f);
            Vector3 rightTarget = new Vector3(beamTargetX + 0.35f, groundWorldY + 0.05f, 0.0f);
            float beamScale = sim.IsCockroachBeamBlockedByRock ? 0.78f : 1.08f;

            AimVolumetricGodRay(leftBeamRoot, leftEyeAnchor, leftTarget, beamScale);
            AimVolumetricGodRay(rightBeamRoot, rightEyeAnchor, rightTarget, beamScale);

            float spotIntensity = (88f + (alert * 52f)) * pulse;
            AimShadowSpotLight(leftEyeSpotLight, leftEyeAnchor, leftTarget, spotIntensity, alert);
            AimShadowSpotLight(rightEyeSpotLight, rightEyeAnchor, rightTarget, spotIntensity, alert);

            if (groundSpotRoot != null)
            {
                float spotWidth = DreamWorldCoordinates.ToWorldLength(sim.CockroachBeamHalfWidth * 2.4f);
                groundSpotRoot.position = new Vector3(beamTargetX, groundWorldY + 0.08f, SpotWorldZ);
                groundSpotRoot.localScale = new Vector3(spotWidth, 0.68f, 1f);
            }

            ApplyCrimsonColors(alert, pulse, sim.IsCockroachBeamBlockedByRock);
            UpdateFootstepImpacts(sim, impact, t);
        }

        private void UpdateNightmareAtmosphere(DreamWorldSimulation sim, bool active)
        {
            float blend = 0f;
            if (sim.IsInCockroachZone || (sim.Phase == DreamWorldPhase.GameOver && sim.X >= DreamWorldConfig.MudEscapeStartX - 200f))
            {
                blend = 1f;
            }
            else if (sim.Phase == DreamWorldPhase.GlideLanding)
            {
                blend = Mathf.Clamp01((sim.Y - 750f) / 850f);
            }

            bool hideSky = blend > 0.65f;
            SetActiveSafe(skyBackdropRoot, !hideSky);
            SetActiveSafe(moonParallaxRoot, !hideSky);
            SetActiveSafe(cloudLayerRoot, !hideSky);
            SetActiveSafe(abyssFogRoot, !hideSky);

            RenderSettings.ambientLight = Color.Lerp(defaultAmbient, NightmareAmbient, blend);
            RenderSettings.fog = blend > 0.02f || defaultFogEnabled;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(defaultFog, NightmareFog, blend);
            RenderSettings.fogDensity = Mathf.Lerp(defaultFogDensity, 0.044f, blend);
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = Color.Lerp(defaultCameraBg, NightmareFog, blend);
            }

            if (moonDirectionalLight != null)
            {
                moonDirectionalLight.intensity = Mathf.Lerp(defaultMoonIntensity, 0.06f, blend);
            }
        }

        private void UpdateMudSubmergeAndSplash(DreamWorldSimulation sim)
        {
            if (mudRippleRoot != null)
            {
                bool showRipple = sim.IsSubmergedInMud || sim.Phase == DreamWorldPhase.MudEnter || sim.Phase == DreamWorldPhase.MudExit;
                SetActiveSafe(mudRippleRoot, showRipple);
                if (showRipple)
                {
                    float groundY = DreamWorldLayout.MudTerrainTopAt(sim.X);
                    float pulse = 1f + (0.16f * Mathf.Sin(sim.Time * 6.5f)) + (sim.CockroachFootstepImpact * 0.25f);
                    mudRippleRoot.position = DreamWorldCoordinates.ToWorldPoint(sim.X, groundY - 6f, -0.26f);
                    mudRippleRoot.localScale = new Vector3(1.28f * pulse, 0.26f, 1f);
                }
            }

            if (sim.MudSplashCount != lastMudSplashCount)
            {
                lastMudSplashCount = sim.MudSplashCount;
                if (mudSplashParticles != null)
                {
                    float groundY = DreamWorldLayout.MudTerrainTopAt(sim.X);
                    mudSplashParticles.transform.position = DreamWorldCoordinates.ToWorldPoint(sim.X, groundY - 8f, -0.22f);
                    mudSplashParticles.Emit(28);
                }
            }
        }

        private void UpdateFootstepImpacts(DreamWorldSimulation sim, float impact, float time)
        {
            if (sim.CockroachFootstepCount != lastFootstepCount)
            {
                lastFootstepCount = sim.CockroachFootstepCount;
                if (footstepDustParticles != null)
                {
                    float dustX = DreamWorldCoordinates.ToWorldX(sim.X + 120f);
                    float dustY = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(sim.X));
                    footstepDustParticles.transform.position = new Vector3(dustX, dustY + 0.15f, 0.9f);
                    footstepDustParticles.Emit(28);
                }
            }

            if (tremorProps != null && tremorBasePositions != null)
            {
                for (int i = 0; i < tremorProps.Length; i++)
                {
                    Transform prop = tremorProps[i];
                    if (prop == null)
                    {
                        continue;
                    }

                    if (impact > 0.001f)
                    {
                        float sway = Mathf.Sin((time * 38f) + (i * 1.7f)) * impact * 2.4f;
                        float jitterX = Mathf.Cos((time * 44f) + i) * impact * 0.05f;
                        prop.localPosition = tremorBasePositions[i] + new Vector3(jitterX, 0f, 0f);
                        prop.localRotation = tremorBaseRotations[i] * Quaternion.Euler(0f, 0f, sway);
                    }
                    else
                    {
                        prop.localPosition = tremorBasePositions[i];
                        prop.localRotation = tremorBaseRotations[i];
                    }
                }
            }

            if (puddleRipples != null && rippleBaseScales != null)
            {
                for (int i = 0; i < puddleRipples.Length; i++)
                {
                    Transform ripple = puddleRipples[i];
                    if (ripple == null)
                    {
                        continue;
                    }

                    float expand = 1f + (impact * 0.10f * Mathf.Abs(Mathf.Sin((time * 16f) + i)));
                    ripple.localScale = new Vector3(
                        rippleBaseScales[i].x * expand,
                        rippleBaseScales[i].y,
                        rippleBaseScales[i].z * expand);
                }
            }
        }

        private static void AimVolumetricGodRay(Transform beamRoot, Transform eyeAnchor, Vector3 targetPos, float lengthScale)
        {
            if (beamRoot == null || eyeAnchor == null)
            {
                return;
            }

            Vector3 origin = eyeAnchor.position + new Vector3(0f, 0f, -0.25f);
            Vector3 delta = targetPos - origin;
            float distance = Mathf.Max(1.0f, delta.magnitude * lengthScale);

            beamRoot.position = origin;
            beamRoot.rotation = Quaternion.FromToRotation(Vector3.down, delta.normalized);
            beamRoot.localScale = new Vector3(1.55f, distance, 1.55f);
        }

        private static void AimShadowSpotLight(Light spot, Transform eyeAnchor, Vector3 targetPos, float intensity, float alert)
        {
            if (spot == null || eyeAnchor == null)
            {
                return;
            }

            // Place the shadow-casting SpotLight slightly in front of the cockroach's eyes so trees/rocks cast crisp shadows onto Yuna's lane!
            spot.transform.position = eyeAnchor.position + new Vector3(0f, 0.15f, -0.55f);
            spot.transform.LookAt(targetPos);
            spot.intensity = intensity;
            spot.spotAngle = Mathf.Lerp(38f, 30f, alert);
            spot.color = Color.Lerp(new Color(1f, 0.12f, 0.08f, 1f), new Color(1f, 0.26f, 0.12f, 1f), alert);
        }

        private void ApplyCrimsonColors(float alert, float pulse, bool blockedByRock)
        {
            eyeBlock ??= new MaterialPropertyBlock();
            beamBlock ??= new MaterialPropertyBlock();
            spotBlock ??= new MaterialPropertyBlock();

            Color eyeColor = Color.Lerp(CrimsonEyePatrol, CrimsonEyeAlert, alert) * pulse;
            eyeColor.a = 1f;

            Color beamColor = Color.Lerp(CrimsonBeamPatrol, CrimsonBeamAlert, alert);
            beamColor.a = Mathf.Clamp01(beamColor.a * pulse);

            Color spotColor = Color.Lerp(CrimsonSpotPatrol, CrimsonSpotAlert, alert);
            spotColor.a = Mathf.Clamp01(spotColor.a * pulse);

            if (blockedByRock && alert < 0.05f)
            {
                beamColor.a *= 0.76f;
                spotColor.a *= 0.45f;
            }

            ApplyColor(leftEyeRenderer, eyeBlock, eyeColor);
            ApplyColor(rightEyeRenderer, eyeBlock, eyeColor);
            ApplyColor(leftBeamRenderer, beamBlock, beamColor);
            ApplyColor(rightBeamRenderer, beamBlock, beamColor);
            ApplyColor(groundSpotRenderer, spotBlock, spotColor);
        }

        private static void ApplyColor(Renderer renderer, MaterialPropertyBlock block, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }

        private static void SetActiveSafe(Transform target, bool active)
        {
            if (target != null && target.gameObject.activeSelf != active)
            {
                target.gameObject.SetActive(active);
            }
        }
    }
}
