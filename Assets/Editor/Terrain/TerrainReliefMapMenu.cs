#if UNITY_EDITOR
using ArticleLLMLandscape.TerrainTools;
using UnityEditor;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools.Editor
{
    public static class TerrainReliefMapMenu
    {
        [MenuItem("Tools/Terrain/Create Terrain Relief Map Settings")]
        public static void CreateSettingsAsset()
        {
            var asset = ScriptableObject.CreateInstance<TerrainReliefMapSettings>();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/TerrainReliefMapSettings.asset");
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        [MenuItem("Tools/Terrain/Add Terrain Relief Map Controller To Selected")]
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

            TerrainReliefMapController existing = selected.GetComponent<TerrainReliefMapController>();
            if (existing != null)
            {
                Selection.activeObject = existing;
                EditorGUIUtility.PingObject(existing);
                Debug.Log("TerrainReliefMapController already exists on selected object.");
                return;
            }

            TerrainReliefMapController controller = Undo.AddComponent<TerrainReliefMapController>(selected);
            Selection.activeObject = controller;
            EditorGUIUtility.PingObject(controller);
        }
    }
}
#endif
