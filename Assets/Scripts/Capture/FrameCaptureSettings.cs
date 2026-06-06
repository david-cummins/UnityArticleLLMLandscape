using UnityEngine;

namespace ArticleLLMLandscape.Capture
{
    [CreateAssetMenu(
        fileName = "FrameCaptureSettings",
        menuName = "ArticleLLMLandscape/Capture/Frame Capture Settings")]
    public sealed class FrameCaptureSettings : ScriptableObject
    {
        [Header("Output")]
        [Tooltip("When empty, captures are written to <Project>/Captures/<SessionName>.")]
        public string outputRootFolder = string.Empty;

        [Tooltip("Folder name for this capture session.")]
        public string sessionName = "shot";

        [Tooltip("Prefix used for each image file.")]
        public string filePrefix = "frame";

        [Tooltip("Zero padding for frame number, e.g. 6 => frame_000123.png.")]
        [Min(1)]
        public int frameNumberPadding = 6;

        [Header("Frame Sequence")]
        [Min(1)]
        public int targetFramerate = 60;

        [Min(1)]
        public int maxFrames = 300;

        [Header("Render")]
        public Camera captureCamera;

        [Min(1)]
        public int outputWidth = 1920;

        [Min(1)]
        public int outputHeight = 1080;

        [Tooltip("When enabled, capture runs from frame 0 as soon as Play Mode starts.")]
        public bool autoStartOnPlay = false;

        [Tooltip("Disables vsync while capturing so simulation advances only by capture step.")]
        public bool disableVsyncDuringCapture = true;
    }
}
