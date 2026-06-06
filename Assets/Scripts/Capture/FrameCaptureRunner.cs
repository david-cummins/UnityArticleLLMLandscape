using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Events;

namespace ArticleLLMLandscape.Capture
{
    public sealed class FrameCaptureRunner : MonoBehaviour
    {
        [SerializeField] private FrameCaptureSettings settings;
        [SerializeField] private UnityEvent onCaptureStarted;
        [SerializeField] private UnityEvent onCaptureCompleted;

        private bool isCapturing;
        private int previousVsyncCount;
        private int previousCaptureFramerate;
        private RenderTexture captureTarget;
        private Texture2D readbackTexture;

        public bool IsCapturing => isCapturing;

        private void Start()
        {
            if (settings != null && settings.autoStartOnPlay)
            {
                StartCapture();
            }
        }

        public void StartCapture()
        {
            if (isCapturing || settings == null)
            {
                return;
            }

            Camera cam = settings.captureCamera != null ? settings.captureCamera : Camera.main;
            if (cam == null)
            {
                Debug.LogError("FrameCaptureRunner: no camera assigned and no Camera.main found.");
                return;
            }

            previousVsyncCount = QualitySettings.vSyncCount;
            previousCaptureFramerate = Time.captureFramerate;

            if (settings.disableVsyncDuringCapture)
            {
                QualitySettings.vSyncCount = 0;
            }

            Time.captureFramerate = settings.targetFramerate;

            captureTarget = new RenderTexture(
                settings.outputWidth,
                settings.outputHeight,
                24,
                RenderTextureFormat.ARGB32)
            {
                antiAliasing = 1
            };

            readbackTexture = new Texture2D(
                settings.outputWidth,
                settings.outputHeight,
                TextureFormat.RGB24,
                false);

            isCapturing = true;
            onCaptureStarted?.Invoke();
            StartCoroutine(CaptureSequence(cam));
        }

        public void StopCapture()
        {
            if (!isCapturing)
            {
                return;
            }

            isCapturing = false;
            Time.captureFramerate = previousCaptureFramerate;
            QualitySettings.vSyncCount = previousVsyncCount;

            if (captureTarget != null)
            {
                captureTarget.Release();
                Destroy(captureTarget);
                captureTarget = null;
            }

            if (readbackTexture != null)
            {
                Destroy(readbackTexture);
                readbackTexture = null;
            }

            onCaptureCompleted?.Invoke();
        }

        private IEnumerator CaptureSequence(Camera cameraToRender)
        {
            string sessionFolder = CaptureSessionNamer.GetSessionFolder(settings);
            Directory.CreateDirectory(sessionFolder);
            Debug.Log($"FrameCaptureRunner: writing PNG sequence to {sessionFolder}");

            RenderTexture previousTarget = cameraToRender.targetTexture;

            for (int frame = 0; frame < settings.maxFrames && isCapturing; frame++)
            {
                cameraToRender.targetTexture = captureTarget;
                cameraToRender.Render();

                RenderTexture previousActive = RenderTexture.active;
                RenderTexture.active = captureTarget;

                readbackTexture.ReadPixels(
                    new Rect(0, 0, settings.outputWidth, settings.outputHeight),
                    0,
                    0,
                    false);
                readbackTexture.Apply(false, false);

                byte[] png = readbackTexture.EncodeToPNG();
                string path = CaptureSessionNamer.BuildFramePath(settings, frame);
                File.WriteAllBytes(path, png);

                RenderTexture.active = previousActive;
                cameraToRender.targetTexture = previousTarget;

                yield return new WaitForEndOfFrame();
            }

            cameraToRender.targetTexture = previousTarget;
            StopCapture();
        }
    }
}
