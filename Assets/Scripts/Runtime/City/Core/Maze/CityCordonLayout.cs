using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>Simplifies ordered contour runs without joining separate boundaries.</summary>
    public static class CityCordonLayout
    {
        public static IReadOnlyList<CityCordonSegment> Simplify(IReadOnlyList<CityCordonSegment> source, float tolerance)
        {
            var result = new List<CityCordonSegment>();
            int start = 0;
            while (start < source.Count)
            {
                int end = start;
                while (end + 1 < source.Count && source[end].BX == source[end + 1].AX && source[end].BZ == source[end + 1].AZ)
                {
                    end++;
                }
                SimplifyRun(source, start, end, tolerance, result);
                start = end + 1;
            }
            return result.AsReadOnly();
        }

        private static void SimplifyRun(IReadOnlyList<CityCordonSegment> source, int start, int end,
            float tolerance, List<CityCordonSegment> result)
        {
            var keep = new bool[end - start + 2];
            keep[0] = true;
            keep[keep.Length - 1] = true;
            var pending = new Stack<(int A, int B)>();
            pending.Push((start, end + 1));
            while (pending.Count > 0)
            {
                var range = pending.Pop();
                float ax = source[range.A].AX;
                float az = source[range.A].AZ;
                float bx = source[range.B - 1].BX;
                float bz = source[range.B - 1].BZ;
                var chord = new CityCordonSegment(ax, az, bx, bz);
                float largest = tolerance * tolerance;
                int split = -1;
                for (int i = range.A + 1; i < range.B; i++)
                {
                    float x = source[i].AX;
                    float z = source[i].AZ;
                    chord.ClosestPoint(x, z, out float cx, out float cz);
                    float distanceSq = (x - cx) * (x - cx) + (z - cz) * (z - cz);
                    if (distanceSq > largest)
                    {
                        largest = distanceSq;
                        split = i;
                    }
                }
                if (split >= 0)
                {
                    keep[split - start] = true;
                    pending.Push((range.A, split));
                    pending.Push((split, range.B));
                }
            }
            int previous = start;
            for (int i = start + 1; i <= end + 1; i++)
            {
                if (keep[i - start])
                {
                    result.Add(new CityCordonSegment(source[previous].AX, source[previous].AZ,
                        source[i - 1].BX, source[i - 1].BZ));
                    previous = i;
                }
            }
        }
    }
}
