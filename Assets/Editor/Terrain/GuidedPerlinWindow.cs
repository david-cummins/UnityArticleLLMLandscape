#if UNITY_EDITOR
using System;
using ArticleLLMLandscape.TerrainTools;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace ArticleLLMLandscape.TerrainTools.Editor
{
    public sealed class GuidedPerlinWindow : EditorWindow
    {
        private const int ProgressRowInterval = 32;

        private GuidedPerlinSettings settings;
        private SerializedObject settingsObject;
        private Terrain targetTerrain;
        private SerializedProperty seedProp;
        private SerializedProperty baselineHeightProp;
        private SerializedProperty noiseStrengthProp;
        private SerializedProperty previewStrengthProp;
        private SerializedProperty blendModeProp;
        private SerializedProperty octavesProp;

        private ReorderableList octaveList;
        private Vector2 scrollPosition;
        private GuidedPerlinSettings boundSettings;

        private float[,] previewSnapshot;
        private bool previewActive;
        private Terrain previewTerrain;

        [MenuItem("Tools/Terrain/Guided Perlin Apply")]
        public static void ShowWindow()
        {
            GetWindow<GuidedPerlinWindow>("Guided Perlin");
        }

        private void OnEnable()
        {
            if (settings == null)
            {
                settings = CreateInstance<GuidedPerlinSettings>();
                settings.hideFlags = HideFlags.HideAndDontSave;
                settings.ResetToDefaultOctaves();
            }

            BindSettingsObject();
            MigrateSettingsIfNeeded();
            TryAssignTerrainFromSelection();
        }

        private void MigrateSettingsIfNeeded()
        {
            if (settings == null)
            {
                return;
            }

            if (settings.noiseStrength <= 0f)
            {
                settings.noiseStrength = 1f;
            }

            if (noiseStrengthProp == null && IsAssetOnDisk(settings))
            {
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
                settingsObject = new SerializedObject(settings);
                CacheSerializedProperties();
            }
        }

        private void OnDisable()
        {
            RevertPreviewIfNeeded(silent: true);

            if (settings != null && settings.hideFlags == HideFlags.HideAndDontSave)
            {
                DestroyImmediate(settings);
                settings = null;
            }
        }

        private void OnSelectionChange()
        {
            TryAssignTerrainFromSelection();
            Repaint();
        }

        private void OnGUI()
        {
            if (settings == null)
            {
                settings = CreateInstance<GuidedPerlinSettings>();
                settings.hideFlags = HideFlags.HideAndDontSave;
                settings.ResetToDefaultOctaves();
                BindSettingsObject();
            }

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            DrawSettingsAssetField();
            EnsureSettingsObjectBound();
            settingsObject.Update();

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Target", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            targetTerrain = (Terrain)EditorGUILayout.ObjectField(
                "Target Terrain",
                targetTerrain,
                typeof(Terrain),
                true);
            if (EditorGUI.EndChangeCheck())
            {
                RevertPreviewIfNeeded(silent: true);
            }

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Global", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(baselineHeightProp);
            DrawNoiseStrengthField();
            EditorGUILayout.PropertyField(seedProp);
            EditorGUILayout.PropertyField(blendModeProp);
            EditorGUILayout.PropertyField(previewStrengthProp);
            DrawUnitsHelp();

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Octaves", EditorStyles.boldLabel);
            octaveList?.DoLayoutList();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reset Octaves to Defaults"))
                {
                    RecordSettingsUndo("Reset Guided Perlin Octaves");
                    settings.ResetToDefaultOctaves();
                    BindSettingsObject();
                }

                if (GUILayout.Button("Reset All Settings"))
                {
                    RecordSettingsUndo("Reset Guided Perlin Settings");
                    settings.ResetAllToDefaults();
                    BindSettingsObject();
                }
            }

            DrawValidation();
            DrawActions();
            DrawWorkflowHelp();

            settingsObject.ApplyModifiedProperties();

            if (IsAssetOnDisk(settings))
            {
                EditorUtility.SetDirty(settings);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawSettingsAssetField()
        {
            EditorGUILayout.LabelField("Settings Asset", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var newSettings = (GuidedPerlinSettings)EditorGUILayout.ObjectField(
                "Profile",
                IsTransientSettings(settings) ? null : settings,
                typeof(GuidedPerlinSettings),
                false);

            if (EditorGUI.EndChangeCheck())
            {
                RevertPreviewIfNeeded(silent: true);

                if (newSettings != null)
                {
                    settings = newSettings;
                }
                else if (settings == null || !IsTransientSettings(settings))
                {
                    settings = CreateInstance<GuidedPerlinSettings>();
                    settings.hideFlags = HideFlags.HideAndDontSave;
                    settings.ResetToDefaultOctaves();
                }

                BindSettingsObject();
                TryAssignTerrainFromSelection();
            }
        }

        private void DrawValidation()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Validation", EditorStyles.boldLabel);

            Terrain terrain = GetTargetTerrain();
            if (terrain == null || terrain.terrainData == null)
            {
                EditorGUILayout.HelpBox("Assign a Terrain with valid TerrainData.", MessageType.Error);
                return;
            }

            if (!HasEnabledOctave())
            {
                EditorGUILayout.HelpBox("Enable at least one octave.", MessageType.Warning);
            }

            int invalidDamping = CountInvalidDampingRanges();
            if (invalidDamping > 0)
            {
                EditorGUILayout.HelpBox(
                    $"{invalidDamping} octave(s) have damping full <= damping start.",
                    MessageType.Warning);
            }

            int tightCaps = CountOctavesWithTightSoftCaps();
            if (tightCaps > 0)
            {
                EditorGUILayout.HelpBox(
                    $"{tightCaps} octave(s) have soft caps narrower than amplitude — noise will be heavily limited. " +
                    "Widen caps or click Reset Octaves to Defaults.",
                    MessageType.Warning);
            }

            if (previewActive)
            {
                EditorGUILayout.HelpBox(
                    "Preview active. Damping uses the pre-preview heightmap. Revert or Apply to finish.",
                    MessageType.Info);
            }
        }

        private void DrawActions()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(!CanOperateOnTerrain()))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Preview"))
                    {
                        RunPreview();
                    }

                    if (GUILayout.Button("Apply"))
                    {
                        RunApply();
                    }
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(!previewActive))
                    {
                        if (GUILayout.Button("Revert Preview"))
                        {
                            RevertPreviewIfNeeded(silent: false);
                        }
                    }

                    if (GUILayout.Button("Reset Terrain to Baseline"))
                    {
                        RunResetTerrainToBaseline();
                    }
                }
            }
        }

        private void DrawWorkflowHelp()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.HelpBox(
                "Workflow: sculpt large forms manually, then preview procedural detail. " +
                "Low-frequency octaves use strong damping to preserve sculpted areas. " +
                "See docs/GuidedPerlinTerrain.md.",
                MessageType.None);
        }

        private void DrawUnitsHelp()
        {
            Terrain terrain = GetTargetTerrain();
            if (terrain == null || terrain.terrainData == null)
            {
                return;
            }

            float sizeY = terrain.terrainData.size.y;
            float baselineM = settings.baselineHeight * sizeY;
            float roughPeakM = SumEnabledAmplitudes() * settings.noiseStrength * sizeY;
            EditorGUILayout.HelpBox(
                $"Heights are 0–1 × Size Y ({sizeY:0.##} m). Baseline ≈ {baselineM:0.##} m. " +
                $"Rough peak deviation (sum of enabled amplitudes × noise strength) ≈ {roughPeakM:0.##} m.",
                MessageType.None);
        }

        private void EnsureSettingsObjectBound()
        {
            if (settings == null)
            {
                return;
            }

            if (boundSettings == settings && settingsObject != null && noiseStrengthProp != null)
            {
                return;
            }

            BindSettingsObject();
        }

        private void BindSettingsObject()
        {
            if (settings == null)
            {
                return;
            }

            boundSettings = settings;
            settingsObject = new SerializedObject(settings);
            CacheSerializedProperties();
            CreateOctaveList();
        }

        private void CacheSerializedProperties()
        {
            seedProp = settingsObject.FindProperty("seed");
            baselineHeightProp = settingsObject.FindProperty("baselineHeight");
            noiseStrengthProp = settingsObject.FindProperty("noiseStrength");
            previewStrengthProp = settingsObject.FindProperty("previewStrength");
            blendModeProp = settingsObject.FindProperty("blendMode");
            octavesProp = settingsObject.FindProperty("octaves");
        }

        private void DrawNoiseStrengthField()
        {
            const string tooltip =
                "Scales all octave contributions before blend. 1 = default; try 1.5–2 on a flat baseline for a stronger preview.";

            if (noiseStrengthProp != null)
            {
                EditorGUILayout.PropertyField(
                    noiseStrengthProp,
                    new GUIContent("Noise Strength", tooltip));
                return;
            }

            EditorGUI.BeginChangeCheck();
            float value = EditorGUILayout.FloatField(
                new GUIContent("Noise Strength", tooltip),
                settings.noiseStrength);
            if (EditorGUI.EndChangeCheck())
            {
                RecordSettingsUndo("Change Noise Strength");
                settings.noiseStrength = Mathf.Max(0f, value);
                if (settingsObject != null)
                {
                    settingsObject.Update();
                    CacheSerializedProperties();
                }
            }
        }

        private void CreateOctaveList()
        {
            octaveList = new ReorderableList(settingsObject, octavesProp, true, true, true, true);
            octaveList.drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Noise Octaves");
            octaveList.elementHeight = EditorGUIUtility.singleLineHeight * 8f + 10f;
            octaveList.drawElementCallback = (rect, index, _, __) => DrawOctaveElement(rect, index);
            octaveList.onAddCallback = list =>
            {
                int index = list.serializedProperty.arraySize;
                list.serializedProperty.arraySize++;
                list.index = index;
                SerializedProperty element = list.serializedProperty.GetArrayElementAtIndex(index);
                var octave = new GuidedPerlinNoiseOctave();
                octave.SyncSoftCapsToAmplitude();
                CopySerializedOctave(element, octave);
            };
        }

        private void DrawOctaveElement(Rect rect, int index)
        {
            SerializedProperty element = octavesProp.GetArrayElementAtIndex(index);
            float line = EditorGUIUtility.singleLineHeight;
            float rowGap = 1f;
            rect.y += 1f;
            float y = rect.y;

            EditorGUI.PropertyField(
                new Rect(rect.x, y, rect.width, line),
                element.FindPropertyRelative("enabled"),
                new GUIContent($"Octave {index + 1}"));
            y += line + rowGap;

            float halfW = rect.width * 0.5f - 2f;
            DrawLabeledProperty(new Rect(rect.x, y, halfW, line), element.FindPropertyRelative("frequency"));
            DrawLabeledProperty(new Rect(rect.x + halfW + 4f, y, halfW, line), element.FindPropertyRelative("amplitude"));
            y += line + rowGap;

            DrawLabeledProperty(new Rect(rect.x, y, halfW, line), element.FindPropertyRelative("softLowerCap"));
            DrawLabeledProperty(new Rect(rect.x + halfW + 4f, y, halfW, line), element.FindPropertyRelative("softUpperCap"));
            y += line + rowGap;

            DrawLabeledProperty(new Rect(rect.x, y, rect.width, line), element.FindPropertyRelative("capSoftness"));
            y += line + rowGap;

            EditorGUI.PropertyField(new Rect(rect.x, y, rect.width, line), element.FindPropertyRelative("maxDamping"));
            y += line + rowGap;

            DrawLabeledProperty(new Rect(rect.x, y, halfW, line), element.FindPropertyRelative("dampingStart"));
            DrawLabeledProperty(new Rect(rect.x + halfW + 4f, y, halfW, line), element.FindPropertyRelative("dampingFull"));
        }

        private static void DrawLabeledProperty(Rect rect, SerializedProperty property, string labelOverride = null)
        {
            const float minLabelWidth = 82f;
            var label = new GUIContent(labelOverride ?? property.displayName, property.tooltip);
            float labelWidth = Mathf.Clamp(minLabelWidth, 56f, rect.width * 0.52f);
            Rect labelRect = new Rect(rect.x, rect.y, labelWidth, rect.height);
            Rect fieldRect = new Rect(rect.x + labelWidth + 2f, rect.y, rect.width - labelWidth - 2f, rect.height);
            EditorGUI.LabelField(labelRect, label);
            EditorGUI.PropertyField(fieldRect, property, GUIContent.none);
        }

        private float GetTerrainVerticalSize()
        {
            Terrain terrain = GetTargetTerrain();
            return terrain != null && terrain.terrainData != null ? terrain.terrainData.size.y : 0f;
        }

        private static void CopySerializedOctave(SerializedProperty element, GuidedPerlinNoiseOctave source)
        {
            element.FindPropertyRelative("enabled").boolValue = source.enabled;
            element.FindPropertyRelative("frequency").floatValue = source.frequency;
            element.FindPropertyRelative("amplitude").floatValue = source.amplitude;
            element.FindPropertyRelative("softLowerCap").floatValue = source.softLowerCap;
            element.FindPropertyRelative("softUpperCap").floatValue = source.softUpperCap;
            element.FindPropertyRelative("capSoftness").floatValue = source.capSoftness;
            element.FindPropertyRelative("maxDamping").floatValue = source.maxDamping;
            element.FindPropertyRelative("dampingStart").floatValue = source.dampingStart;
            element.FindPropertyRelative("dampingFull").floatValue = source.dampingFull;
        }

        private void RunPreview()
        {
            Terrain terrain = GetTargetTerrain();
            if (!TryValidateTerrain(terrain, out TerrainData terrainData))
            {
                return;
            }

            if (!previewActive)
            {
                previewSnapshot = terrainData.GetHeights(0, 0, terrainData.heightmapResolution, terrainData.heightmapResolution);
                previewSnapshot = CloneHeights(previewSnapshot);
                previewTerrain = terrain;
                previewActive = true;
            }

            float[,] output = GenerateWithProgress(
                previewSnapshot,
                terrainData.heightmapResolution,
                terrainData.size.y,
                settings.previewStrength,
                "Guided Perlin Preview");

            if (output == null)
            {
                return;
            }

            GuidedPerlinHeightmapStats.LogBeforeAfter(
                previewSnapshot,
                output,
                $"Preview (strength {settings.previewStrength:0.###})");

            terrainData.SetHeights(0, 0, output);
            SyncTerrain(terrain, terrainData);
        }

        private void RunApply()
        {
            Terrain terrain = GetTargetTerrain();
            if (!TryValidateTerrain(terrain, out TerrainData terrainData))
            {
                return;
            }

            RevertPreviewIfNeeded(silent: true);

            int resolution = terrainData.heightmapResolution;
            float[,] current = terrainData.GetHeights(0, 0, resolution, resolution);

            Undo.RegisterCompleteObjectUndo(terrainData, "Apply Guided Perlin");

            float[,] output = GenerateWithProgress(
                current,
                resolution,
                terrainData.size.y,
                1f,
                "Apply Guided Perlin");

            if (output == null)
            {
                return;
            }

            GuidedPerlinHeightmapStats.LogBeforeAfter(current, output, "Apply");

            terrainData.SetHeights(0, 0, output);
            SyncTerrain(terrain, terrainData);
            NotifyReliefControllers(terrain);
            previewActive = false;
            previewSnapshot = null;
            previewTerrain = null;
        }

        private float[,] GenerateWithProgress(
            float[,] input,
            int resolution,
            float terrainVerticalSize,
            float strength,
            string title)
        {
            if (input == null || settings.octaves == null)
            {
                return null;
            }

            try
            {
                if (resolution > 512)
                {
                    return GenerateWithProgressBar(input, resolution, terrainVerticalSize, strength, title);
                }

                return GuidedPerlinHeightmapGenerator.Generate(
                    input,
                    settings.octaves,
                    settings.seed,
                    settings.baselineHeight,
                    settings.blendMode,
                    terrainVerticalSize,
                    settings.noiseStrength,
                    strength);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private float[,] GenerateWithProgressBar(
            float[,] input,
            int resolution,
            float terrainVerticalSize,
            float strength,
            string title)
        {
            float baselineHeight = Mathf.Clamp01(settings.baselineHeight);

            GuidedPerlinMath.SeedOffsets(settings.seed, out float seedX, out float seedY);
            float[,] output = (float[,])input.Clone();
            strength = Mathf.Clamp01(strength);

            for (int y = 0; y < resolution; y++)
            {
                if (y % ProgressRowInterval == 0)
                {
                    float progress = (float)y / resolution;
                    if (EditorUtility.DisplayCancelableProgressBar(title, $"Processing row {y} / {resolution}", progress))
                    {
                        return null;
                    }
                }

                for (int x = 0; x < resolution; x++)
                {
                    float height = input[y, x];
                    float totalContribution = GuidedPerlinMath.SumOctaveContributions(
                        x,
                        y,
                        resolution,
                        height,
                        baselineHeight,
                        settings.octaves,
                        seedX,
                        seedY,
                        terrainVerticalSize);

                    float target = GuidedPerlinMath.BlendTargetHeight(
                        height,
                        baselineHeight,
                        totalContribution * settings.noiseStrength,
                        settings.blendMode);

                    float blended = Mathf.Lerp(height, target, strength);
                    output[y, x] = Mathf.Clamp01(blended);
                }
            }

            return output;
        }

        private void RunResetTerrainToBaseline()
        {
            Terrain terrain = GetTargetTerrain();
            if (!TryValidateTerrain(terrain, out TerrainData terrainData))
            {
                return;
            }

            RevertPreviewIfNeeded(silent: true);

            int resolution = terrainData.heightmapResolution;
            float baseline = Mathf.Clamp01(settings.baselineHeight);
            float[,] heights = new float[resolution, resolution];
            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    heights[y, x] = baseline;
                }
            }

            Undo.RegisterCompleteObjectUndo(terrainData, "Reset Terrain to Baseline");
            terrainData.SetHeights(0, 0, heights);
            SyncTerrain(terrain, terrainData);
            NotifyReliefControllers(terrain);
            Debug.Log($"Guided Perlin: terrain reset to baseline height {baseline:0.###} (normalized).");
        }

        private void RevertPreviewIfNeeded(bool silent)
        {
            if (!previewActive || previewSnapshot == null || previewTerrain == null)
            {
                previewActive = false;
                previewSnapshot = null;
                previewTerrain = null;
                return;
            }

            TerrainData terrainData = previewTerrain.terrainData;
            if (terrainData != null)
            {
                terrainData.SetHeights(0, 0, previewSnapshot);
                SyncTerrain(previewTerrain, terrainData);
            }

            previewActive = false;
            previewSnapshot = null;
            previewTerrain = null;

            if (!silent)
            {
                Debug.Log("Guided Perlin preview reverted.");
            }
        }

        private static void SyncTerrain(Terrain terrain, TerrainData terrainData)
        {
            terrainData.SyncHeightmap();
            terrain.Flush();
            EditorUtility.SetDirty(terrainData);
            SceneView.RepaintAll();
        }

        private static void NotifyReliefControllers(Terrain terrain)
        {
            TerrainReliefMapController[] controllers = FindObjectsByType<TerrainReliefMapController>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            for (int i = 0; i < controllers.Length; i++)
            {
                TerrainReliefMapController controller = controllers[i];
                if (controller == null || ResolveReliefTerrain(controller) != terrain)
                {
                    continue;
                }

                controller.RequestNextFrameRefresh();
            }
        }

        private static Terrain ResolveReliefTerrain(TerrainReliefMapController controller)
        {
            SerializedObject serializedController = new SerializedObject(controller);
            SerializedProperty overrideProp = serializedController.FindProperty("terrainOverride");
            var terrainOverride = overrideProp.objectReferenceValue as Terrain;
            return terrainOverride != null ? terrainOverride : controller.GetComponent<Terrain>();
        }

        private Terrain GetTargetTerrain()
        {
            return targetTerrain;
        }

        private void TryAssignTerrainFromSelection()
        {
            if (settings == null)
            {
                return;
            }

            GameObject selected = Selection.activeGameObject;
            if (selected == null)
            {
                return;
            }

            Terrain terrain = selected.GetComponent<Terrain>();
            if (terrain == null)
            {
                return;
            }

            if (targetTerrain == null || targetTerrain != terrain)
            {
                targetTerrain = terrain;
            }
        }

        private bool CanOperateOnTerrain()
        {
            return TryValidateTerrain(GetTargetTerrain(), out _) && HasEnabledOctave();
        }

        private bool TryValidateTerrain(Terrain terrain, out TerrainData terrainData)
        {
            terrainData = terrain != null ? terrain.terrainData : null;
            return terrain != null && terrainData != null;
        }

        private void RecordSettingsUndo(string label)
        {
            if (IsAssetOnDisk(settings))
            {
                Undo.RecordObject(settings, label);
            }
        }

        private float SumEnabledAmplitudes()
        {
            float sum = 0f;
            if (settings?.octaves == null)
            {
                return sum;
            }

            for (int i = 0; i < settings.octaves.Count; i++)
            {
                GuidedPerlinNoiseOctave octave = settings.octaves[i];
                if (octave != null && octave.enabled)
                {
                    sum += octave.amplitude;
                }
            }

            return sum;
        }

        private bool HasEnabledOctave()
        {
            if (settings?.octaves == null)
            {
                return false;
            }

            for (int i = 0; i < settings.octaves.Count; i++)
            {
                GuidedPerlinNoiseOctave octave = settings.octaves[i];
                if (octave != null && octave.enabled)
                {
                    return true;
                }
            }

            return false;
        }

        private int CountInvalidDampingRanges()
        {
            int count = 0;
            if (settings?.octaves == null)
            {
                return count;
            }

            for (int i = 0; i < settings.octaves.Count; i++)
            {
                GuidedPerlinNoiseOctave octave = settings.octaves[i];
                if (octave != null && octave.dampingFull <= octave.dampingStart)
                {
                    count++;
                }
            }

            return count;
        }

        private int CountOctavesWithTightSoftCaps()
        {
            int count = 0;
            if (settings?.octaves == null)
            {
                return count;
            }

            for (int i = 0; i < settings.octaves.Count; i++)
            {
                GuidedPerlinNoiseOctave octave = settings.octaves[i];
                if (octave == null || !octave.enabled)
                {
                    continue;
                }

                float limit = Mathf.Max(Mathf.Abs(octave.softLowerCap), octave.softUpperCap);
                if (limit < octave.amplitude * 0.99f)
                {
                    count++;
                }
            }

            return count;
        }

        private static bool IsTransientSettings(GuidedPerlinSettings value)
        {
            return value != null && (value.hideFlags & HideFlags.HideAndDontSave) != 0;
        }

        private static bool IsAssetOnDisk(GuidedPerlinSettings value)
        {
            return value != null && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(value));
        }

        private static float[,] CloneHeights(float[,] source)
        {
            if (source == null)
            {
                return null;
            }

            return (float[,])source.Clone();
        }
    }
}
#endif
