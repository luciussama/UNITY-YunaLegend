using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>Simplifies ordered contour runs without joining separate boundaries.</summary>
    public static class CityCordonLayout
    {
        // Piloto estético da praça (Sérgio, 2026-12-22): onde o cordão do
        // enclosure corre SOBRE a linha da corda de uma fila (CrowdQueue),
        // a corda e os corpos da própria fila já formam a barreira física e
        // visual — o cordão duplicado ali é a "barra em cima de barra" do
        // playtest. Segmento PARALELO e vizinho (ex.: a fila da borda sul,
        // cuja corda corre a ~0,6 m do cordão que sela o corredor) NÃO é
        // duplicado: ele sela outra linha e removê-lo abriu vazamento no
        // teste EveryReachablePlazaComponent (célula a 1,93 m da rota).
        private const float QueueRopeCoverMeters = 0.45f;
        private const float QueueOverlapSampleStepMeters = 0.25f;
        private const float QueueOverlapDropFraction = 0.5f;

        /// <summary>
        /// Drops enclosure cordon segments that run along a crowd-queue
        /// blocker's own rope line (its span-axis center line), where the
        /// queue's rope and bodies already form the barrier. Segments that
        /// merely cross a queue, or run parallel beside it, are kept: they
        /// seal different lines.
        /// </summary>
        public static IReadOnlyList<CityCordonSegment> RemoveQueueOverlaps(
            IReadOnlyList<CityCordonSegment> source, IReadOnlyList<CityStreetBlocker> blockers)
        {
            var queues = new List<CityStreetBlocker>();
            foreach (CityStreetBlocker blocker in blockers)
            {
                if (blocker.Kind == CityBlockerKind.CrowdQueue)
                {
                    queues.Add(blocker);
                }
            }
            if (queues.Count == 0)
            {
                return source;
            }

            var result = new List<CityCordonSegment>(source.Count);
            foreach (CityCordonSegment segment in source)
            {
                if (!MostlyOnAnyQueueRopeLine(segment, queues))
                {
                    result.Add(segment);
                }
            }
            return result.AsReadOnly();
        }

        private static bool MostlyOnAnyQueueRopeLine(CityCordonSegment segment, List<CityStreetBlocker> queues)
        {
            float dx = segment.BX - segment.AX;
            float dz = segment.BZ - segment.AZ;
            float length = (float)System.Math.Sqrt(dx * dx + dz * dz);
            int steps = System.Math.Max(1, (int)System.Math.Ceiling(length / QueueOverlapSampleStepMeters));
            int covered = 0;
            for (int k = 0; k <= steps; k++)
            {
                float t = (float)k / steps;
                float x = segment.AX + dx * t;
                float z = segment.AZ + dz * t;
                foreach (CityStreetBlocker queue in queues)
                {
                    if (DistanceToQueueRopeLine(queue, x, z) <= QueueRopeCoverMeters)
                    {
                        covered++;
                        break;
                    }
                }
            }
            return (float)covered / (steps + 1) >= QueueOverlapDropFraction;
        }

        private static float DistanceToQueueRopeLine(CityStreetBlocker queue, float x, float z)
        {
            // A corda da fila corre pela linha central do eixo MAIOR do
            // bloqueador (o vão da fila), de ponta a ponta.
            float ax, az, bx, bz;
            if (queue.HalfWidth >= queue.HalfDepth)
            {
                ax = queue.CenterX - queue.HalfWidth;
                bx = queue.CenterX + queue.HalfWidth;
                az = bz = queue.CenterZ;
            }
            else
            {
                ax = bx = queue.CenterX;
                az = queue.CenterZ - queue.HalfDepth;
                bz = queue.CenterZ + queue.HalfDepth;
            }
            float abx = bx - ax;
            float abz = bz - az;
            float lenSq = abx * abx + abz * abz;
            float t = lenSq > 0f
                ? ((x - ax) * abx + (z - az) * abz) / lenSq
                : 0f;
            t = System.Math.Max(0f, System.Math.Min(1f, t));
            float px = ax + abx * t - x;
            float pz = az + abz * t - z;
            return (float)System.Math.Sqrt(px * px + pz * pz);
        }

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
