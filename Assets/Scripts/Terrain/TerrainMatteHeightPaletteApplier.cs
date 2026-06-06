using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools
{
    internal static class TerrainMatteHeightPaletteApplier
    {
        public const string ShaderName = "ArticleLLMLandscape/Terrain/MatteHeightPalette";

        private static readonly int PaletteTexId = Shader.PropertyToID("_PaletteTex");
        private static readonly int HeightMinId = Shader.PropertyToID("_HeightMinWorld");
        private static readonly int HeightMaxId = Shader.PropertyToID("_HeightMaxWorld");
        private static readonly int MatteSmoothnessId = Shader.PropertyToID("_MatteSmoothness");

        public static bool TryApply(TerrainMatteHeightPaletteController controller)
        {
            if (controller == null)
            {
                return false;
            }

            Terrain terrain = controller.Terrain;
            if (terrain == null || terrain.terrainData == null)
            {
                Debug.LogWarning($"{nameof(TerrainMatteHeightPaletteController)}: missing Terrain or TerrainData.");
                return false;
            }

            Material material = controller.TerrainMaterial;
            Texture2D paletteTexture = controller.PaletteTexture;
            if (material == null || paletteTexture == null)
            {
                return false;
            }

            Shader shader = controller.TerrainShader != null
                ? controller.TerrainShader
                : Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"{nameof(TerrainMatteHeightPaletteController)}: could not find shader '{ShaderName}'.");
                return false;
            }

            if (controller.MaxWorldY <= controller.MinWorldY)
            {
                Debug.LogWarning($"{nameof(TerrainMatteHeightPaletteController)}: maxWorldY must be greater than minWorldY.");
                return false;
            }

            Color[] palette = controller.Palette;
            if (palette == null || palette.Length < 2)
            {
                Debug.LogWarning($"{nameof(TerrainMatteHeightPaletteController)}: palette needs at least two colors.");
                return false;
            }

            if (material.shader != shader)
            {
                material.shader = shader;
            }

            SyncPaletteTexture(paletteTexture, palette);
            material.SetTexture(PaletteTexId, paletteTexture);
            material.SetFloat(HeightMinId, controller.MinWorldY);
            material.SetFloat(HeightMaxId, controller.MaxWorldY);
            material.SetFloat(MatteSmoothnessId, controller.MatteSmoothness);
            UpdateHoleKeyword(material, terrain, controller.ClipTerrainHoles);

            terrain.materialTemplate = material;
            controller.ApplyBasemapDistanceOverride();

            return true;
        }

        public static void SyncPaletteTexture(Texture2D paletteTexture, Color[] palette)
        {
            int width = Mathf.Max(2, palette.Length);
            if (paletteTexture.width != width || paletteTexture.height != 1)
            {
                paletteTexture.Reinitialize(width, 1, TextureFormat.RGBA32, false);
                paletteTexture.wrapMode = TextureWrapMode.Clamp;
                paletteTexture.filterMode = FilterMode.Bilinear;
                paletteTexture.anisoLevel = 0;
            }

            for (int i = 0; i < palette.Length; i++)
            {
                paletteTexture.SetPixel(i, 0, palette[i]);
            }

            Color last = palette[palette.Length - 1];
            for (int i = palette.Length; i < width; i++)
            {
                paletteTexture.SetPixel(i, 0, last);
            }

            paletteTexture.Apply(false, false);
        }

        private static void UpdateHoleKeyword(Material material, Terrain terrain, bool clipTerrainHoles)
        {
            TerrainData data = terrain.terrainData;
            bool useHoles = clipTerrainHoles && data != null && data.holesResolution > 0;
            if (useHoles)
            {
                material.EnableKeyword("_ALPHATEST_ON");
            }
            else
            {
                material.DisableKeyword("_ALPHATEST_ON");
            }
        }
    }
}
