using System;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>
    /// Matematica pura da marcha da barata gigante (Coroço) sobre a pintura frontal.
    /// Cada pata e um segmento em espaco UV (origem inferior-esquerda) com quadril e pe;
    /// a deformacao gira os vertices ao redor do quadril com marcha tripode (dois trios
    /// alternados) e levanta o pe durante o avanco, para a imagem deixar de ser estatica.
    /// </summary>
    public static class DreamWorldCockroachLegMath
    {
        public const int LegCount = 6;

        // Quadris e pes em UV, lidos da pintura T_dw_giant_cockroach_Albedo (vista frontal).
        // Ordem: esquerda-frontal, esquerda-media, esquerda-traseira, direita-frontal, direita-media, direita-traseira.
        private static readonly float[] HipU = { 0.315f, 0.245f, 0.275f, 0.685f, 0.755f, 0.725f };
        private static readonly float[] HipV = { 0.470f, 0.560f, 0.660f, 0.470f, 0.560f, 0.660f };
        private static readonly float[] FootU = { 0.205f, 0.035f, 0.105f, 0.795f, 0.965f, 0.895f };
        private static readonly float[] FootV = { 0.030f, 0.190f, 0.410f, 0.030f, 0.190f, 0.410f };

        // Marcha tripode: trio A (0, 2, 4) em fase 0; trio B (1, 3, 5) em fase PI.
        private static readonly float[] LegPhase = { 0f, (float)Math.PI, 0f, (float)Math.PI, 0f, (float)Math.PI };

        private const float LegRadius = 0.085f;
        private const float SwingAmplitude = 0.115f;
        private const float LiftAmplitude = 0.020f;

        public static void GetLeg(int legIndex, out float hipU, out float hipV, out float footU, out float footV, out float phase)
        {
            int i = Math.Max(0, Math.Min(LegCount - 1, legIndex));
            hipU = HipU[i];
            hipV = HipV[i];
            footU = FootU[i];
            footV = FootV[i];
            phase = LegPhase[i];
        }

        /// <summary>
        /// Peso de influencia de uma pata sobre o ponto UV (0..1): 1 sobre o segmento, caindo a 0
        /// na borda do raio. Tambem devolve a fracao ao longo da pata (0 no quadril, 1 no pe).
        /// </summary>
        public static float LegWeight(int legIndex, float u, float v, out float alongLeg)
        {
            GetLeg(legIndex, out float hipU, out float hipV, out float footU, out float footV, out _);
            float segU = footU - hipU;
            float segV = footV - hipV;
            float segLenSq = (segU * segU) + (segV * segV);
            float t = segLenSq > 0f ? (((u - hipU) * segU) + ((v - hipV) * segV)) / segLenSq : 0f;
            alongLeg = Clamp01(t);
            float closestU = hipU + (segU * alongLeg);
            float closestV = hipV + (segV * alongLeg);
            float du = u - closestU;
            float dv = v - closestV;
            float dist = (float)Math.Sqrt((du * du) + (dv * dv));
            float falloff = 1f - Clamp01(dist / LegRadius);
            return falloff * falloff * (3f - (2f * falloff));
        }

        /// <summary>
        /// Deslocamento UV de um vertice para a fase de marcha dada. intensity escala a passada
        /// (1 patrulha, maior no ataque). O corpo (centro) nao se move; pes tem o maior deslocamento.
        /// </summary>
        public static void Displace(float u, float v, float walkPhase, float intensity, out float du, out float dv)
        {
            du = 0f;
            dv = 0f;
            float clampedIntensity = Math.Max(0f, Math.Min(1.6f, intensity));

            for (int leg = 0; leg < LegCount; leg++)
            {
                float weight = LegWeight(leg, u, v, out float alongLeg);
                if (weight <= 0.001f)
                {
                    continue;
                }

                GetLeg(leg, out float hipU, out float hipV, out _, out _, out float phase);
                float legAngle = walkPhase + phase;
                float swing = SwingAmplitude * clampedIntensity * (float)Math.Sin(legAngle) * weight * alongLeg;
                float lift = LiftAmplitude * clampedIntensity * Math.Max(0f, (float)Math.Sin(legAngle + ((float)Math.PI * 0.5f))) * weight * alongLeg;

                float relU = u - hipU;
                float relV = v - hipV;
                float cos = (float)Math.Cos(swing);
                float sin = (float)Math.Sin(swing);
                du += ((relU * cos) - (relV * sin)) - relU;
                dv += ((relU * sin) + (relV * cos)) - relV + lift;
            }

            // Antenas: balanco suave crescente em direcao as pontas (topo, longe do centro).
            float antennaWeight = AntennaWeight(u, v);
            if (antennaWeight > 0.001f)
            {
                float side = u < 0.5f ? -1f : 1f;
                du += side * 0.006f * clampedIntensity * (float)Math.Sin(walkPhase * 0.5f + (side * 1.3f)) * antennaWeight;
                dv += 0.004f * clampedIntensity * (float)Math.Sin(walkPhase * 0.5f + (side * 2.1f)) * antennaWeight;
            }
        }

        public static float AntennaWeight(float u, float v)
        {
            float topness = Clamp01((v - 0.62f) / 0.38f);
            float sideness = Clamp01((Math.Abs(u - 0.5f) - 0.16f) / 0.34f);
            return topness * sideness;
        }

        private static float Clamp01(float value)
        {
            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }
    }
}
