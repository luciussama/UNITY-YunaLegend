using System;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Forma dos arbustos (Sérgio, 2026-12-22): nada de esfera perfeita de
    /// desenho animado. Cada arbusto é um cacho de lobos com a superfície
    /// ondulada por um ruído determinístico — matemática pura, sem RNG,
    /// idêntica em qualquer plataforma e testável sem a Unity.
    /// </summary>
    public static class CityBushShape
    {
        public const int LobeCount = 5;

        /// <summary>
        /// Escala radial da superfície na direção dada (não precisa estar
        /// normalizada). Depende SÓ da direção e da seed: os vértices
        /// duplicados na costura da esfera builtin recebem o mesmo
        /// deslocamento e a malha não abre. Faixa teórica [0.70, 1.30].
        /// </summary>
        public static float RadiusScale(int seed, float dirX, float dirY, float dirZ)
        {
            float len = (float)Math.Sqrt(dirX * dirX + dirY * dirY + dirZ * dirZ);
            if (len < 0.0001f)
            {
                return 1f;
            }

            float x = dirX / len;
            float y = dirY / len;
            float z = dirZ / len;
            float s = seed * 0.61803398875f;
            float n =
                0.14f * (float)Math.Sin(3.1f * x + s * 1.7f) * (float)Math.Sin(2.7f * y + s * 0.9f)
                + 0.10f * (float)Math.Sin(4.3f * z + s * 2.3f) * (float)Math.Sin(3.7f * x - s * 1.1f)
                + 0.06f * (float)Math.Sin(5.9f * y - s * 0.7f) * (float)Math.Sin(5.1f * z + s * 1.3f);
            return 1f + n;
        }

        /// <summary>
        /// Lobo `lobe` do cacho (0 = lobo central elevado; 1..4 ao redor):
        /// deslocamento em unidades do raio do arbusto e escala relativa,
        /// determinísticos por seed (hash LCG estável entre plataformas).
        /// </summary>
        public static void GetLobe(int seed, int lobe,
            out float offsetX, out float offsetY, out float offsetZ, out float scale)
        {
            if (lobe <= 0)
            {
                offsetX = 0f;
                offsetY = 0.16f;
                offsetZ = 0f;
                scale = 0.78f;
                return;
            }

            int h = seed * 31 + lobe * 101 + 7;
            h = h * 1103515245 + 12345;
            float a = ((h >> 8) & 1023) / 1023f;
            h = h * 1103515245 + 12345;
            float b = ((h >> 8) & 1023) / 1023f;
            h = h * 1103515245 + 12345;
            float c = ((h >> 8) & 1023) / 1023f;

            double ang = a * Math.PI * 2.0;
            float dist = 0.34f + 0.30f * b;
            offsetX = (float)Math.Cos(ang) * dist;
            offsetZ = (float)Math.Sin(ang) * dist;
            offsetY = -0.06f + 0.14f * b;
            scale = 0.52f + 0.20f * c;
        }
    }
}
