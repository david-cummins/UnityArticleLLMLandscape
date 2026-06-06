#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace ArticleLLMLandscape.Capture.Editor
{
    public static class RecorderPresetBootstrap
    {
        private const string RecorderPackageName = "com.unity.recorder";
        private static AddRequest addRequest;

        [MenuItem("Tools/Capture/Install Unity Recorder")]
        public static void InstallRecorder()
        {
            if (addRequest != null && !addRequest.IsCompleted)
            {
                Debug.Log("Recorder installation already in progress.");
                return;
            }

            addRequest = Client.Add(RecorderPackageName);
            EditorApplication.update += PollInstallRequest;
            Debug.Log("Installing Unity Recorder package...");
        }

        [MenuItem("Tools/Capture/Open Recorder Window")]
        public static void OpenRecorderWindow()
        {
            Type windowType = Type.GetType("UnityEditor.Recorder.RecorderWindow, Unity.Recorder.Editor");
            if (windowType == null)
            {
                Debug.LogWarning(
                    "Unity Recorder is not installed yet. Use Tools/Capture/Install Unity Recorder first.");
                return;
            }

            EditorWindow.GetWindow(windowType);
            Debug.Log(
                "Recorder opened. Configure Image Sequence -> PNG, set Constant/Frame-locked mode, and save a preset.");
        }

        [MenuItem("Tools/Capture/Create FrameCaptureSettings Asset")]
        public static void CreateSettingsAsset()
        {
            var asset = ScriptableObject.CreateInstance<FrameCaptureSettings>();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/FrameCaptureSettings.asset");
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        private static void PollInstallRequest()
        {
            if (addRequest == null || !addRequest.IsCompleted)
            {
                return;
            }

            EditorApplication.update -= PollInstallRequest;

            if (addRequest.Status == StatusCode.Success)
            {
                Debug.Log($"Installed {RecorderPackageName} successfully.");
                return;
            }

            Debug.LogError($"Failed to install {RecorderPackageName}: {addRequest.Error?.message}");
        }
    }
}
#endif
