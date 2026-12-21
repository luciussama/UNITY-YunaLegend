using System;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Classes de solo da máscara por pixel da auditoria do guardrail
    /// (regra canônica 24, 2026-12-21). Os valores numéricos são os
    /// mesmos da legenda da auditoria
    /// (docs/ia/flowerhouse-audit-guardrail-2026-12-21/legenda_classes.json):
    /// 1 = chão, 2 = vegetação, 3 = objeto, 4 = água, 5 = fundo/cenário.
    /// </summary>
    public enum FlowerHouseGroundClass : byte
    {
        Unknown = 0,
        Floor = 1,
        Vegetation = 2,
        Object = 3,
        Water = 4,
        Backdrop = 5
    }

    /// <summary>
    /// Grade de classes de solo da FlowerHouse derivada da máscara por
    /// pixel da auditoria (mask_mundo_classes.npy, grade de 0,05 m)
    /// reduzida para 0,10 m por maioria de bloco 2x2 — desempate com
    /// prioridade Chão &gt; Vegetação &gt; Objeto &gt; Água &gt; Fundo,
    /// para tufos decorativos pintados sobre a pedra (dúvida D6 da
    /// auditoria) não virarem "vegetação" na borda dos caminhos.
    ///
    /// Cobertura: X [-15.6, +15.6], Z [-3.0, +75.0] (retângulo inteiro
    /// dos dois painéis, não só o jogável). Índice da célula:
    /// iz * Width + ix, com a linha 0 no SUL (Z mínimo), igual ao
    /// arquivo flowerhouse_ground_mask.bytes gerado da máscara.
    ///
    /// LIMITE HONESTO (auditoria, seção 6): a classe Vegetação funde
    /// folhagem, florações e solo de canteiro — a máscara NÃO separa
    /// "grama rasteira" de "canteiro de flores". Quem consome esta
    /// grade sabe a classe do pixel, não a altura da planta.
    /// </summary>
    public sealed class FlowerHouseGroundMask
    {
        // Geometria do asset embutido (flowerhouse_ground_mask.bytes).
        public const int EmbeddedWidth = 312;
        public const int EmbeddedHeight = 780;
        public const float EmbeddedOriginX = -15.6f;
        public const float EmbeddedOriginZ = -3.0f;
        public const float EmbeddedCellSize = 0.10f;
        public const int EmbeddedCellCount = EmbeddedWidth * EmbeddedHeight;

        private readonly byte[] _cells;

        public int Width { get; }
        public int Height { get; }
        public float OriginX { get; }
        public float OriginZ { get; }
        public float CellSize { get; }

        public FlowerHouseGroundMask(byte[] cells, int width, int height, float originX, float originZ, float cellSize)
        {
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            if (width <= 0 || height <= 0 || cells.Length != width * height)
            {
                throw new ArgumentException("A grade precisa ter exatamente width*height células.", nameof(cells));
            }

            if (cellSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize));
            }

            _cells = cells;
            Width = width;
            Height = height;
            OriginX = originX;
            OriginZ = originZ;
            CellSize = cellSize;
        }

        /// <summary>
        /// Fábrica da grade embutida: valida o tamanho exato do asset
        /// antes de aceitar os bytes (asset trocado/corrompido = null,
        /// e o chamador degrada sem o efeito, nunca com dado errado).
        /// </summary>
        public static FlowerHouseGroundMask TryCreateEmbedded(byte[] cells)
        {
            if (cells == null || cells.Length != EmbeddedCellCount)
            {
                return null;
            }

            return new FlowerHouseGroundMask(
                cells, EmbeddedWidth, EmbeddedHeight, EmbeddedOriginX, EmbeddedOriginZ, EmbeddedCellSize);
        }

        public FlowerHouseGroundClass ClassAt(float worldX, float worldZ)
        {
            int ix = (int)Math.Floor((worldX - OriginX) / CellSize);
            int iz = (int)Math.Floor((worldZ - OriginZ) / CellSize);
            if (ix < 0 || ix >= Width || iz < 0 || iz >= Height)
            {
                return FlowerHouseGroundClass.Unknown;
            }

            return (FlowerHouseGroundClass)_cells[iz * Width + ix];
        }

        public bool IsVegetationAt(float worldX, float worldZ)
        {
            return ClassAt(worldX, worldZ) == FlowerHouseGroundClass.Vegetation;
        }

        /// <summary>
        /// Fração das células de Vegetação dentro do disco (amostrado
        /// no centro de cada célula da grade). É a medida que dirige a
        /// intensidade do efeito de grama: 0 = disco todo fora da
        /// vegetação; 1 = disco inteiro sobre vegetação.
        /// </summary>
        public float VegetationFractionAround(float worldX, float worldZ, float radius)
        {
            if (radius <= 0f)
            {
                return IsVegetationAt(worldX, worldZ) ? 1f : 0f;
            }

            int ix0 = (int)Math.Floor((worldX - radius - OriginX) / CellSize);
            int ix1 = (int)Math.Floor((worldX + radius - OriginX) / CellSize);
            int iz0 = (int)Math.Floor((worldZ - radius - OriginZ) / CellSize);
            int iz1 = (int)Math.Floor((worldZ + radius - OriginZ) / CellSize);
            ix0 = Math.Max(ix0, 0);
            iz0 = Math.Max(iz0, 0);
            ix1 = Math.Min(ix1, Width - 1);
            iz1 = Math.Min(iz1, Height - 1);
            if (ix1 < ix0 || iz1 < iz0)
            {
                return 0f;
            }

            float radiusSq = radius * radius;
            int inside = 0;
            int vegetation = 0;
            for (int iz = iz0; iz <= iz1; iz++)
            {
                float cz = OriginZ + (iz + 0.5f) * CellSize;
                float dz = cz - worldZ;
                for (int ix = ix0; ix <= ix1; ix++)
                {
                    float cx = OriginX + (ix + 0.5f) * CellSize;
                    float dx = cx - worldX;
                    if (dx * dx + dz * dz > radiusSq)
                    {
                        continue;
                    }

                    inside++;
                    if (_cells[iz * Width + ix] == (byte)FlowerHouseGroundClass.Vegetation)
                    {
                        vegetation++;
                    }
                }
            }

            return inside == 0 ? 0f : vegetation / (float)inside;
        }
    }
}
