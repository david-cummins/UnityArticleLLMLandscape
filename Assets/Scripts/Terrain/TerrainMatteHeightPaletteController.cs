using System;
using System.Reflection;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools
{
    /// <summary>
    /// Assigns a URP terrain material template that colors the mesh matte from world Y,
    /// lerping across a persistent 1D palette texture asset.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Terrain))]
    public sealed class TerrainMatteHeightPaletteController : MonoBehaviour
    {
        [SerializeField] private float minWorldY;
        [SerializeField] private float maxWorldY = 100f;

        [SerializeField] private Color[] palette =
        {
            new Color(0.15f, 0.35f, 0.85f),
            new Color(0.35f, 0.75f, 0.35f),
            new Color(0.85f, 0.8f, 0.35f),
            new Color(0.9f, 0.35f, 0.2f)
        };

        [Range(0f, 1f)]
        [SerializeField] private float matteSmoothness = 0.02f;

        [SerializeField] private Shader terrainShader;

        [SerializeField] private Material terrainMaterial;
        [SerializeField] private Texture2D paletteTexture;

        [Tooltip("When true, forces a very large basemap distance so the terrain keeps using this shader instead of swapping to a separate basemap material.")]
        [SerializeField] private bool forceDisableBasemapLod = true;

        [Tooltip("When true and the terrain has holes, enables alpha-to-coverage clipping in the shader.")]
        [SerializeField] private bool clipTerrainHoles = true;

        private Terrain terrain;
        private float storedBasemapDistance = 1024f;
        private bool storedBasemapDistanceCaptured;

#if UNITY_EDITOR
        private static MethodInfo editorEnsureAndSyncMethod;
#endif

        internal Terrain Terrain => terrain != null ? terrain : terrain = GetComponent<Terrain>();
        internal Material TerrainMaterial => terrainMaterial;
        internal Texture2D PaletteTexture => paletteTexture;
        internal Shader TerrainShader => terrainShader;
        internal float MinWorldY => minWorldY;
        internal float MaxWorldY => maxWorldY;
        internal float MatteSmoothness => matteSmoothness;
        internal bool ClipTerrainHoles => clipTerrainHoles;
        internal Color[] Palette => palette;

        internal void SetAssetReferences(Material material, Texture2D texture)
        {
            terrainMaterial = material;
            paletteTexture = texture;
        }

        private void OnEnable()
        {
            terrain = GetComponent<Terrain>();
            Apply();
        }

        private void OnValidate()
        {
            terrain = GetComponent<Terrain>();
            Apply();
        }

        private void OnDisable()
        {
            RestoreBasemapDistance();
        }

        public void Apply()
        {
#if UNITY_EDITOR
            if (!InvokeEditorEnsureAndSync())
            {
                TerrainMatteHeightPaletteApplier.TryApply(this);
            }
#else
            TerrainMatteHeightPaletteApplier.TryApply(this);
#endif
        }

        public void RefreshPaletteOnly()
        {
            if (terrainMaterial == null || paletteTexture == null)
            {
                Apply();
                return;
            }

            TerrainMatteHeightPaletteApplier.SyncPaletteTexture(paletteTexture, palette);
            terrainMaterial.SetTexture("_PaletteTex", paletteTexture);
        }

        internal void ApplyBasemapDistanceOverride()
        {
            if (!forceDisableBasemapLod || Terrain == null)
            {
                return;
            }

            if (!storedBasemapDistanceCaptured)
            {
                storedBasemapDistance = Terrain.basemapDistance;
                storedBasemapDistanceCaptured = true;
            }

            Terrain.basemapDistance = 200000f;
        }

        private void RestoreBasemapDistance()
        {
            if (!storedBasemapDistanceCaptured || terrain == null)
            {
                return;
            }

            terrain.basemapDistance = storedBasemapDistance;
            storedBasemapDistanceCaptured = false;
        }

#if UNITY_EDITOR
        private bool InvokeEditorEnsureAndSync()
        {
            if (editorEnsureAndSyncMethod == null)
            {
                Type utilityType = Type.GetType(
                    "ArticleLLMLandscape.TerrainTools.Editor.TerrainMatteHeightPaletteAssetUtility, Assembly-CSharp-Editor");
                editorEnsureAndSyncMethod = utilityType?.GetMethod(
                    "EnsureAndSync",
                    BindingFlags.Public | BindingFlags.Static);
            }

            if (editorEnsureAndSyncMethod == null)
            {
                return false;
            }

            editorEnsureAndSyncMethod.Invoke(null, new object[] { this });
            return true;
        }
#endif
    }
}
