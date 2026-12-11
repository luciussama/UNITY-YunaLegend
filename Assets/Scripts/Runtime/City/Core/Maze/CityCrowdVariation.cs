namespace YunaLegend.City.Core
{
    public static class CityCrowdVariation
    {
        public static float Unit(int seed, int channel)
        {
            unchecked
            {
                uint value = (uint)seed * 747796405u + (uint)channel * 2891336453u + 277803737u;
                value = (value ^ (value >> 16)) * 2246822519u;
                value ^= value >> 13;
                return (value & 0xffffffu) / 16777216f;
            }
        }

        public static int StableSeed(string value)
        {
            unchecked
            {
                int seed = 17;
                foreach (char c in value)
                {
                    seed = seed * 31 + c;
                }
                return seed;
            }
        }
    }
}
