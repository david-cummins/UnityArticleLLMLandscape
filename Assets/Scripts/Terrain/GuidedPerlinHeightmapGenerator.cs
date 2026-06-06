using System.Collections.Generic;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools
{
    public static class GuidedPerlinHeightmapGenerator
    {
        public static float[,] Generate(
            float[,] inputHeights,
            IReadOnlyList<GuidedPerlinNoiseOctave> octaves,
            int seed,
            float baselineHeight,
            GuidedPerlinSettings.BlendMode blendMode,
            float terrainVerticalSize,
            float noiseStrength = 1f,
            float resultStrength = 1f)
        {
            if (inputHeights == null)
            {
                return null;
            }

            int resolution = inputHeights.GetLength(0);
            int width = inputHeights.GetLength(1);
            float baseline = Mathf.Clamp01(baselineHeight);

            GuidedPerlinMath.SeedOffsets(seed, out float seedX, out float seedY);

            float[,] output = (float[,])inputHeights.Clone();
            noiseStrength = Mathf.Max(0f, noiseStrength);
            resultStrength = Mathf.Clamp01(resultStrength);

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float height = inputHeights[y, x];
                    float totalContribution = GuidedPerlinMath.SumOctaveContributions(
                        x,
                        y,
                        resolution,
                        height,
                        baseline,
                        octaves,
                        seedX,
                        seedY,
                        terrainVerticalSize);

                    float target = GuidedPerlinMath.BlendTargetHeight(
                        height,
                        baseline,
                        totalContribution * noiseStrength,
                        blendMode);

                    float blended = Mathf.Lerp(height, target, resultStrength);
                    output[y, x] = Mathf.Clamp01(blended);
                }
            }

            return output;
        }
    }
}
