using System;
using System.Collections.Generic;

namespace YunaLegend.DreamWorld.Core
{
    public enum DreamWorldSectionKind
    {
        Clearing,
        Grass,
        Wind,
        Beetle,
        Bee,
        Web,
        Branch,
        Glide
    }

    public enum DreamWorldClimberKind
    {
        Grass,
        Web
    }

    public enum DreamWorldPlatformKind
    {
        Ground,
        RestLeaf,
        TakeoffBranch,
        Finish
    }

    public sealed class DreamWorldSectionSpec
    {
        public DreamWorldSectionSpec(string id, string title, DreamWorldSectionKind kind, float startX, float endX)
        {
            Id = id;
            Title = title;
            Kind = kind;
            StartX = startX;
            EndX = endX;
        }

        public string Id { get; }
        public string Title { get; }
        public DreamWorldSectionKind Kind { get; }
        public float StartX { get; }
        public float EndX { get; }
    }

    /// <summary>Suporte vertical escalavel (haste de grama ou fio de teia) com balanco senoidal.</summary>
    public sealed class DreamWorldClimberSpec
    {
        public DreamWorldClimberSpec(
            string id,
            DreamWorldClimberKind kind,
            int sectionIndex,
            float baseX,
            float top,
            float bottom,
            float amplitude,
            float period,
            float phase)
        {
            Id = id;
            Kind = kind;
            SectionIndex = sectionIndex;
            BaseX = baseX;
            Top = top;
            Bottom = bottom;
            Amplitude = amplitude;
            Period = period;
            Phase = phase;
        }

        public string Id { get; }
        public DreamWorldClimberKind Kind { get; }
        public int SectionIndex { get; }
        public float BaseX { get; }
        public float Top { get; }
        public float Bottom { get; }
        public float Amplitude { get; }
        public float Period { get; }
        public float Phase { get; }

        /// <summary>Fator 0 (base) a 1 (topo): quanto mais alto, maior o deslocamento do balanco.</summary>
        public float HeightFactor(float y)
        {
            float span = Bottom - Top;
            if (span <= 0f)
            {
                return 0f;
            }

            return DreamWorldMath.Clamp01((Bottom - y) / span);
        }

        public float XAt(float y, float time)
        {
            return BaseX + (Amplitude * HeightFactor(y) * (float)Math.Sin(Omega * time + Phase));
        }

        public float SwayVelocityAt(float y, float time)
        {
            return Amplitude * HeightFactor(y) * Omega * (float)Math.Cos(Omega * time + Phase);
        }

        /// <summary>Angulo (rad) de inclinacao visual do talo, positivo quando o topo vai para a direita.</summary>
        public float LeanRadians(float time)
        {
            float span = Math.Max(1f, Bottom - Top);
            return (float)Math.Atan2(Amplitude * Math.Sin(Omega * time + Phase), span);
        }

        private float Omega => Period > 0f ? (float)(2.0 * Math.PI / Period) : 0f;
    }

    /// <summary>Superficie horizontal segura (clareira, folhas de descanso, galho de decolagem).</summary>
    public sealed class DreamWorldPlatformSpec
    {
        public DreamWorldPlatformSpec(string id, DreamWorldPlatformKind kind, float left, float width, float top, int checkpointIndex)
        {
            Id = id;
            Kind = kind;
            Left = left;
            Width = width;
            Top = top;
            CheckpointIndex = checkpointIndex;
        }

        public string Id { get; }
        public DreamWorldPlatformKind Kind { get; }
        public float Left { get; }
        public float Width { get; }
        public float Top { get; }
        public int CheckpointIndex { get; }
        public float Right => Left + Width;
        public float CenterX => Left + (Width * 0.5f);
    }

    /// <summary>Besouro de transporte: espera o pouso, aguarda a decolagem e voa em arco ate o destino.</summary>
    public sealed class DreamWorldBeetleSpec
    {
        public DreamWorldBeetleSpec(string id, float startX, float startY, float endX, float endY, float duration, float arc, float wave)
        {
            Id = id;
            StartX = startX;
            StartY = startY;
            EndX = endX;
            EndY = endY;
            Duration = duration;
            Arc = arc;
            Wave = wave;
        }

        public string Id { get; }
        public float StartX { get; }
        public float StartY { get; }
        public float EndX { get; }
        public float EndY { get; }
        public float Duration { get; }
        public float Arc { get; }
        public float Wave { get; }

        public DreamWorldPoint PositionAt(float progress)
        {
            float p = DreamWorldMath.Clamp01(progress);
            float eased = p * p * (3f - (2f * p));
            float x = StartX + ((EndX - StartX) * eased);
            float y = StartY + ((EndY - StartY) * eased)
                + (Arc * (float)Math.Sin(Math.PI * p))
                + (Wave * (float)Math.Sin(2.0 * Math.PI * p));
            return new DreamWorldPoint(x, y);
        }
    }

    /// <summary>Abelha amiga com cotonete: dorso felpudo como plataforma movel vertical.</summary>
    public sealed class DreamWorldBeeSpec
    {
        public DreamWorldBeeSpec(string id, float x, float baseY, float phase)
        {
            Id = id;
            X = x;
            BaseY = baseY;
            Phase = phase;
        }

