using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools
{
    [CreateAssetMenu(
        fileName = "TerrainReliefMapSettings",
        menuName = "ArticleLLMLandscape/Terrain/Terrain Relief Map Settings")]
    public sealed class TerrainReliefMapSettings : ScriptableObject
    {
        public const int MaxTerrainLayers = 8;

        public enum HeightNormalization
        {
            ManualRange = 0,
            AutoFromTerrainHeights = 1
        }

        public enum ReliefBlendMode
        {
            HardBands = 0,
            SoftBlend = 1
        }

        [Header("Relief colors")]
        public Gradient reliefGradient = CreateDefaultGradient();

        [Header("Height to parameter")]
        public HeightNormalization heightNormalization = HeightNormalization.AutoFromTerrainHeights;

        [Tooltip("World Y mapped to relief parameter 0 when normalization is ManualRange.")]
        public float minWorldY = 0f;

        [Tooltip("World Y mapped to relief parameter 1 when normalization is ManualRange.")]
        public float maxWorldY = 100f;

        [Header("Blending")]
        public ReliefBlendMode blendMode = ReliefBlendMode.SoftBlend;

        [Header("Terrain layer look (URP)")]
        [Tooltip("URP Terrain Lit often treats diffuse alpha as smoothness. Constant source uses the value below for a matte look.")]
        [Range(0f, 1f)]
        public float layerSmoothness = 0f;

        [Range(0f, 1f)]
        public float layerMetallic = 0f;

        [Header("Updates")]
        [Tooltip("When zero, relief alphamaps refresh every frame while enabled.")]
        [Min(0f)]
        public float minUpdateIntervalSeconds = 0.25f;

        [Tooltip("Runs one refresh when the controller is enabled.")]
        public bool refreshOnEnable = true;

        [Tooltip("When enabled, applies relief on a timer while the component is active.")]
        public bool continuousUpdates = true;

        private static Gradient CreateDefaultGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.15f, 0.35f, 0.85f), 0f),
                    new GradientColorKey(new Color(0.35f, 0.75f, 0.35f), 0.45f),
                    new GradientColorKey(new Color(0.85f, 0.8f, 0.35f), 0.7f),
                    new GradientColorKey(new Color(0.9f, 0.35f, 0.2f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });
            return g;
        }
    }
}
