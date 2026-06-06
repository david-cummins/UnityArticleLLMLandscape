#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools.Editor
{
    [CustomEditor(typeof(TerrainMatteHeightPaletteController))]
    public sealed class TerrainMatteHeightPaletteControllerEditor : UnityEditor.Editor
    {
        private SerializedProperty minWorldYProp;
        private SerializedProperty maxWorldYProp;
        private SerializedProperty paletteProp;
        private SerializedProperty matteSmoothnessProp;
        private SerializedProperty terrainShaderProp;
        private SerializedProperty terrainMaterialProp;
        private SerializedProperty paletteTextureProp;
        private SerializedProperty forceDisableBasemapLodProp;
        private SerializedProperty clipTerrainHolesProp;

        private void OnEnable()
        {
            minWorldYProp = serializedObject.FindProperty("minWorldY");
            maxWorldYProp = serializedObject.FindProperty("maxWorldY");
            paletteProp = serializedObject.FindProperty("palette");
            matteSmoothnessProp = serializedObject.FindProperty("matteSmoothness");
            terrainShaderProp = serializedObject.FindProperty("terrainShader");
            terrainMaterialProp = serializedObject.FindProperty("terrainMaterial");
            paletteTextureProp = serializedObject.FindProperty("paletteTexture");
            forceDisableBasemapLodProp = serializedObject.FindProperty("forceDisableBasemapLod");
            clipTerrainHolesProp = serializedObject.FindProperty("clipTerrainHoles");

            TerrainMatteHeightPaletteAssetUtility.EnsureAndSync((TerrainMatteHeightPaletteController)target);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField("Height Range", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(minWorldYProp);
            EditorGUILayout.PropertyField(maxWorldYProp);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Palette", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(paletteProp, true);
            EditorGUILayout.PropertyField(matteSmoothnessProp);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Shader / Assets", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(terrainShaderProp);

            var controller = (TerrainMatteHeightPaletteController)target;
            bool missingAssets = controller.TerrainMaterial == null || controller.PaletteTexture == null;
            if (missingAssets)
            {
                EditorGUILayout.HelpBox(
                    "Material and palette texture assets are created automatically when this component is enabled or when you click Ensure Assets.",
                    MessageType.Info);
            }

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.PropertyField(terrainMaterialProp);
                EditorGUILayout.PropertyField(paletteTextureProp);
            }

            if (GUILayout.Button("Ensure Assets"))
            {
                TerrainMatteHeightPaletteAssetUtility.EnsureAndSync(controller);
            }

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Terrain", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(forceDisableBasemapLodProp);
            EditorGUILayout.PropertyField(clipTerrainHolesProp);

            if (serializedObject.ApplyModifiedProperties())
            {
                TerrainMatteHeightPaletteAssetUtility.EnsureAndSync(controller);
            }
        }
    }
}
#endif
