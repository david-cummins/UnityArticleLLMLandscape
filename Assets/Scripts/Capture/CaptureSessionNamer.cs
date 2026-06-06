using System.IO;

namespace ArticleLLMLandscape.Capture
{
    public static class CaptureSessionNamer
    {
        public static string GetSessionFolder(FrameCaptureSettings settings)
        {
            string root = settings.outputRootFolder;
            if (string.IsNullOrWhiteSpace(root))
            {
                string projectRoot = Directory.GetParent(UnityEngine.Application.dataPath)?.FullName
                    ?? UnityEngine.Application.dataPath;
                root = Path.Combine(projectRoot, "Captures");
            }

            return Path.Combine(root, settings.sessionName);
        }

        public static string BuildFramePath(FrameCaptureSettings settings, int frameIndex)
        {
            string sessionFolder = GetSessionFolder(settings);
            Directory.CreateDirectory(sessionFolder);

            string padded = frameIndex.ToString().PadLeft(settings.frameNumberPadding, '0');
            string fileName = $"{settings.filePrefix}_{padded}.png";
            return Path.Combine(sessionFolder, fileName);
        }
    }
}
