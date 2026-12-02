using UnityEngine;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Conversao unica entre unidades do Documento 06 (Y para baixo) e metros 3D na Unity (Y para cima).
    /// 100 unidades = 1 metro (Yuna = 1.20m, hastes de grama = ~7.8m, gap de espinhos = 3.0m).
    /// </summary>
    public static class DreamWorldCoordinates
    {
        public const float MetersPerUnit = 0.01f;
        public const float GroundReferenceY = 600f;

        public static float ToWorldX(float scriptX)
        {
            return scriptX * MetersPerUnit;
        }

        public static float ToWorldY(float scriptY)
        {
            return (GroundReferenceY - scriptY) * MetersPerUnit;
        }

        public static Vector3 ToWorldPoint(float scriptX, float scriptY, float worldZ = 0f)
        {
            return new Vector3(ToWorldX(scriptX), ToWorldY(scriptY), worldZ);
        }

        public static float ToWorldLength(float scriptLength)
        {
            return scriptLength * MetersPerUnit;
        }
    }
}
