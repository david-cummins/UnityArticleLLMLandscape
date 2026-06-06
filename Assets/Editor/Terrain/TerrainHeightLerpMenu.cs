#if UNITY_EDITOR
using ArticleLLMLandscape.TerrainTools;
using UnityEditor;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools.Editor
{
    public static class TerrainHeightLerpMenu
    {
        [MenuItem("Tools/Terrain/Create Terrain Height Lerp Settings")]
        public static void CreateSettingsAsset()
        {
            var asset = ScriptableObject.CreateInstance<TerrainHeightLerpSettings>();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/TerrainHeightLerpSettings.asset");
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        [MenuItem("Tools/Terrain/Add Terrain Height Lerp Controller To Selected")]
        public static void AddControllerToSelected()
        {
            GameObject selected = Selection.activeGameObject;
            if (selected == null)
            {
                Debug.LogWarning("Select a Terrain GameObject first.");
                return;
            }

            if (selected.GetComponent<Terrain>() == null)
            {
                Debug.LogWarning("Selected GameObject is not a Terrain.");
                return;
            }

            TerrainHeightLerpController existing = selected.GetComponent<TerrainHeightLerpController>();
            if (existing != null)
            {
                Selection.activeObject = existing;
                EditorGUIUtility.PingObject(existing);
                Debug.Log("TerrainHeightLerpController already exists on selected object.");
                return;
            }

            TerrainHeightLerpController controller = Undo.AddComponent<TerrainHeightLerpController>(selected);
            Selection.activeObject = controller;
            EditorGUIUtility.PingObject(controller);
        }
    }
}
#endif
