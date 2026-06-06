#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools.Editor
{
    public static class TerrainMatteHeightPaletteAssetUtility
    {
        private const string PaletteFolder = "Assets/Settings/MatteHeightPalette";

        public static void EnsureAndSync(TerrainMatteHeightPaletteController controller)
        {
            if (controller == null)
            {
                return;
            }

            EnsureFolderExists();
            EnsureAssets(controller);
            Sync(controller);
        }

        private static void EnsureFolderExists()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
            {
                AssetDatabase.CreateFolder("Assets", "Settings");
            }

            if (!AssetDatabase.IsValidFolder(PaletteFolder))
            {
                AssetDatabase.CreateFolder("Assets/Settings", "MatteHeightPalette");
            }
        }

        private static void EnsureAssets(TerrainMatteHeightPaletteController controller)
        {
            string baseName = SanitizeAssetName(controller.gameObject.name);
            Shader shader = controller.TerrainShader != null
                ? controller.TerrainShader
                : Shader.Find(TerrainMatteHeightPaletteApplier.ShaderName);

            if (shader == null)
            {
                Debug.LogError(
                    $"{nameof(TerrainMatteHeightPaletteController)}: could not find shader '{TerrainMatteHeightPaletteApplier.ShaderName}'.");
                return;
            }

            Texture2D paletteTexture = controller.PaletteTexture;
            if (paletteTexture == null)
            {
                paletteTexture = CreatePaletteTextureAsset(baseName, controller.Palette);
                Undo.RecordObject(controller, "Assign Terrain Palette Texture");
                controller.SetAssetReferences(controller.TerrainMaterial, paletteTexture);
                EditorUtility.SetDirty(controller);
            }

            Material material = controller.TerrainMaterial;
            if (material == null)
            {
                material = CreateMaterialAsset(baseName, shader, paletteTexture);
                Undo.RecordObject(controller, "Assign Terrain Palette Material");
                controller.SetAssetReferences(material, paletteTexture);
                EditorUtility.SetDirty(controller);
            }

            if (material.GetTexture("_PaletteTex") != paletteTexture)
            {
                Undo.RecordObject(material, "Assign Palette Texture");
                material.SetTexture("_PaletteTex", paletteTexture);
                EditorUtility.SetDirty(material);
            }
        }

        private static void Sync(TerrainMatteHeightPaletteController controller)
        {
            Material material = controller.TerrainMaterial;
            Texture2D paletteTexture = controller.PaletteTexture;
            if (material == null || paletteTexture == null)
            {
                return;
            }

            Undo.RecordObject(paletteTexture, "Sync Terrain Palette Texture");
            Undo.RecordObject(material, "Sync Terrain Palette Material");

            Terrain terrain = controller.Terrain;
            if (terrain != null)
            {
                Undo.RecordObject(terrain, "Sync Terrain Material Template");
            }

            if (!TerrainMatteHeightPaletteApplier.TryApply(controller))
            {
                return;
            }

            EditorUtility.SetDirty(paletteTexture);
            EditorUtility.SetDirty(material);
            if (terrain != null)
            {
                EditorUtility.SetDirty(terrain);
            }

            EditorUtility.SetDirty(controller);
        }

        private static Texture2D CreatePaletteTextureAsset(string baseName, Color[] palette)
        {
            int width = Mathf.Max(2, palette != null ? palette.Length : 2);
            var texture = new Texture2D(width, 1, TextureFormat.RGBA32, mipChain: false, linear: false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 0,
                name = $"{baseName}_Palette"
            };

            if (palette != null && palette.Length > 0)
            {
                TerrainMatteHeightPaletteApplier.SyncPaletteTexture(texture, palette);
            }

            string path = AssetDatabase.GenerateUniqueAssetPath($"{PaletteFolder}/{baseName}_Palette.asset");
            AssetDatabase.CreateAsset(texture, path);
            Undo.RegisterCreatedObjectUndo(texture, "Create Terrain Palette Texture");
            return texture;
        }

        private static Material CreateMaterialAsset(string baseName, Shader shader, Texture2D paletteTexture)
        {
            var material = new Material(shader)
            {
                name = $"{baseName}_MatteHeightPalette"
            };
            material.SetTexture("_PaletteTex", paletteTexture);

            string path = AssetDatabase.GenerateUniqueAssetPath($"{PaletteFolder}/{baseName}_MatteHeightPalette.mat");
            AssetDatabase.CreateAsset(material, path);
            Undo.RegisterCreatedObjectUndo(material, "Create Terrain Matte Height Palette Material");
            return material;
        }

        private static string SanitizeAssetName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "Terrain";
            }

            foreach (char invalid in System.IO.Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalid, '_');
            }

            return name.Replace(' ', '_');
        }
    }
}
#endif
