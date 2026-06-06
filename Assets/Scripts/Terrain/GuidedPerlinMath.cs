using System.Collections.Generic;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools
{
    public static class GuidedPerlinMath
    {
        public static void SeedOffsets(int seed, out float seedX, out float seedY)
        {
            seedX = (seed & 0xFFFF) * 0.01f + 17.3f;
            seedY = ((seed >> 16) & 0xFFFF) * 0.01f + 91.7f;
        }

        public static float SoftClamp(float value, float min, float max, float softness)
        {
            if (softness <= 0f)
            {
                return Mathf.Clamp(value, min, max);
            }

            if (value < min)
            {
                return min +
                       (value - min) /
                       (1f + Mathf.Abs(value - min) / softness);
            }

            if (value > max)
            {
                return max +
                       (value - max) /
                       (1f + Mathf.Abs(value - max) / softness);
            }

            return value;
        }

        public static float NormalizedHeightToMeters(float normalizedHeight, float terrainVerticalSize)
        {
            return normalizedHeight * Mathf.Max(0.01f, terrainVerticalSize);
        }

        public static float ComputeDampingWeight(
            float inputHeight,
            float baselineHeight,
            GuidedPerlinNoiseOctave octave,
            float terrainVerticalSize)
        {
            float deviationMeters = NormalizedHeightToMeters(
                Mathf.Abs(inputHeight - baselineHeight),
                terrainVerticalSize);

            float startMeters = Mathf.Max(0f, octave.dampingStart);
            float fullMeters = Mathf.Max(startMeters + 0.01f, octave.dampingFull);

            if (fullMeters < 1f)
            {
                startMeters *= terrainVerticalSize;
                fullMeters *= terrainVerticalSize;
            }

            float t = Mathf.InverseLerp(startMeters, fullMeters, deviationMeters);
            t = Mathf.SmoothStep(0f, 1f, t);
            float damping = t * octave.maxDamping;
            return 1f - damping;
        }

        public static float BlendTargetHeight(
            float height,
            float baselineHeight,
            float totalContribution,
            GuidedPerlinSettings.BlendMode blendMode)
        {
            switch (blendMode)
            {
                case GuidedPerlinSettings.BlendMode.ReplaceFromBaseline:
                    return baselineHeight + totalContribution;

                case GuidedPerlinSettings.BlendMode.LerpTowardsGenerated:
                    return Mathf.Lerp(height, height + totalContribution, 1f);

                default:
                    return height + totalContribution;
            }
        }

        public static float SampleOctaveContribution(
            int x,
            int y,
            int resolution,
            GuidedPerlinNoiseOctave octave,
            float seedX,
            float seedY)
        {
            float divisor = Mathf.Max(1, resolution - 1);
            float nx = x / divisor;
            float ny = y / divisor;

            float raw = Mathf.PerlinNoise(
                nx * octave.frequency + seedX,
                ny * octave.frequency + seedY);

            float centered = raw * 2f - 1f;
            float contribution = centered * octave.amplitude;

            return SoftClamp(
                contribution,
                octave.softLowerCap,
                octave.softUpperCap,
                octave.capSoftness);
        }

        public static float SumOctaveContributions(
            int x,
            int y,
            int resolution,
            float inputHeight,
            float baselineHeight,
            IReadOnlyList<GuidedPerlinNoiseOctave> octaves,
            float seedX,
            float seedY,
            float terrainVerticalSize)
        {
            float totalContribution = 0f;

            for (int i = 0; i < octaves.Count; i++)
            {
                GuidedPerlinNoiseOctave octave = octaves[i];
                if (octave == null || !octave.enabled)
                {
                    continue;
                }

                float contribution = SampleOctaveContribution(x, y, resolution, octave, seedX, seedY);
                float applyWeight = ComputeDampingWeight(
                    inputHeight,
                    baselineHeight,
                    octave,
                    terrainVerticalSize);
                totalContribution += contribution * applyWeight;
            }

            return totalContribution;
        }
    }
}
