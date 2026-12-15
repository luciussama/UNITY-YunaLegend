using System;

namespace YunaLegend.DreamWorld.Core
{
    public readonly struct DreamWorldStalkSlice
    {
        public readonly float CenterX;
        public readonly float CenterZ;
        public readonly float HalfWidthX;
        public readonly float HalfDepthZ;

        public DreamWorldStalkSlice(float centerX, float centerZ, float halfWidthX, float halfDepthZ)
        {
            CenterX = centerX;
            CenterZ = centerZ;
            HalfWidthX = halfWidthX;
            HalfDepthZ = halfDepthZ;
        }
    }

    /// <summary>
    /// Perfil transversal 3D exato da malha dw_grass_stalk.obj (25 fatias por intersecao triangulo-plano
    /// de localY = -2.180 ate +0.980). Permite que Yuna acompanhe cada curva, no e variacao de espessura
    /// entre a lamina superior larga e o caule inferior fino sem PhysX/MeshCollider.
    /// </summary>
    public static class DreamWorldStalkProfile
    {
        private const float MinY = -2.180f;
        private const float MaxY = 0.980f;

        // Coordenadas X ja convertidas para o sistema left-handed importado pela Unity (unityX = -objX).
        private static readonly float[] CenterXs =
        {
             0.0226f,  0.0190f,  0.0194f,  0.0217f,  0.0241f,
             0.0255f,  0.0267f,  0.0280f,  0.0292f,  0.0316f,
             0.0344f,  0.0364f,  0.0381f,  0.0397f,  0.0417f,
             0.0431f,  0.0466f,  0.0510f,  0.0461f,  0.0431f,
             0.0383f,  0.0252f, -0.0409f, -0.0528f,  0.0278f,
        };

        private static readonly float[] CenterZs =
        {
            -0.0010f, -0.0042f, -0.0043f, -0.0037f, -0.0038f,
            -0.0039f, -0.0039f, -0.0040f, -0.0036f, -0.0035f,
            -0.0035f, -0.0036f, -0.0036f, -0.0036f, -0.0038f,
            -0.0040f, -0.0035f, -0.0039f, -0.0045f, -0.0051f,
            -0.0053f, -0.0044f, -0.0040f, -0.0006f, -0.0012f,
        };

        private static readonly float[] HalfXs =
        {
            0.0259f, 0.0371f, 0.0389f, 0.0386f, 0.0384f,
            0.0388f, 0.0391f, 0.0395f, 0.0398f, 0.0389f,
            0.0376f, 0.0362f, 0.0351f, 0.0342f, 0.0343f,
            0.0349f, 0.0392f, 0.0394f, 0.0318f, 0.0329f,
            0.0297f, 0.0361f, 0.0489f, 0.0190f, 0.0046f,
        };

        private static readonly float[] HalfZs =
        {
            0.0307f, 0.0363f, 0.0390f, 0.0396f, 0.0395f,
            0.0394f, 0.0392f, 0.0391f, 0.0388f, 0.0382f,
            0.0372f, 0.0363f, 0.0353f, 0.0347f, 0.0348f,
            0.0350f, 0.0399f, 0.0417f, 0.0327f, 0.0324f,
            0.0324f, 0.0337f, 0.0713f, 0.0710f, 0.0218f,
        };

        public static DreamWorldStalkSlice Evaluate(float localY)
        {
            int last = CenterXs.Length - 1;
            float norm = DreamWorldMath.Clamp((localY - MinY) / (MaxY - MinY), 0f, 1f);
            float fIdx = norm * last;
            int i0 = (int)Math.Floor(fIdx);
            int i1 = Math.Min(last, i0 + 1);
            float t = fIdx - i0;

            return new DreamWorldStalkSlice(
                DreamWorldMath.Lerp(CenterXs[i0], CenterXs[i1], t),
                DreamWorldMath.Lerp(CenterZs[i0], CenterZs[i1], t),
                DreamWorldMath.Lerp(HalfXs[i0], HalfXs[i1], t),
                DreamWorldMath.Lerp(HalfZs[i0], HalfZs[i1], t));
        }
    }
}
