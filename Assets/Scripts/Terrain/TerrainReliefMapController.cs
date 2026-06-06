using System.Collections.Generic;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools
{
    public sealed class TerrainReliefMapController : MonoBehaviour
    {
        [SerializeField] private TerrainReliefMapSettings settings;

        [Tooltip("Optional. If null, uses the Terrain component on this GameObject. Assign when the controller is not on the terrain object.")]
        [SerializeField] private Terrain terrainOverride;

        private float updateCooldownSeconds;
        private Color[] stopColors = System.Array.Empty<Color>();
        private float[] stopTimes = System.Array.Empty<float>();
        private Color[] lastAppliedStopColors = System.Array.Empty<Color>();

        private readonly List<Texture2D> ownedTextures = new List<Texture2D>();
        private readonly List<TerrainLayer> ownedLayers = new List<TerrainLayer>();

        public TerrainReliefMapSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        private void OnEnable()
        {
            updateCooldownSeconds = 0f;
            if (settings != null && settings.refreshOnEnable)
            {
                RefreshRelief();
            }
        }

        private void OnDestroy()
        {
            DisposeOwnedPaintResources();
        }

        private void Update()
        {
            if (settings == null || !settings.continuousUpdates)
            {
                return;
            }

            float interval = Mathf.Max(0f, settings.minUpdateIntervalSeconds);
            if (interval <= 0f)
            {
                RefreshRelief();
                return;
            }

            updateCooldownSeconds -= Time.deltaTime;
            if (updateCooldownSeconds <= 0f)
            {
                RefreshRelief();
                updateCooldownSeconds = interval;
            }
        }

        public void RefreshRelief()
        {
            Terrain terrain = ResolveTerrain();
            if (terrain == null || terrain.terrainData == null)
            {
                return;
            }

            if (settings == null)
            {
                return;
            }

            if (!TryBuildStops(settings.reliefGradient, out stopColors, out stopTimes))
            {
                return;
            }

            if (!TryGetHeightRange(terrain, out float rangeMin, out float rangeMax))
            {
                return;
            }

            EnsureTerrainLayersForStops(terrain, stopColors);
            ApplyLayerRenderingSettings(terrain.terrainData);
            ApplyAlphamaps(terrain, rangeMin, rangeMax);
        }

        private void ApplyLayerRenderingSettings(TerrainData data)
        {
            if (data == null || data.terrainLayers == null)
            {
                return;
            }

            float smoothness = settings != null ? Mathf.Clamp01(settings.layerSmoothness) : 0f;
            float metallic = settings != null ? Mathf.Clamp01(settings.layerMetallic) : 0f;

            for (int i = 0; i < data.terrainLayers.Length; i++)
            {
                TerrainLayer layer = data.terrainLayers[i];
                if (layer == null)
                {
                    continue;
                }

                layer.smoothnessSource = TerrainLayerSmoothnessSource.Constant;
                layer.smoothness = smoothness;
                layer.metallic = metallic;
            }
        }

        public void RequestNextFrameRefresh()
        {
            updateCooldownSeconds = 0f;
        }

        private Terrain ResolveTerrain()
        {
            if (terrainOverride != null)
            {
                return terrainOverride;
            }

            return GetComponent<Terrain>();
        }

        private bool TryGetHeightRange(Terrain terrain, out float rangeMin, out float rangeMax)
        {
            rangeMin = 0f;
            rangeMax = 1f;

            if (settings.heightNormalization == TerrainReliefMapSettings.HeightNormalization.ManualRange)
            {
                rangeMin = settings.minWorldY;
                rangeMax = settings.maxWorldY;
                if (rangeMax <= rangeMin)
                {
                    Debug.LogWarning(
                        "TerrainReliefMapController: maxWorldY must be greater than minWorldY for ManualRange. Skipping refresh.");
                    return false;
                }

                return true;
            }

            ComputeHeightBoundsFromHeightmap(terrain, out rangeMin, out rangeMax);
            if (Mathf.Approximately(rangeMin, rangeMax))
            {
                rangeMax = rangeMin + 0.01f;
            }

            return true;
        }

        private static void ComputeHeightBoundsFromHeightmap(Terrain terrain, out float minY, out float maxY)
        {
            TerrainData data = terrain.terrainData;
            int res = data.heightmapResolution;
            float[,] heights = data.GetHeights(0, 0, res, res);
            Vector3 pos = terrain.transform.position;
            float verticalSize = data.size.y;

            minY = float.MaxValue;
            maxY = float.MinValue;

            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    float worldY = pos.y + heights[z, x] * verticalSize;
                    if (worldY < minY)
                    {
                        minY = worldY;
                    }

                    if (worldY > maxY)
                    {
                        maxY = worldY;
                    }
                }
            }

            if (minY == float.MaxValue)
            {
                minY = pos.y;
                maxY = pos.y + 1f;
            }
        }

        private static bool TryBuildStops(Gradient gradient, out Color[] colors, out float[] times)
        {
            colors = System.Array.Empty<Color>();
            times = System.Array.Empty<float>();

            if (gradient == null || gradient.colorKeys == null || gradient.colorKeys.Length == 0)
            {
                Debug.LogWarning("TerrainReliefMapController: assign a relief gradient with at least one color key.");
                return false;
            }

            GradientColorKey[] keys = gradient.colorKeys;
            var sorted = new List<GradientColorKey>(keys);
            sorted.Sort((a, b) => a.time.CompareTo(b.time));

            var uniqueTimes = new List<float>();
            var uniqueColors = new List<Color>();

            for (int i = 0; i < sorted.Count; i++)
            {
                float time = Mathf.Clamp01(sorted[i].time);
                Color color = sorted[i].color;
                if (uniqueTimes.Count > 0 && Mathf.Approximately(uniqueTimes[uniqueTimes.Count - 1], time))
                {
                    uniqueColors[uniqueColors.Count - 1] = color;
                    continue;
                }

                uniqueTimes.Add(time);
                uniqueColors.Add(color);
            }

            if (uniqueTimes.Count > TerrainReliefMapSettings.MaxTerrainLayers)
            {
                Debug.LogWarning(
                    $"TerrainReliefMapController: gradient has {uniqueTimes.Count} stops; using the first {TerrainReliefMapSettings.MaxTerrainLayers} (Unity terrain layer limit).");
                uniqueTimes.RemoveRange(TerrainReliefMapSettings.MaxTerrainLayers, uniqueTimes.Count - TerrainReliefMapSettings.MaxTerrainLayers);
                uniqueColors.RemoveRange(TerrainReliefMapSettings.MaxTerrainLayers, uniqueColors.Count - TerrainReliefMapSettings.MaxTerrainLayers);
            }

            colors = uniqueColors.ToArray();
            times = uniqueTimes.ToArray();
            return colors.Length > 0;
        }

        private void EnsureTerrainLayersForStops(Terrain terrain, Color[] colors)
        {
            TerrainData data = terrain.terrainData;
            if (colors.Length == lastAppliedStopColors.Length && ColorsMatch(colors, lastAppliedStopColors)
                                                             && data.terrainLayers != null
                                                             && data.terrainLayers.Length == colors.Length)
            {
                return;
            }

            var newLayers = new TerrainLayer[colors.Length];
            var nextOwnedTextures = new List<Texture2D>(colors.Length);
            var nextOwnedLayers = new List<TerrainLayer>(colors.Length);

            for (int i = 0; i < colors.Length; i++)
            {
                Texture2D texture = CreateSolidTexture(colors[i]);
                nextOwnedTextures.Add(texture);

                var layer = new TerrainLayer();
                layer.diffuseTexture = texture;
                layer.tileSize = Vector2.one;
                nextOwnedLayers.Add(layer);
                newLayers[i] = layer;
            }

            data.terrainLayers = newLayers;
            lastAppliedStopColors = (Color[])colors.Clone();

            DisposeOwnedPaintResources();
            ownedLayers.AddRange(nextOwnedLayers);
            ownedTextures.AddRange(nextOwnedTextures);
        }

        private void DisposeOwnedPaintResources()
        {
            for (int i = 0; i < ownedLayers.Count; i++)
            {
                if (ownedLayers[i] != null)
                {
                    Destroy(ownedLayers[i]);
                }
            }

            ownedLayers.Clear();

            for (int i = 0; i < ownedTextures.Count; i++)
            {
                if (ownedTextures[i] != null)
                {
                    Destroy(ownedTextures[i]);
                }
            }

            ownedTextures.Clear();
        }

        private static bool ColorsMatch(Color[] a, Color[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (!ColorsApproximately(a[i], b[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool ColorsApproximately(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.004f
                   && Mathf.Abs(a.g - b.g) < 0.004f
                   && Mathf.Abs(a.b - b.b) < 0.004f
                   && Mathf.Abs(a.a - b.a) < 0.004f;
        }

        private static Texture2D CreateSolidTexture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "TerrainReliefSolid"
            };
            texture.SetPixel(0, 0, color);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            return texture;
        }

        private void ApplyAlphamaps(Terrain terrain, float rangeMin, float rangeMax)
        {
            TerrainData data = terrain.terrainData;
            int width = data.alphamapWidth;
            int height = data.alphamapHeight;
            int layerCount = data.alphamapLayers;

            if (layerCount != stopColors.Length)
            {
                Debug.LogWarning("TerrainReliefMapController: terrain layer count does not match gradient stops.");
                return;
            }

            Vector3 terrainPosition = terrain.transform.position;
            Vector3 size = data.size;
            var map = new float[height, width, layerCount];
            var weights = new float[layerCount];

            for (int z = 0; z < height; z++)
            {
                float normZ = (z + 0.5f) / height;
                float worldZ = terrainPosition.z + normZ * size.z;

                for (int x = 0; x < width; x++)
                {
                    float normX = (x + 0.5f) / width;
                    float worldX = terrainPosition.x + normX * size.x;
                    float worldY = terrain.SampleHeight(new Vector3(worldX, 0f, worldZ));
                    float t = Mathf.InverseLerp(rangeMin, rangeMax, worldY);
                    t = Mathf.Clamp01(t);

                    FillWeights(t, weights);

                    float sum = 0f;
                    for (int i = 0; i < layerCount; i++)
                    {
                        sum += weights[i];
                    }

                    if (sum <= Mathf.Epsilon)
                    {
                        weights[0] = 1f;
                        sum = 1f;
                    }
                    else
                    {
                        for (int i = 0; i < layerCount; i++)
                        {
                            weights[i] /= sum;
                        }
                    }

                    for (int i = 0; i < layerCount; i++)
                    {
                        map[z, x, i] = weights[i];
                    }
                }
            }

            data.SetAlphamaps(0, 0, map);
        }

        private void FillWeights(float t, float[] weights)
        {
            int count = weights.Length;
            for (int i = 0; i < count; i++)
            {
                weights[i] = 0f;
            }

            if (count == 1)
            {
                weights[0] = 1f;
                return;
            }

            if (settings.blendMode == TerrainReliefMapSettings.ReliefBlendMode.HardBands)
            {
                int nearest = 0;
                float best = float.MaxValue;
                for (int i = 0; i < stopTimes.Length; i++)
                {
                    float d = Mathf.Abs(t - stopTimes[i]);
                    if (d < best)
                    {
                        best = d;
                        nearest = i;
                    }
                }

                weights[nearest] = 1f;
                return;
            }

            if (t <= stopTimes[0])
            {
                weights[0] = 1f;
                return;
            }

            if (t >= stopTimes[count - 1])
            {
                weights[count - 1] = 1f;
                return;
            }

            for (int k = 0; k < count - 1; k++)
            {
                float t0 = stopTimes[k];
                float t1 = stopTimes[k + 1];
                if (t >= t0 && t <= t1)
                {
                    float span = t1 - t0;
                    float f = span > Mathf.Epsilon ? Mathf.Clamp01((t - t0) / span) : 0f;
                    weights[k] = 1f - f;
                    weights[k + 1] = f;
                    return;
                }
            }

            weights[count - 1] = 1f;
        }
    }
}
