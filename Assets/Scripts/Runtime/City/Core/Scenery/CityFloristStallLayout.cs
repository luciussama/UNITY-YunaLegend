namespace YunaLegend.City.Core
{
    /// <summary>
    /// Banca da florista (Sérgio, 2026-12-22): o carrinho de flores da
    /// praça e a antiga barricada de caixas/barris viviam a meio metro um
    /// do outro, com os modelos invadindo as caixas de colisão conforme o
    /// estado do carrinho — "sem consistência". A banca funde os dois
    /// numa composição só: plataforma + estoque + dossel fixos, e o
    /// carrinho ganha uma VAGA marcada por vigas de estacionamento.
    /// As vigas são calculadas da área varrida real do carrinho
    /// (staging, fechado e aberto pelo fone) — ficam fora dela por
    /// construção, em qualquer estado.
    /// </summary>
    public static class CityFloristStallLayout
    {
        public const string StallBlockerId = "blk_decoy_16_plaza_e";
        public const string BerthCartId = "blk_plaza_03_cart";
        public const float BeamHalfWidth = 0.07f;
        public const float BeamClearance = 0.14f;

        /// <summary>União das caixas do carrinho nos três estados.</summary>
        public static void GetCartSweptAabb(CityStreetBlocker cart,
            out float minX, out float maxX, out float minZ, out float maxZ)
        {
            CityBlockerGeometry.GetBody(cart, 1f, 0f, 0,
                out float x, out float z, out float hw, out float hd);
            minX = x - hw;
            maxX = x + hw;
            minZ = z - hd;
            maxZ = z + hd;

            CityBlockerGeometry.GetBody(cart, 0f, 0f, 0,
                out x, out z, out hw, out hd);
            if (x - hw < minX) minX = x - hw;
            if (x + hw > maxX) maxX = x + hw;
            if (z - hd < minZ) minZ = z - hd;
            if (z + hd > maxZ) maxZ = z + hd;

            CityBlockerGeometry.GetBody(cart, 1f, 1f, 0,
                out x, out z, out hw, out hd);
            if (x - hw < minX) minX = x - hw;
            if (x + hw > maxX) maxX = x + hw;
            if (z - hd < minZ) minZ = z - hd;
            if (z + hd > maxZ) maxZ = z + hd;
        }

        /// <summary>
        /// Vigas da vaga: centros X (oeste/leste), centro Z e comprimento,
        /// em coordenadas do mundo, a partir da área varrida do carrinho.
        /// </summary>
        public static void GetBerthBeams(CityStreetBlocker cart,
            out float westCenterX, out float eastCenterX,
            out float centerZ, out float lengthZ)
        {
            GetCartSweptAabb(cart, out float minX, out float maxX, out float minZ, out float maxZ);
            westCenterX = minX - BeamClearance - BeamHalfWidth;
            eastCenterX = maxX + BeamClearance + BeamHalfWidth;
            centerZ = (minZ + maxZ) * 0.5f;
            lengthZ = (maxZ - minZ) + 0.3f;
        }
    }
}
