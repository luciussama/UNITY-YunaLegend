using System;

namespace YunaLegend.City.Core
{
    public static class CityLightingPilotPolicy
    {
        public const float MinX = -24f;
        public const float MaxX = -3f;
        public const float MinZ = -3f;
        public const float MaxZ = 14f;

        public static bool Contains(float x, float z)
        {
            return x >= MinX && x <= MaxX && z >= MinZ && z <= MaxZ;
        }

        public static bool IsRequested(bool qaEnabled, string url)
        {
            if (!qaEnabled || string.IsNullOrEmpty(url))
            {
                return false;
            }

            int start = url.IndexOf('?');
            if (start < 0)
            {
                return false;
            }

            string query = url.Substring(start + 1).Split('#')[0];
            foreach (string pair in query.Split('&'))
            {
                if (pair == "qa_city_lighting=1")
                {
                    return true;
                }
            }

            return false;
        }
    }
}
