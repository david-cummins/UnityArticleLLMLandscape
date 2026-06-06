#if UNITY_EDITOR
using ArticleLLMLandscape.TerrainTools;
using UnityEditor;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools.Editor
{
    public static class GuidedPerlinMenu
    {
        [MenuItem("Tools/Terrain/Create Guided Perlin Settings")]
        public static void CreateSettingsAsset()
        {
            var asset = ScriptableObject.CreateInstance<GuidedPerlinSettings>();
            asset.ResetToDefaultOctaves();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/GuidedPerlinSettings.asset");
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }
    }
}
#endif
