#if UNITY_EDITOR
using ArticleLLMLandscape.TerrainTools;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools.Editor
{
    [CustomEditor(typeof(TerrainHeightLerpController))]
    public sealed class TerrainHeightLerpControllerEditor : UnityEditor.Editor
    {
        private SerializedProperty settingsProp;
        private SerializedProperty onSequenceStartedProp;
        private SerializedProperty onSequenceCompletedProp;
        private SerializedProperty onStepLerpStartedProp;
        private SerializedProperty onStepLerpCompletedProp;
        private ReorderableList supplementaryList;

        private SerializedObject settingsObject;
        private SerializedProperty settingsPrimaryTerrainProp;
        private SerializedProperty settingsSupplementaryProp;
        private SerializedProperty settingsStartDelayProp;
        private SerializedProperty settingsLerpFunctionProp;
        private SerializedProperty settingsCustomCurveProp;
        private SerializedProperty settingsAutoStartProp;
        private SerializedProperty settingsUnscaledProp;
        private SerializedProperty settingsLoopProp;

        private void OnEnable()
        {
            settingsProp = serializedObject.FindProperty("settings");
            onSequenceStartedProp = serializedObject.FindProperty("onSequenceStarted");
            onSequenceCompletedProp = serializedObject.FindProperty("onSequenceCompleted");
            onStepLerpStartedProp = serializedObject.FindProperty("onStepLerpStarted");
            onStepLerpCompletedProp = serializedObject.FindProperty("onStepLerpCompleted");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField("Source / Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(settingsProp);

            TerrainHeightLerpSettings settings = settingsProp.objectReferenceValue as TerrainHeightLerpSettings;
            if (settings == null)
            {
                EditorGUILayout.HelpBox("Assign a TerrainHeightLerpSettings asset to configure this controller.", MessageType.Info);
                serializedObject.ApplyModifiedProperties();
                return;
            }

            DrawSettingsInspector(settings);
            DrawValidation(settings);
            DrawEvents();
            DrawRuntimeControls();

            serializedObject.ApplyModifiedProperties();
            settingsObject.ApplyModifiedProperties();
        }

        private void DrawSettingsInspector(TerrainHeightLerpSettings settings)
        {
            if (settingsObject == null || settingsObject.targetObject != settings)
            {
                settingsObject = new SerializedObject(settings);
                settingsPrimaryTerrainProp = settingsObject.FindProperty("primaryTerrain");
                settingsSupplementaryProp = settingsObject.FindProperty("supplementaryTerrains");
                settingsStartDelayProp = settingsObject.FindProperty("startDelaySeconds");
                settingsLerpFunctionProp = settingsObject.FindProperty("lerpFunction");
                settingsCustomCurveProp = settingsObject.FindProperty("customCurve");
                settingsAutoStartProp = settingsObject.FindProperty("autoStartOnPlay");
                settingsUnscaledProp = settingsObject.FindProperty("useUnscaledTime");
                settingsLoopProp = settingsObject.FindProperty("loopSequence");
                CreateSupplementaryList();
            }

            settingsObject.Update();
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Terrain Setup", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(settingsPrimaryTerrainProp);
            supplementaryList.DoLayoutList();

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Timing / Function", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(settingsStartDelayProp);
            EditorGUILayout.PropertyField(settingsLerpFunctionProp);

            TerrainHeightLerpSettings.LerpFunction selectedFunction =
                (TerrainHeightLerpSettings.LerpFunction)settingsLerpFunctionProp.enumValueIndex;
            if (selectedFunction == TerrainHeightLerpSettings.LerpFunction.AnimationCurve)
            {
                EditorGUILayout.PropertyField(settingsCustomCurveProp);
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Playback", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(settingsAutoStartProp);
            EditorGUILayout.PropertyField(settingsUnscaledProp);
            EditorGUILayout.PropertyField(settingsLoopProp);
        }

        private void CreateSupplementaryList()
        {
            supplementaryList = new ReorderableList(settingsObject, settingsSupplementaryProp, true, true, true, true);
            supplementaryList.drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Supplementary Terrains");
            supplementaryList.elementHeight = EditorGUIUtility.singleLineHeight * 3f + 12f;
            supplementaryList.drawElementCallback = (rect, index, _, __) =>
            {
                SerializedProperty element = settingsSupplementaryProp.GetArrayElementAtIndex(index);
                SerializedProperty terrainProp = element.FindPropertyRelative("terrain");
                SerializedProperty delayProp = element.FindPropertyRelative("stepDelaySeconds");
                SerializedProperty periodProp = element.FindPropertyRelative("stepPeriodSeconds");

                rect.y += 2f;
                Rect terrainRect = new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight);
                Rect delayRect = new Rect(rect.x, rect.y + EditorGUIUtility.singleLineHeight + 4f, rect.width * 0.5f - 2f, EditorGUIUtility.singleLineHeight);
                Rect periodRect = new Rect(rect.x + rect.width * 0.5f + 2f, rect.y + EditorGUIUtility.singleLineHeight + 4f, rect.width * 0.5f - 2f, EditorGUIUtility.singleLineHeight);

                EditorGUI.PropertyField(terrainRect, terrainProp, new GUIContent($"Terrain {index + 1}"));
                EditorGUI.PropertyField(delayRect, delayProp, new GUIContent("Step Delay"));
                EditorGUI.PropertyField(periodRect, periodProp, new GUIContent("Step Period"));
            };
        }

        private void DrawValidation(TerrainHeightLerpSettings settings)
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Validation", EditorStyles.boldLabel);

            Terrain primary = settings.primaryTerrain != null
                ? settings.primaryTerrain
                : ((TerrainHeightLerpController)target).GetComponent<Terrain>();

            if (primary == null || primary.terrainData == null)
            {
                EditorGUILayout.HelpBox("Missing primary terrain. Assign one in settings or place this component on a Terrain GameObject.", MessageType.Error);
                return;
            }

            if (settings.supplementaryTerrains == null || settings.supplementaryTerrains.Count == 0)
            {
                EditorGUILayout.HelpBox("Add at least one supplementary terrain entry.", MessageType.Warning);
                return;
            }

            int invalidCount = 0;
            int sizeMismatchCount = 0;
            Vector3 primarySize = primary.terrainData.size;
            for (int i = 0; i < settings.supplementaryTerrains.Count; i++)
            {
                TerrainHeightLerpSettings.SupplementaryTerrainEntry entry = settings.supplementaryTerrains[i];
                if (entry == null || entry.terrain == null || entry.terrain.terrainData == null)
                {
                    invalidCount++;
                    continue;
                }

                if (!ApproximatelyEqualSize(primarySize, entry.terrain.terrainData.size))
                {
                    sizeMismatchCount++;
                }
            }

            if (invalidCount > 0)
            {
                EditorGUILayout.HelpBox($"{invalidCount} supplementary entries are invalid and will be skipped at runtime.", MessageType.Warning);
            }

            if (sizeMismatchCount > 0)
            {
                EditorGUILayout.HelpBox(
                    $"{sizeMismatchCount} supplementary terrains have different world sizes. Resampling still works, but results may stretch.",
                    MessageType.Info);
            }

            if (invalidCount == 0 && sizeMismatchCount == 0)
            {
                EditorGUILayout.HelpBox("Configuration looks good.", MessageType.None);
            }
        }

        private void DrawEvents()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Events", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(onSequenceStartedProp);
            EditorGUILayout.PropertyField(onSequenceCompletedProp);
            EditorGUILayout.PropertyField(onStepLerpStartedProp);
            EditorGUILayout.PropertyField(onStepLerpCompletedProp);
        }

        private void DrawRuntimeControls()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Runtime Controls", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Start"))
                {
                    ((TerrainHeightLerpController)target).StartLerpSequence();
                }

                if (GUILayout.Button("Stop"))
                {
                    ((TerrainHeightLerpController)target).StopLerpSequence();
                }

                if (GUILayout.Button("Reset"))
                {
                    ((TerrainHeightLerpController)target).ResetToInitialHeights();
                }
            }
        }

        private static bool ApproximatelyEqualSize(Vector3 a, Vector3 b)
        {
            const float tolerance = 0.001f;
            return Mathf.Abs(a.x - b.x) < tolerance
                   && Mathf.Abs(a.y - b.y) < tolerance
                   && Mathf.Abs(a.z - b.z) < tolerance;
        }
    }
}
#endif
