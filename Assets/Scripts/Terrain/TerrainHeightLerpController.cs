using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace ArticleLLMLandscape.TerrainTools
{
    public sealed class TerrainHeightLerpController : MonoBehaviour
    {
        [SerializeField] private TerrainHeightLerpSettings settings;
        [SerializeField] private UnityEvent onSequenceStarted;
        [SerializeField] private UnityEvent onSequenceCompleted;
        [SerializeField] private UnityEvent onStepLerpStarted;
        [SerializeField] private UnityEvent onStepLerpCompleted;

        private Coroutine sequenceCoroutine;
        private bool isRunning;
        private float[,] initialPrimaryHeights;

        public bool IsRunning => isRunning;

        private void Start()
        {
            if (settings != null && settings.autoStartOnPlay)
            {
                StartLerpSequence();
            }
        }

        public void StartLerpSequence()
        {
            if (isRunning)
            {
                return;
            }

            if (!ValidateConfiguration())
            {
                return;
            }

            sequenceCoroutine = StartCoroutine(RunSequence());
        }

        public void StopLerpSequence()
        {
            if (!isRunning)
            {
                return;
            }

            if (sequenceCoroutine != null)
            {
                StopCoroutine(sequenceCoroutine);
                sequenceCoroutine = null;
            }

            isRunning = false;
        }

        public void ResetToInitialHeights()
        {
            Terrain primaryTerrain = GetPrimaryTerrain();
            if (primaryTerrain == null || initialPrimaryHeights == null)
            {
                return;
            }

            TerrainData terrainData = primaryTerrain.terrainData;
            terrainData.SetHeights(0, 0, CloneHeights(initialPrimaryHeights));
        }

        private bool ValidateConfiguration()
        {
            Terrain primaryTerrain = GetPrimaryTerrain();
            if (primaryTerrain == null || primaryTerrain.terrainData == null)
            {
                Debug.LogError("TerrainHeightLerpController: missing primary terrain or terrain data.");
                return false;
            }

            if (settings == null)
            {
                Debug.LogError("TerrainHeightLerpController: settings asset is not assigned.");
                return false;
            }

            if (settings.supplementaryTerrains == null || settings.supplementaryTerrains.Count == 0)
            {
                Debug.LogError("TerrainHeightLerpController: add at least one supplementary terrain.");
                return false;
            }

            bool hasAnyValidTarget = false;
            for (int i = 0; i < settings.supplementaryTerrains.Count; i++)
            {
                TerrainHeightLerpSettings.SupplementaryTerrainEntry entry = settings.supplementaryTerrains[i];
                if (entry == null || entry.terrain == null || entry.terrain.terrainData == null)
                {
                    Debug.LogWarning($"TerrainHeightLerpController: skipping supplementary terrain entry {i} because it is invalid.");
                    continue;
                }

                hasAnyValidTarget = true;
                if (!ApproximatelyEqualSize(primaryTerrain.terrainData.size, entry.terrain.terrainData.size))
                {
                    Debug.LogWarning(
                        $"TerrainHeightLerpController: supplementary terrain {entry.terrain.name} has a different world size. " +
                        "Normalized sampling is used, which may visually stretch results.");
                }
            }

            if (!hasAnyValidTarget)
            {
                Debug.LogError("TerrainHeightLerpController: no valid supplementary terrains found.");
                return false;
            }

            return true;
        }

        private IEnumerator RunSequence()
        {
            Terrain primaryTerrain = GetPrimaryTerrain();
            TerrainData primaryData = primaryTerrain.terrainData;
            int primaryResolution = primaryData.heightmapResolution;
            int primarySize = primaryResolution;

            initialPrimaryHeights = primaryData.GetHeights(0, 0, primarySize, primarySize);
            float[,] originalHeightsForLoop = CloneHeights(initialPrimaryHeights);

            isRunning = true;
            onSequenceStarted?.Invoke();

            do
            {
                primaryData.SetHeights(0, 0, CloneHeights(originalHeightsForLoop));
                float[,] currentHeights = primaryData.GetHeights(0, 0, primarySize, primarySize);

                if (settings.startDelaySeconds > 0f)
                {
                    yield return WaitForSeconds(settings.startDelaySeconds);
                }

                for (int index = 0; index < settings.supplementaryTerrains.Count; index++)
                {
                    TerrainHeightLerpSettings.SupplementaryTerrainEntry entry = settings.supplementaryTerrains[index];
                    if (entry == null || entry.terrain == null || entry.terrain.terrainData == null)
                    {
                        continue;
                    }

                    if (entry.stepDelaySeconds > 0f)
                    {
                        yield return WaitForSeconds(entry.stepDelaySeconds);
                    }

                    float[,] stepStartHeights = CloneHeights(currentHeights);
                    float[,] targetHeights = ResampleToPrimary(entry.terrain.terrainData, primaryResolution);

                    onStepLerpStarted?.Invoke();

                    float duration = Mathf.Max(0.01f, entry.stepPeriodSeconds);
                    float elapsed = 0f;

                    while (elapsed < duration)
                    {
                        elapsed += DeltaTime;
                        float linearT = Mathf.Clamp01(elapsed / duration);
                        float easedT = EvaluateFunction(linearT);
                        float[,] lerped = LerpHeights(stepStartHeights, targetHeights, easedT);
                        primaryData.SetHeights(0, 0, lerped);
                        currentHeights = lerped;
                        yield return null;
                    }

                    currentHeights = CloneHeights(targetHeights);
                    primaryData.SetHeights(0, 0, currentHeights);
                    onStepLerpCompleted?.Invoke();
                }
            }
            while (isRunning && settings.loopSequence);

            isRunning = false;
            sequenceCoroutine = null;
            onSequenceCompleted?.Invoke();
        }

        private Terrain GetPrimaryTerrain()
        {
            if (settings != null && settings.primaryTerrain != null)
            {
                return settings.primaryTerrain;
            }

            return GetComponent<Terrain>();
        }

        private float DeltaTime => settings != null && settings.useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        private IEnumerator WaitForSeconds(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += DeltaTime;
                yield return null;
            }
        }

        private float EvaluateFunction(float t)
        {
            if (settings == null)
            {
                return t;
            }

            switch (settings.lerpFunction)
            {
                case TerrainHeightLerpSettings.LerpFunction.Linear:
                    return t;
                case TerrainHeightLerpSettings.LerpFunction.SmoothStep:
                    return Mathf.SmoothStep(0f, 1f, t);
                case TerrainHeightLerpSettings.LerpFunction.EaseIn:
                    return t * t;
                case TerrainHeightLerpSettings.LerpFunction.EaseOut:
                    return 1f - (1f - t) * (1f - t);
                case TerrainHeightLerpSettings.LerpFunction.EaseInOut:
                    return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
                case TerrainHeightLerpSettings.LerpFunction.AnimationCurve:
                    if (settings.customCurve == null || settings.customCurve.length == 0)
                    {
                        return t;
                    }

                    return Mathf.Clamp01(settings.customCurve.Evaluate(t));
                default:
                    return t;
            }
        }

        private static float[,] LerpHeights(float[,] a, float[,] b, float t)
        {
            int rows = a.GetLength(0);
            int cols = a.GetLength(1);
            float[,] result = new float[rows, cols];

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    result[y, x] = Mathf.Lerp(a[y, x], b[y, x], t);
                }
            }

            return result;
        }

        private static float[,] ResampleToPrimary(TerrainData sourceData, int targetResolution)
        {
            int sourceResolution = sourceData.heightmapResolution;
            float[,] source = sourceData.GetHeights(0, 0, sourceResolution, sourceResolution);
            float[,] result = new float[targetResolution, targetResolution];

            for (int y = 0; y < targetResolution; y++)
            {
                float v = targetResolution == 1 ? 0f : y / (float)(targetResolution - 1);
                float sourceY = v * (sourceResolution - 1);
                int y0 = Mathf.FloorToInt(sourceY);
                int y1 = Mathf.Min(y0 + 1, sourceResolution - 1);
                float yLerp = sourceY - y0;

                for (int x = 0; x < targetResolution; x++)
                {
                    float u = targetResolution == 1 ? 0f : x / (float)(targetResolution - 1);
                    float sourceX = u * (sourceResolution - 1);
                    int x0 = Mathf.FloorToInt(sourceX);
                    int x1 = Mathf.Min(x0 + 1, sourceResolution - 1);
                    float xLerp = sourceX - x0;

                    float s00 = source[y0, x0];
                    float s10 = source[y0, x1];
                    float s01 = source[y1, x0];
                    float s11 = source[y1, x1];

                    float top = Mathf.Lerp(s00, s10, xLerp);
                    float bottom = Mathf.Lerp(s01, s11, xLerp);
                    result[y, x] = Mathf.Lerp(top, bottom, yLerp);
                }
            }

            return result;
        }

        private static bool ApproximatelyEqualSize(Vector3 a, Vector3 b)
        {
            const float tolerance = 0.001f;
            return Mathf.Abs(a.x - b.x) < tolerance
                   && Mathf.Abs(a.y - b.y) < tolerance
                   && Mathf.Abs(a.z - b.z) < tolerance;
        }

        private static float[,] CloneHeights(float[,] heights)
        {
            int rows = heights.GetLength(0);
            int cols = heights.GetLength(1);
            float[,] clone = new float[rows, cols];

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    clone[y, x] = heights[y, x];
                }
            }

            return clone;
        }
    }
}
