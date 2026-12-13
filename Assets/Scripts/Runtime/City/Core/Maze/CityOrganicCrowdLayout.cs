using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    public static class CityOrganicCrowdLayout
    {
        public const float MaximumSpacing = 1.10f;

        public static int GetCount(float span)
        {
            return Math.Max(2, (int)Math.Ceiling(Math.Max(0f, span - 0.60f) / MaximumSpacing) + 1);
        }

        public static CityCrowdVisitorSpec GetVisitor(float span, float depth, int seed, int column)
        {
            int columns = GetCount(span);
            float extentX = Math.Max(0f, span * 0.5f - 0.30f);
            float extentZ = Math.Max(0f, depth * 0.5f - CityCrowdVisitorSpec.BodyRadius);
            float spacing = extentX * 2f / (columns - 1);
            float jitter = Math.Min(0.025f, Math.Max(0f, spacing - 0.70f) * 0.20f);
            int personSeed = seed + column * 37;
            float x = -extentX + 2f * extentX * column / (columns - 1);
            x += (CityCrowdVariation.Unit(personSeed, 0) - 0.5f) * jitter * 2f;
            x = Math.Max(-extentX, Math.Min(extentX, x));
            float z = (CityCrowdVariation.Unit(personSeed, 1) - 0.5f) * 0.24f;
            z = Math.Max(-extentZ, Math.Min(extentZ, z));
            float conversationYaw = column % 3 == 0 ? -26f : column % 3 == 1 ? 24f : 5f;
            float yaw = conversationYaw + (CityCrowdVariation.Unit(personSeed, 2) - 0.5f) * 38f;
            return new CityCrowdVisitorSpec(x, z, yaw, personSeed);
        }

        public static IReadOnlyList<CityCrowdVisitorSpec> SelectDistributed(
            IReadOnlyList<CityCrowdVisitorSpec> source, int targetCount)
        {
            targetCount = Math.Max(0, Math.Min(source.Count, targetCount));
            var chosen = new bool[source.Count];
            var distances = new float[source.Count];
            for (int i = 0; i < distances.Length; i++)
            {
                distances[i] = float.MaxValue;
            }
            int next = 0;
            for (int selected = 0; selected < targetCount; selected++)
            {
                chosen[next] = true;
                CityCrowdVisitorSpec person = source[next];
                float furthest = -1f;
                int candidate = -1;
                for (int i = 0; i < source.Count; i++)
                {
                    if (chosen[i])
                    {
                        continue;
                    }
                    float dx = person.X - source[i].X;
                    float dz = person.Z - source[i].Z;
                    distances[i] = Math.Min(distances[i], dx * dx + dz * dz);
                    if (distances[i] > furthest)
                    {
                        furthest = distances[i];
                        candidate = i;
                    }
                }
                next = candidate;
            }
            var result = new List<CityCrowdVisitorSpec>(targetCount);
            for (int i = 0; i < source.Count; i++)
            {
                if (chosen[i])
                {
                    result.Add(source[i]);
                }
            }
            return result.AsReadOnly();
        }

        public static IReadOnlyList<CityCrowdVisitorSpec> CreateQueue(float span, float depth, int seed)
        {
            var people = new List<CityCrowdVisitorSpec>();
            for (int column = 0; column < GetCount(span); column++)
            {
                people.Add(GetVisitor(span, depth, seed, column));
            }

            return people.AsReadOnly();
        }
    }
}
