using System;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools
{
    [Serializable]
    public sealed class GuidedPerlinNoiseOctave
    {
        public bool enabled = true;

        [Tooltip("How many noise waves fit across the terrain (0–1 UV). Lower = broader hills; higher = finer detail.")]
        public float frequency = 1f;

        [Tooltip("Strength of this octave before caps/damping, in normalized height (0–1). Multiply by Terrain Size Y for approximate meters.")]
        public float amplitude = 0.03f;

        [Tooltip("Soft floor for this octave's signed noise contribution. Values below this are eased toward the cap instead of cut off sharply (see Cap Softness).")]
        public float softLowerCap = -0.05f;

        [Tooltip("Soft ceiling for this octave's signed noise contribution. Limits how positive this octave can push in one step.")]
        public float softUpperCap = 0.05f;

        [Tooltip("How gradually contributions are limited at the soft caps. 0 = hard clamp at the cap values; larger = gentler rolloff past the cap.")]
        public float capSoftness = 0.02f;

        [Range(0f, 1f)]
        [Tooltip("Maximum fraction of this octave's contribution removed by damping at fully sculpted locations.")]
        public float maxDamping = 0.8f;

        [Tooltip("Sculpt deviation (world meters, |height − baseline|) below this leaves this octave at full strength.")]
        public float dampingStart = 3f;

        [Tooltip("Sculpt deviation (world meters) at or above this applies Max Damping to this octave.")]
        public float dampingFull = 40f;

        public void SyncSoftCapsToAmplitude(float capScale = 1.25f, float softnessScale = 0.5f)
        {
            float extent = Mathf.Max(0.0001f, amplitude) * capScale;
            softLowerCap = -extent;
            softUpperCap = extent;
            capSoftness = Mathf.Max(0f, amplitude * softnessScale);
        }
    }
}
