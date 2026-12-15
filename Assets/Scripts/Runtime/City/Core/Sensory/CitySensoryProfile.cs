using System;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Immutable snapshot translating Yuna's auditory overload and "Fome de ouvido" relief
    /// into deterministic audiovisual parameters for audio, camera, HUD, crowds, and posture.
    /// </summary>
    public readonly struct CitySensoryFrame
    {
        public float MuffleBlend { get; }
        public float OverloadStress { get; }
        public float ReliefGlow { get; }
        public float SanctuaryCalm { get; }
        public float BreathPulse01 { get; }
        public float CameraBreathPullback { get; }
        public float CameraMicroShake { get; }
        public float NoiseRingIntensity { get; }
        public float YunaTension { get; }

        public CitySensoryFrame(
            float muffleBlend,
            float overloadStress,
            float reliefGlow,
            float sanctuaryCalm,
            float breathPulse01,
            float cameraBreathPullback,
            float cameraMicroShake,
            float noiseRingIntensity,
            float yunaTension)
        {
            MuffleBlend = muffleBlend;
            OverloadStress = overloadStress;
            ReliefGlow = reliefGlow;
            SanctuaryCalm = sanctuaryCalm;
            BreathPulse01 = breathPulse01;
            CameraBreathPullback = cameraBreathPullback;
            CameraMicroShake = cameraMicroShake;
            NoiseRingIntensity = noiseRingIntensity;
            YunaTension = yunaTension;
        }
    }

    /// <summary>
    /// Pure deterministic evaluator for the Phase 08 sensory metaphor (no UnityEngine dependency).
    /// </summary>
    public static class CitySensoryEvaluator
    {
        public static CitySensoryFrame Evaluate(CityRun run)
        {
            if (run == null)
            {
                return default;
            }

            bool inSanctuary = run.Phase == CityPhase.Ending || run.Phase == CityPhase.Complete;
            bool inInterior = run.Phase == CityPhase.CatRoomMiniStage || run.Phase == CityPhase.FlowerHouseCinematic;
            if (inSanctuary)
            {
                float calmBreath = 0.5f + 0.5f * (float)Math.Sin(run.ElapsedSeconds * 1.4f);
                return new CitySensoryFrame(
                    muffleBlend: 0f,
                    overloadStress: 0f,
                    reliefGlow: 0.25f * calmBreath,
                    sanctuaryCalm: 1f,
                    breathPulse01: calmBreath,
                    cameraBreathPullback: 0.35f,
                    cameraMicroShake: 0f,
                    noiseRingIntensity: 0f,
                    yunaTension: 0f);
            }

            if (inInterior || run.Phase == CityPhase.Opening)
            {
                return default;
            }

            float muffle = Clamp01(run.AudioMuffleFactor);
            float overload = Clamp01(run.Overload);
            float ambient = Clamp01(run.AmbientNoiseIntensity);

            // Stress ramps cleanly above 0.32 overload and dissolves immediately as earmuffs seal out noise.
            float rawStress = Clamp01((overload - 0.32f) / 0.68f);
            if (run.Phase == CityPhase.OverwhelmedPause)
            {
                rawStress = Math.Max(rawStress, 0.85f);
            }

            float exposure = 1f - SmoothStep(muffle);
            float overloadStress = rawStress * exposure;

            // Slow 4-second calming breath rhythm while wearing the "Fome de ouvido".
            float breathPulse01 = 0.5f + 0.5f * (float)Math.Sin(run.ElapsedSeconds * 1.5707963f);
            float reliefGlow = SmoothStep(muffle) * (0.72f + 0.28f * breathPulse01);

            // Camera gently pulls back ~0.46m when earmuffs activate ("room to breathe").
            float cameraBreathPullback = SmoothStep(muffle) * 0.46f;

            // Micro-shake stays subtle and only appears under high sensory overload without earmuffs.
            float shakeIntensity = overloadStress > 0.35f
                ? (overloadStress - 0.35f) / 0.65f
                : 0f;
            float cameraMicroShake = shakeIntensity * shakeIntensity * 0.055f;

            // Pedestrians radiate harsh visual noise ripples proportional to ambient noise, silenced by earmuffs.
            float noiseRingIntensity = Clamp01((ambient * 0.85f + rawStress * 0.45f) * exposure);

            // Yuna subtly hunches shoulders/chin when overload climbs, relaxing immediately under earmuffs.
            float yunaTension = Clamp01((overload - 0.45f) / 0.55f) * exposure;

            return new CitySensoryFrame(
                muffleBlend: muffle,
                overloadStress: overloadStress,
                reliefGlow: reliefGlow,
                sanctuaryCalm: 0f,
                breathPulse01: breathPulse01,
                cameraBreathPullback: cameraBreathPullback,
                cameraMicroShake: cameraMicroShake,
                noiseRingIntensity: noiseRingIntensity,
                yunaTension: yunaTension);
        }

        private static float SmoothStep(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