        public string Id { get; }
        public float X { get; }
        public float BaseY { get; }
        public float Phase { get; }

        public float TopAt(float time)
        {
            double omega = 2.0 * Math.PI / DreamWorldConfig.BeePeriod;
            return BaseY + (DreamWorldConfig.BeeAmplitude * (float)Math.Sin((omega * time) + Phase));
        }
    }

    public enum DreamWorldSpiderState
    {
        Descending,
        Low,
        Ascending,
        High
    }

    /// <summary>Aranhazinha que patrulha um fio de teia em ciclo de 9s.</summary>
    public sealed class DreamWorldSpiderSpec
    {
        public DreamWorldSpiderSpec(string id, int climberIndex, float timeOffset)
        {
            Id = id;
            ClimberIndex = climberIndex;
            TimeOffset = timeOffset;
        }

        public string Id { get; }
        public int ClimberIndex { get; }
        public float TimeOffset { get; }

        public float CycleTime(float time)
        {
            float cycle = DreamWorldConfig.SpiderCycle;
            float t = (time + TimeOffset) % cycle;
            return t < 0f ? t + cycle : t;
        }

        public DreamWorldSpiderState StateAt(float time)
        {
            float t = CycleTime(time);
            if (t < 1.8f)
            {
                return DreamWorldSpiderState.Descending;
            }

            if (t < 5.2f)
            {
                return DreamWorldSpiderState.Low;
            }

            return t < 7.0f ? DreamWorldSpiderState.Ascending : DreamWorldSpiderState.High;
        }

        public float YAt(float time)
        {
            float t = CycleTime(time);
            float high = DreamWorldConfig.SpiderHighY;
            float low = DreamWorldConfig.SpiderLowY;
            switch (StateAt(time))
            {
                case DreamWorldSpiderState.Descending:
                    return high + ((low - high) * (t / 1.8f));
                case DreamWorldSpiderState.Low:
                    return low;
                case DreamWorldSpiderState.Ascending:
                    return low + ((high - low) * ((t - 5.2f) / 1.8f));
                default:
                    return high;
            }
        }
    }

    /// <summary>Par de galhos espinhosos (superior e inferior) com abertura central.</summary>
    public sealed class DreamWorldThornPairSpec
    {
        public DreamWorldThornPairSpec(string id, float x, float centerY, float gap)
        {
            Id = id;
            X = x;
            CenterY = centerY;
            Gap = gap;
        }

        public string Id { get; }
        public float X { get; }
        public float CenterY { get; }
        public float Gap { get; }
    }

    public readonly struct DreamWorldPoint
    {
        public DreamWorldPoint(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
    }

    public sealed class DreamWorldLayoutSpec
    {
        public List<DreamWorldSectionSpec> Sections { get; } = new List<DreamWorldSectionSpec>();
        public List<DreamWorldClimberSpec> Climbers { get; } = new List<DreamWorldClimberSpec>();
        public List<DreamWorldPlatformSpec> Platforms { get; } = new List<DreamWorldPlatformSpec>();
        public List<DreamWorldBeetleSpec> Beetles { get; } = new List<DreamWorldBeetleSpec>();
        public List<DreamWorldBeeSpec> Bees { get; } = new List<DreamWorldBeeSpec>();
        public List<DreamWorldSpiderSpec> Spiders { get; } = new List<DreamWorldSpiderSpec>();
        public List<DreamWorldThornPairSpec> Thorns { get; } = new List<DreamWorldThornPairSpec>();

        public DreamWorldPlatformSpec FindCheckpoint(int index)
        {
            foreach (DreamWorldPlatformSpec platform in Platforms)
            {
                if (platform.CheckpointIndex == index)
                {
                    return platform;
                }
            }

            return Platforms[0];
        }

        /// <summary>Altitude central do corredor de vento (interpolada entre pares de espinhos).</summary>
        public float CorridorCenterAt(float x)
        {
            if (Thorns.Count == 0)
            {
                return 470f;
            }

            DreamWorldThornPairSpec first = Thorns[0];
            if (x <= first.X)
            {
                float t = DreamWorldMath.Clamp01((x - DreamWorldConfig.GlideStartX) / (first.X - DreamWorldConfig.GlideStartX));
                return DreamWorldMath.Lerp(430f, first.CenterY, t);
            }

            for (int i = 1; i < Thorns.Count; i++)
            {
                DreamWorldThornPairSpec next = Thorns[i];
                if (x <= next.X)
                {
                    DreamWorldThornPairSpec prev = Thorns[i - 1];
                    return DreamWorldMath.Lerp(prev.CenterY, next.CenterY, (x - prev.X) / (next.X - prev.X));
                }
            }

            DreamWorldThornPairSpec last = Thorns[Thorns.Count - 1];
            float exitT = DreamWorldMath.Clamp01((x - last.X) / 300f);
            return DreamWorldMath.Lerp(last.CenterY, 470f, exitT);
        }
    }

    internal static class DreamWorldMath
    {
        public static float Clamp01(float value)
        {
            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }

        public static float Clamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + ((b - a) * Clamp01(t));
        }

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            float delta = target - current;
            if (Math.Abs(delta) <= maxDelta)
            {
                return target;
            }

            return current + (Math.Sign(delta) * maxDelta);
        }
    }
}
