using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools
{
    [CreateAssetMenu(
        fileName = "TerrainHeightLerpSettings",
        menuName = "ArticleLLMLandscape/Terrain/Terrain Height Lerp Settings")]
    public sealed class TerrainHeightLerpSettings : ScriptableObject
    {
        public enum LerpFunction
        {
            Linear = 0,
            SmoothStep = 1,
            EaseIn = 2,
            EaseOut = 3,
            EaseInOut = 4,
            AnimationCurve = 5
        }

        [Serializable]
        public sealed class SupplementaryTerrainEntry
        {
            public Terrain terrain;

            [Min(0f)]
            [Tooltip("Optional delay before this step starts.")]
            public float stepDelaySeconds = 0f;

            [Min(0.01f)]
            [Tooltip("Duration for this terrain lerp step.")]
            public float stepPeriodSeconds = 1f;
        }

        [Header("Primary Source")]
        [Tooltip("Primary terrain that gets modified during lerp sequence.")]
        public Terrain primaryTerrain;

        [Header("Supplementary Terrains")]
        public List<SupplementaryTerrainEntry> supplementaryTerrains = new List<SupplementaryTerrainEntry>();

        [Header("Timing")]
        [Min(0f)]
        [Tooltip("Delay before the first supplementary lerp starts.")]
        public float startDelaySeconds = 0f;

        [Header("Lerp Function")]
        public LerpFunction lerpFunction = LerpFunction.SmoothStep;

        [Tooltip("Only used when lerp function is AnimationCurve.")]
        public AnimationCurve customCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Playback")]
        [Tooltip("Automatically starts the sequence when Play Mode begins.")]
        public bool autoStartOnPlay = false;

        [Tooltip("Uses unscaled time so lerp timing ignores Time.timeScale.")]
        public bool useUnscaledTime = false;

        [Tooltip("Repeats the sequence continuously.")]
        public bool loopSequence = false;
    }
}
