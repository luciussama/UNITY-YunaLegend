using System;

namespace YunaLegend.Arena.Core
{
    public readonly struct ArenaMobileCameraFrame
    {
        public float WorldWidth { get; }
        public float CenterX { get; }
        public float LookY { get; }
        public float Distance { get; }

        public ArenaMobileCameraFrame(float width, float centerX, float lookY, float distance)
        {
            WorldWidth = width;
            CenterX = centerX;
            LookY = lookY;
            Distance = distance;
        }
    }

    /// <summary>
    /// Enquadramento dinamico da camera da Arena: mantem Yuna e o inimigo sempre
    /// dentro dos limites da tela, ficando bem proxima quando estao perto e afastando
    /// continuamente conforme se separam (desktop e mobile, retrato e paisagem).
    /// </summary>
    public static class ArenaMobileCameraFraming
    {
        private const float PlayerHalfWidthMeters = 0.65f;
        private const float PlayerHeightMeters = 1.85f;
        private const float DefaultEnemyBodyWidthMeters = 2.40f;
        private const float DefaultEnemyBodyHeightMeters = 2.50f;
        private const float ArenaHalfExtentMeters = 7.40f;
        private const float MaxArenaWidthMeters = 17.60f;

        public static ArenaMobileCameraFrame Evaluate(
            float playerX,
            float playerY,
            float enemyX,
            float enemyY,
            float aspect,
            bool longAttack)
        {
            return Evaluate(
                playerX,
                playerY,
                enemyX,
                enemyY,
                aspect,
                longAttack,
                DefaultEnemyBodyWidthMeters,
                DefaultEnemyBodyHeightMeters,
                isMobile: true);
        }

        public static ArenaMobileCameraFrame Evaluate(
            float playerX,
            float playerY,
            float enemyX,
            float enemyY,
            float aspect,
            bool longAttack,
            float enemyBodyWidthMeters,
            float enemyBodyHeightMeters,
            bool isMobile)
        {
            aspect = Math.Max(0.45f, aspect);
            bool portrait = aspect < 1f;

            float enemyHalfW = Math.Max(0.75f, enemyBodyWidthMeters * 0.54f);
            float minX = Math.Min(playerX - PlayerHalfWidthMeters, enemyX - enemyHalfW);
            float maxX = Math.Max(playerX + PlayerHalfWidthMeters, enemyX + enemyHalfW);
            float rawSpanX = maxX - minX;
            float rawCenterX = (minX + maxX) * 0.5f;

            float edgePaddingX = portrait ? 0.60f : (isMobile ? 1.10f : 0.90f);
            if (longAttack)
            {
                edgePaddingX += portrait ? 0.35f : 0.55f;
            }

            float horizontalWidth = rawSpanX + edgePaddingX;

            float minY = Math.Min(playerY, enemyY);
            float maxY = Math.Max(
                playerY + PlayerHeightMeters,
                enemyY + Math.Max(2.15f, enemyBodyHeightMeters));
            float verticalSpan = Math.Max(2.15f, maxY - minY);

            float minWorldHeight = portrait
                ? Math.Max(4.20f, verticalSpan + 1.60f)
                : (isMobile
                    ? Math.Max(3.40f, verticalSpan + 1.05f)
                    : Math.Max(3.10f, verticalSpan + 0.95f));
            float widthFromHeight = minWorldHeight * aspect;

            float minCloseWidth = portrait ? 3.40f : 4.20f;
            float width = Math.Max(minCloseWidth, Math.Max(horizontalWidth, widthFromHeight));
            width = Math.Min(MaxArenaWidthMeters, width);

            float maxCenterOffset = Math.Max(0.80f, ArenaHalfExtentMeters - width * 0.42f);
            float centerX = Math.Max(-maxCenterOffset, Math.Min(maxCenterOffset, rawCenterX));

            float halfMargin = edgePaddingX * 0.5f;
            float requiredHalfWidth = Math.Max(
                Math.Abs(minX - centerX),
                Math.Abs(maxX - centerX)) + halfMargin;
            width = Math.Max(width, requiredHalfWidth * 2f);

            float fov = portrait ? 44f : 34f;
            float distance = width * 0.5f / ((float)Math.Tan(fov * 0.5f * Math.PI / 180f) * aspect);

            float lookY = portrait
                ? Math.Max(0.75f, (minY + maxY) * 0.42f)
                : Math.Max(0.95f, (minY + maxY) * 0.50f + (isMobile ? 0.14f : 0.08f));

            return new ArenaMobileCameraFrame(width, centerX, lookY, distance);
        }

        public static float SmoothingFactor(float deltaTime, float speed)
        {
            return 1f - (float)Math.Exp(-Math.Max(0f, deltaTime) * Math.Max(0f, speed));
        }
    }
}
