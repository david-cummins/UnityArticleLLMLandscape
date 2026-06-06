using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools
{
    public static class GuidedPerlinHeightmapStats
    {
        public const int DefaultHistogramBins = 10;
        public const int DecileCount = 11;

        public readonly struct HeightmapDistribution
        {
            public readonly int sampleCount;
            public readonly float min;
            public readonly float max;
            public readonly float mean;
            public readonly float[] deciles;
            public readonly int[] histogramCounts;
            public readonly float histogramMin;
            public readonly float histogramMax;

            public HeightmapDistribution(
                int sampleCount,
                float min,
                float max,
                float mean,
                float[] deciles,
                int[] histogramCounts,
                float histogramMin,
                float histogramMax)
            {
                this.sampleCount = sampleCount;
                this.min = min;
                this.max = max;
                this.mean = mean;
                this.deciles = deciles;
                this.histogramCounts = histogramCounts;
                this.histogramMin = histogramMin;
                this.histogramMax = histogramMax;
            }
        }

        public static HeightmapDistribution Analyze(float[,] heights, int histogramBins = DefaultHistogramBins)
        {
            if (heights == null || heights.Length == 0)
            {
                return default;
            }

            int rows = heights.GetLength(0);
            int cols = heights.GetLength(1);
            int count = rows * cols;
            float[] samples = new float[count];

            float min = float.PositiveInfinity;
            float max = float.NegativeInfinity;
            double sum = 0d;
            int index = 0;

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    float value = heights[y, x];
                    samples[index++] = value;
                    if (value < min)
                    {
                        min = value;
                    }

                    if (value > max)
                    {
                        max = value;
                    }

                    sum += value;
                }
            }

            Array.Sort(samples);
            float mean = (float)(sum / count);
            float[] deciles = BuildDeciles(samples);
            int[] histogram = BuildHistogram(samples, min, max, histogramBins);

            return new HeightmapDistribution(
                count,
                min,
                max,
                mean,
                deciles,
                histogram,
                min,
                max);
        }

        public static string FormatDebugBlock(string title, HeightmapDistribution distribution, int histogramBins = DefaultHistogramBins)
        {
            if (distribution.sampleCount == 0)
            {
                return $"[Guided Perlin] {title}\n  (no samples)";
            }

            var builder = new StringBuilder();
            builder.Append("[Guided Perlin] ").Append(title).Append('\n');
            builder.Append("  n=").Append(distribution.sampleCount)
                .Append(" min=").Append(Format3sf(distribution.min))
                .Append(" max=").Append(Format3sf(distribution.max))
                .Append(" mean=").Append(Format3sf(distribution.mean))
                .Append('\n');
            builder.Append("  Deciles: ");

            for (int i = 0; i < distribution.deciles.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(' ');
                }

                builder.Append('D').Append(i).Append('=').Append(Format3sf(distribution.deciles[i]));
            }

            builder.Append('\n');
            builder.Append("  Histogram (").Append(histogramBins).Append(" bins):\n");
            AppendHistogram(builder, distribution, histogramBins);
            return builder.ToString();
        }

        public static void LogBeforeAfter(float[,] beforeHeights, float[,] afterHeights, string contextLabel)
        {
            HeightmapDistribution before = Analyze(beforeHeights);
            HeightmapDistribution after = Analyze(afterHeights);

            var builder = new StringBuilder();
            builder.Append("[Guided Perlin] Height distribution — ").Append(contextLabel).Append('\n');
            builder.Append(FormatDebugBlock("Before noise", before)).Append('\n');
            builder.Append(FormatDebugBlock("After noise", after));

            HeightmapDistribution delta = AnalyzeDelta(beforeHeights, afterHeights);
            if (delta.sampleCount > 0)
            {
                builder.Append('\n');
                builder.Append(FormatDebugBlock("Delta (after − before)", delta));
            }

            Debug.Log(builder.ToString());
        }

        public static HeightmapDistribution AnalyzeDelta(float[,] before, float[,] after)
        {
            if (before == null || after == null)
            {
                return default;
            }

            int rows = before.GetLength(0);
            int cols = before.GetLength(1);
            if (after.GetLength(0) != rows || after.GetLength(1) != cols)
            {
                return default;
            }

            int count = rows * cols;
            float[] samples = new float[count];
            int index = 0;

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    samples[index++] = after[y, x] - before[y, x];
                }
            }

            return AnalyzeSamples(samples);
        }

        public static string Format3sf(float value)
        {
            if (float.IsNaN(value))
            {
                return "NaN";
            }

            if (float.IsPositiveInfinity(value))
            {
                return "∞";
            }

            if (float.IsNegativeInfinity(value))
            {
                return "-∞";
            }

            if (value == 0f)
            {
                return "0";
            }

            return value.ToString("G3", CultureInfo.InvariantCulture);
        }

        private static HeightmapDistribution AnalyzeSamples(float[] samples)
        {
            if (samples == null || samples.Length == 0)
            {
                return default;
            }

            int count = samples.Length;
            float min = float.PositiveInfinity;
            float max = float.NegativeInfinity;
            double sum = 0d;

            for (int i = 0; i < count; i++)
            {
                float value = samples[i];
                if (value < min)
                {
                    min = value;
                }

                if (value > max)
                {
                    max = value;
                }

                sum += value;
            }

            float[] sorted = (float[])samples.Clone();
            Array.Sort(sorted);
            float mean = (float)(sum / count);
            float[] deciles = BuildDeciles(sorted);
            int[] histogram = BuildHistogram(sorted, min, max, DefaultHistogramBins);

            return new HeightmapDistribution(
                count,
                min,
                max,
                mean,
                deciles,
                histogram,
                min,
                max);
        }

        private static float[] BuildDeciles(float[] sortedAscending)
        {
            var deciles = new float[DecileCount];
            for (int d = 0; d < DecileCount; d++)
            {
                float percent = d * 10f;
                deciles[d] = Percentile(sortedAscending, percent);
            }

            return deciles;
        }

        private static float Percentile(float[] sortedAscending, float percent)
        {
            int n = sortedAscending.Length;
            if (n == 1)
            {
                return sortedAscending[0];
            }

            float rank = (n - 1) * (percent / 100f);
            int lower = (int)Mathf.Floor(rank);
            int upper = (int)Mathf.Ceil(rank);
            float t = rank - lower;
            return Mathf.Lerp(sortedAscending[lower], sortedAscending[upper], t);
        }

        private static int[] BuildHistogram(float[] sortedAscending, float min, float max, int binCount)
        {
            var counts = new int[binCount];
            if (sortedAscending.Length == 0)
            {
                return counts;
            }

            if (Mathf.Approximately(min, max))
            {
                counts[0] = sortedAscending.Length;
                return counts;
            }

            float binWidth = (max - min) / binCount;
            for (int i = 0; i < sortedAscending.Length; i++)
            {
                float value = sortedAscending[i];
                int bin = (int)((value - min) / binWidth);
                if (bin >= binCount)
                {
                    bin = binCount - 1;
                }

                if (bin < 0)
                {
                    bin = 0;
                }

                counts[bin]++;
            }

            return counts;
        }

        private static void AppendHistogram(StringBuilder builder, HeightmapDistribution distribution, int binCount)
        {
            int total = distribution.sampleCount;
            float min = distribution.histogramMin;
            float max = distribution.histogramMax;

            if (total == 0)
            {
                builder.Append("    (empty)");
                return;
            }

            if (Mathf.Approximately(min, max))
            {
                builder.Append("    [").Append(Format3sf(min)).Append(", ").Append(Format3sf(max))
                    .Append("] n=").Append(distribution.histogramCounts[0])
                    .Append(" (100%)");
                return;
            }

            float binWidth = (max - min) / binCount;
            for (int b = 0; b < binCount; b++)
            {
                float low = min + b * binWidth;
                float high = b == binCount - 1 ? max : min + (b + 1) * binWidth;
                int count = distribution.histogramCounts[b];
                float percent = 100f * count / total;
                string edge = b == binCount - 1 ? "]" : ")";

                builder.Append("    [")
                    .Append(Format3sf(low))
                    .Append(", ")
                    .Append(Format3sf(high))
                    .Append(edge)
                    .Append(" n=")
                    .Append(count)
                    .Append(" (")
                    .Append(Format3sf(percent))
                    .Append("%)\n");
            }
        }
    }
}
