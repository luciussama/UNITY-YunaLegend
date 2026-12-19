using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Controlador visual e atmosferico 3D da Sequencia Final "A Barata" no Jardim dos Sonhos:
    /// - Barata colossal ocupando quase todo o fundo entre as arvores mortas 3D, caminhando continuamente.
    /// - Feixes e luz do piso recortados pelos abrigos, sem depender de sombras de luzes adicionais.
    /// - Cones volumetricos 3D vermelhos terminando no primeiro abrigo, com area protegida escura.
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
        private Volume impactBlurVolume;
        private VolumeProfile impactBlurProfile;

        private DreamWorldOccludedGroundView occludedGround;
        private DreamWorldCockroachLegAnimator legAnimator;
        private bool sheltersFitted;
        private DreamWorldOccludedBeamView leftOccludedBeam;
        private DreamWorldOccludedBeamView rightOccludedBeam;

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
        private int lastStrikeCount;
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

            if (!sheltersFitted)
            {
                Transform body = cockroachRoot.Find("Cockroach_Body");
                if (body != null)
                {
                    legAnimator = body.GetComponent<DreamWorldCockroachLegAnimator>()
                        ?? body.gameObject.AddComponent<DreamWorldCockroachLegAnimator>();
                    legAnimator.EnsureMesh();
                }

                DreamWorldShelterView.Fit(transform, sim.Layout);
                leftOccludedBeam = leftBeamRoot != null ? new DreamWorldOccludedBeamView(leftBeamRoot, sim.Layout) : null;
                rightOccludedBeam = rightBeamRoot != null ? new DreamWorldOccludedBeamView(rightBeamRoot, sim.Layout) : null;
                occludedGround = groundSpotRoot != null ? new DreamWorldOccludedGroundView(groundSpotRoot) : null;
                sheltersFitted = true;
            }
            CaptureBaselineIfNeeded();

            bool isAttack = sim.Phase == DreamWorldPhase.CockroachAttack
                || (sim.Phase == DreamWorldPhase.GameOver && sim.CockroachAttackAdvance > 0.01f);

            bool inNightmareArea = sim.IsInCockroachZone
                || sim.IsInNightmareCinematic
                || isAttack
                || (sim.Phase == DreamWorldPhase.GameOver && sim.X >= DreamWorldConfig.MudEscapeStartX - 200f);

            UpdateNightmareAtmosphere(sim, inNightmareArea);
            UpdateImpactBlur(sim);

            // During NightmareIntro, the forest is dark and silent (cockroach has not emerged yet!).
            bool showCockroach = sim.IsInCockroachZone
                || sim.Phase == DreamWorldPhase.NightmareReveal
                || isAttack
                || (sim.Phase == DreamWorldPhase.GameOver && sim.X >= DreamWorldConfig.MudEscapeStartX - 200f);

            float revealApproach = sim.Phase == DreamWorldPhase.NightmareReveal
                ? Mathf.SmoothStep(0f, 1f, sim.NightmareRevealProgress)
                : 1f;
            float eyeIgnite = sim.Phase == DreamWorldPhase.NightmareReveal
                ? Mathf.Clamp01((revealApproach - 0.42f) / 0.48f)
                : 1f;
            bool showBeams = showCockroach && eyeIgnite > 0.02f;

            SetActiveSafe(cockroachRoot, showCockroach);
            SetActiveSafe(leftBeamRoot, showBeams);
            SetActiveSafe(rightBeamRoot, showBeams);
            SetActiveSafe(groundSpotRoot, showBeams);
            if (leftEyeSpotLight != null && leftEyeSpotLight.enabled != showBeams)
            {
                leftEyeSpotLight.enabled = showBeams;
            }

            if (rightEyeSpotLight != null && rightEyeSpotLight.enabled != showBeams)
            {
                rightEyeSpotLight.enabled = showBeams;
            }

            // Hide opaque 3D eye spheres during close-up attack lunge so parallax never floats them above the painted eyes.
            bool showEyeSpheres = showBeams && !isAttack;
            if (leftEyeRenderer != null && leftEyeRenderer.enabled != showEyeSpheres)
            {
                leftEyeRenderer.enabled = showEyeSpheres;
            }

            if (rightEyeRenderer != null && rightEyeRenderer.enabled != showEyeSpheres)
            {
                rightEyeRenderer.enabled = showEyeSpheres;
            }

            UpdateMudSubmergeAndSplash(sim);

            if (!showCockroach)
            {
                lastFootstepCount = sim.CockroachFootstepCount;
                lastStrikeCount = sim.CockroachStrikeCount;
                lastMudSplashCount = sim.MudSplashCount;
                return;
            }

            float t = sim.Time;
            float alert = isAttack ? 1f : sim.CockroachDetectionLevel;
            float pulse = sim.CockroachEyePulse;
            float impact = Mathf.Max(sim.CockroachFootstepImpact, sim.CockroachStrikeImpact * 1.45f);

            // Colossal cockroach emerges slowly from deep forest shadows during NightmareReveal (0.28x -> 1.0x),
            // patrols left/right during stealth, and marches forward over the cover rocks to strike Yuna during CockroachAttack!
            float baseFloorWorldY = DreamWorldCoordinates.ToWorldY(DreamWorldConfig.MudEscapeGroundTop);
            float roachWorldX = DreamWorldCoordinates.ToWorldX(sim.CockroachX);
            float walkBobY = Mathf.Abs(Mathf.Sin(sim.CockroachWalkPhase)) * (isAttack ? 0.36f : 0.28f);
            float walkRollZ = Mathf.Sin(sim.CockroachWalkPhase) * (isAttack ? (3.0f + (sim.CockroachAttackAdvance * 3.8f)) : 2.2f);
            float lungePitchX = 0f;
            float roachScale = Mathf.Lerp(0.28f, 1.0f, revealApproach);
            float roachZ = Mathf.Lerp(10.8f, CockroachWorldZ, revealApproach);
            float roachYOffset = Mathf.Lerp(2.15f, CockroachHeightAboveGround, revealApproach);

            if (isAttack)
            {
                float adv = Mathf.SmoothStep(0f, 1f, sim.CockroachAttackAdvance);
                float slamStartNorm = 1.50f / DreamWorldConfig.CockroachAttackDuration;
                float slamSpanNorm = 0.16f / DreamWorldConfig.CockroachAttackDuration;
                float slamT = Mathf.Clamp01((sim.CockroachAttackProgress - slamStartNorm) / slamSpanNorm);
                float slamEase = slamT * slamT * (3f - (2f * slamT));
                float climbArcY = Mathf.Sin(adv * Mathf.PI) * 0.85f;
                float slamDropY = Mathf.Lerp(0f, -2.15f, slamEase);

                roachScale = Mathf.Lerp(1.0f, 1.82f, adv);
                roachZ = Mathf.Lerp(CockroachWorldZ, -0.55f, adv);
                roachYOffset = CockroachHeightAboveGround + climbArcY + slamDropY;
                lungePitchX = Mathf.Lerp(0f, 2.5f, slamEase);
            }

            cockroachRoot.localScale = Vector3.one * roachScale;
            cockroachRoot.position = new Vector3(
                roachWorldX,
                baseFloorWorldY + roachYOffset + walkBobY - (impact * 0.14f),
                roachZ);
            cockroachRoot.rotation = Quaternion.Euler(lungePitchX, 0f, walkRollZ);

            // Patas em marcha tripode: a pintura deixa de ser estatica durante patrulha e ataque.
            legAnimator?.ApplyWalk(
                sim.CockroachWalkPhase,
                (isAttack ? 1.3f : 1f) * Mathf.Clamp01(revealApproach + 0.25f));

            float groundScriptY = DreamWorldLayout.MudTerrainTopAt(sim.CockroachBeamX);
            float groundWorldY = DreamWorldCoordinates.ToWorldY(groundScriptY);
            float beamTargetX = DreamWorldCoordinates.ToWorldX(sim.CockroachBeamX);

            Vector3 leftTarget = new Vector3(beamTargetX - 0.35f, groundWorldY + 0.05f, 0.0f);
            Vector3 rightTarget = new Vector3(beamTargetX + 0.35f, groundWorldY + 0.05f, 0.0f);
            float halfWidth = DreamWorldCoordinates.ToWorldLength(sim.CockroachBeamHalfWidth);
            leftOccludedBeam?.Update(leftEyeAnchor, leftTarget, halfWidth);
            rightOccludedBeam?.Update(rightEyeAnchor, rightTarget, halfWidth);

            // Keep both crimson SpotLights illuminating the surrounding forest/mud; when Yuna is
            // sheltered behind cover, attenuate direct spot intensity slightly while occluded beams
            // and ground gaps hold the shelter interior in penumbra.
            float attackFlare = isAttack ? (1.35f + (sim.CockroachAttackAdvance * 0.45f) + (sim.CockroachStrikeImpact * 0.65f)) : 1f;
            float shelterAttenuation = (sim.IsCockroachBeamBlockedByRock && !isAttack) ? 0.72f : 1f;
            float spotIntensity = (88f + (alert * 52f)) * pulse * eyeIgnite * attackFlare * shelterAttenuation;
            AimShadowSpotLight(leftEyeSpotLight, leftEyeAnchor, leftTarget, spotIntensity, alert);
            AimShadowSpotLight(rightEyeSpotLight, rightEyeAnchor, rightTarget, spotIntensity, alert);

            occludedGround?.Update(sim);

            ApplyCrimsonColors(alert, pulse * Mathf.Max(0.15f, eyeIgnite), sim.IsCockroachBeamBlockedByRock && !isAttack);
            UpdateFootstepImpacts(sim, impact, t);
        }

        private void UpdateNightmareAtmosphere(DreamWorldSimulation sim, bool active)
        {
            float blend = 0f;
            if (active)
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

            if (sim.CockroachStrikeCount != lastStrikeCount)
            {
                lastStrikeCount = sim.CockroachStrikeCount;
                if (footstepDustParticles != null)
                {
                    float dustX = DreamWorldCoordinates.ToWorldX(sim.X);
                    float dustY = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(sim.X));
                    footstepDustParticles.transform.position = new Vector3(dustX, dustY + 0.22f, -0.15f);
                    footstepDustParticles.Emit(54);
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

        private static void AimShadowSpotLight(Light spot, Transform eyeAnchor, Vector3 targetPos, float intensity, float alert)
        {
            if (spot == null || eyeAnchor == null)
            {
                return;
            }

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

            Color eyeColor = Color.Lerp(CrimsonEyePatrol, new Color(1f, 0.14f, 0.08f, 1f), alert);
            eyeColor.r = Mathf.Clamp01(eyeColor.r * pulse);
            eyeColor.g = Mathf.Clamp01(eyeColor.g * Mathf.Min(1.1f, pulse));
            eyeColor.b = Mathf.Clamp01(eyeColor.b * Mathf.Min(1.05f, pulse));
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

        private void UpdateImpactBlur(DreamWorldSimulation sim)
        {
            bool cockroachImpactActive = (sim.Phase == DreamWorldPhase.CockroachAttack && sim.CockroachStrikeCount > 0)
                || (sim.Phase == DreamWorldPhase.GameOver && sim.X >= DreamWorldConfig.MudEscapeStartX - 200f);

            if (!cockroachImpactActive)
            {
                if (impactBlurVolume != null)
                {
                    impactBlurVolume.weight = 0f;
                }

                return;
            }

            EnsureImpactBlurVolume();
            if (impactBlurVolume == null)
            {
                return;
            }

            if (sim.Phase == DreamWorldPhase.GameOver)
            {
                impactBlurVolume.weight = 1f;
            }
            else
            {
                // Ramp swiftly to full heavy blur right as the cockroach strikes Yuna.
                float ramp = Mathf.Clamp01((1f - sim.CockroachStrikeImpact) / 0.16f);
                impactBlurVolume.weight = Mathf.Lerp(0.75f, 1f, ramp);
            }
        }

        private void EnsureImpactBlurVolume()
        {
            if (impactBlurVolume != null)
            {
                return;
            }

            var volGo = new GameObject("CockroachImpactBlurVolume");
            volGo.transform.SetParent(transform, false);
            impactBlurVolume = volGo.AddComponent<Volume>();
            impactBlurVolume.isGlobal = true;
            impactBlurVolume.priority = 120f;
            impactBlurVolume.weight = 0f;

            impactBlurProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var dof = impactBlurProfile.Add<DepthOfField>(overrides: true);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(0.1f);
            dof.focalLength.Override(160f);
            dof.aperture.Override(1.0f);
            dof.bladeCount.Override(5);

            var vignette = impactBlurProfile.Add<Vignette>(overrides: true);
            vignette.color.Override(new Color(0.14f, 0.01f, 0.02f, 1f));
            vignette.intensity.Override(0.56f);
            vignette.smoothness.Override(0.42f);

            var colorAdj = impactBlurProfile.Add<ColorAdjustments>(overrides: true);
            colorAdj.postExposure.Override(-0.30f);
            colorAdj.saturation.Override(-30f);

            impactBlurVolume.sharedProfile = impactBlurProfile;
        }

        private void OnDestroy()
        {
            leftOccludedBeam?.Dispose();
            rightOccludedBeam?.Dispose();
            occludedGround?.Dispose();
            if (impactBlurProfile != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(impactBlurProfile);
                }
                else
                {
                    DestroyImmediate(impactBlurProfile);
                }
            }
        }
    }
}
