using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    public static class CityOrganicCrowdLayout
    {
        public static IReadOnlyList<CityCrowdVisitorSpec> CreateQueue(float span, float depth, int seed)
        {
            var people = new List<CityCrowdVisitorSpec>();
            int columns = Math.Max(2, (int)Math.Ceiling(span));
            int rows = Math.Max(1, (int)Math.Floor(depth / 0.90f));
            float extentX = Math.Max(0f, span * 0.5f - 0.30f);
            float extentZ = Math.Max(0f, depth * 0.5f - 0.34f);
            float spacing = extentX * 2f / (columns - 1);
            float freedom = Math.Max(0f, spacing - 0.70f);
            float jitter = Math.Min(0.06f, freedom * 0.20f);
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < columns; col++)
                {
                    int personSeed = seed + row * 571 + col * 37;
                    float x = -extentX + 2f * extentX * col / (columns - 1);
                    x += (CityCrowdVariation.Unit(personSeed, 0) - 0.5f) * jitter * 2f;
                    float z = rows == 1 ? 0f : -extentZ + 2f * extentZ * row / (rows - 1);
                    z += (CityCrowdVariation.Unit(personSeed, 1) - 0.5f) * 0.24f;
                    if ((row & 1) != 0)
                    {
                        x += (float)Math.Sin(Math.PI * col / (columns - 1)) * Math.Min(0.18f, freedom * 0.25f);
                    }
                    x = Math.Max(-extentX, Math.Min(extentX, x));
                    z = Math.Max(-extentZ, Math.Min(extentZ, z));
                    float conversationYaw = col % 3 == 0 ? -26f : col % 3 == 1 ? 24f : 5f;
                    float yaw = conversationYaw + (CityCrowdVariation.Unit(personSeed, 2) - 0.5f) * 38f;
                    people.Add(new CityCrowdVisitorSpec(x, z, yaw, personSeed));
                }
            }
            return people.AsReadOnly();
        }
    }
}
