using System.Collections.Generic;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools
{
    [CreateAssetMenu(
        fileName = "GuidedPerlinSettings",
        menuName = "ArticleLLMLandscape/Terrain/Guided Perlin Settings")]
    public sealed class GuidedPerlinSettings : ScriptableObject
    {
        public const float DefaultBaselineHeight = 0.5f;

        public enum BlendMode
        {
            Additive = 0,
            ReplaceFromBaseline = 1,
            LerpTowardsGenerated = 2
        }

        [Header("Global")]
        public int seed;

        [Tooltip("Normalized reference height (0–1). Full noise where the heightmap matches this; damping increases as height moves away in either direction.")]
        [Range(0f, 1f)]
        public float baselineHeight = DefaultBaselineHeight;

        [Tooltip("Scales all octave contributions before blend. 1 = default; try 1.5–2 on a flat baseline for a stronger preview.")]
        [Min(0f)]
        public float noiseStrength = 1f;

        [Range(0f, 1f)]
        public float previewStrength = 1f;

        public BlendMode blendMode = BlendMode.Additive;

        [Header("Octaves")]
        public List<GuidedPerlinNoiseOctave> octaves = CreateDefaultOctaves();

        public static List<GuidedPerlinNoiseOctave> CreateDefaultOctaves()
        {
            return new List<GuidedPerlinNoiseOctave>
            {
                CreateDefaultOctave(0.75f, 0.120f, 1.00f, 5f, 60f),
                CreateDefaultOctave(1.50f, 0.060f, 0.75f, 4f, 45f),
                CreateDefaultOctave(3.00f, 0.030f, 0.45f, 3f, 30f),
                CreateDefaultOctave(6.00f, 0.015f, 0.20f, 2f, 20f),
                CreateDefaultOctave(12.0f, 0.008f, 0.05f, 1f, 12f)
            };
        }

        private static GuidedPerlinNoiseOctave CreateDefaultOctave(
            float frequency,
            float amplitude,
            float maxDamping,
            float dampingStartMeters,
            float dampingFullMeters)
        {
            var octave = new GuidedPerlinNoiseOctave
            {
                frequency = frequency,
                amplitude = amplitude,
                maxDamping = maxDamping,
                dampingStart = dampingStartMeters,
                dampingFull = dampingFullMeters
            };
            octave.SyncSoftCapsToAmplitude();
            return octave;
        }

        public void ResetToDefaultOctaves()
        {
            octaves = CreateDefaultOctaves();
        }

        public void ResetAllToDefaults()
        {
            baselineHeight = DefaultBaselineHeight;
            noiseStrength = 1f;
            previewStrength = 1f;
            blendMode = BlendMode.Additive;
            ResetToDefaultOctaves();
        }
    }
}
