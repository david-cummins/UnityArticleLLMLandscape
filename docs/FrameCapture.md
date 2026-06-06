# Frame capture

This project targets deterministic, high-quality frame sequences (for example PNG image sequences for editing or GIF assembly).

## Quick orientation

1. Prefer Unity Recorder for production captures (`Tools/Capture/Install Unity Recorder`, then `Tools/Capture/Open Recorder Window`).
2. Use PNG image sequence output with constant/frame-locked timing.
3. Use `FrameCaptureRunner` only when you need runtime/build automation or custom capture control.

## Recommended path: Unity Recorder (highest quality)

1. Open `Tools/Capture/Install Unity Recorder` to install `com.unity.recorder`.
2. Open `Tools/Capture/Open Recorder Window`.
3. Add an **Image Sequence** recorder.
4. Set output format to **PNG**.
5. Set target frame rate and resolution (for example 60 FPS at 3840x2160).
6. Use constant/frame-locked timing mode to prioritize smooth deterministic output.
7. Save the recorder preset for repeatable captures.

## Runtime fallback path (custom script)

1. Create a settings asset from `Tools/Capture/Create FrameCaptureSettings Asset`.
2. Add `FrameCaptureRunner` to a scene object.
3. Assign `FrameCaptureSettings` and a capture camera.
4. Configure:
   - target FPS
   - max frames
   - output resolution
   - session/file naming
5. Enable `Auto Start On Play` or call `StartCapture()` from your scene driver/timeline logic.

## Output location and naming

- Default output root: `<Project>/Captures/<SessionName>`
- PNG naming pattern: `<FilePrefix>_000000.png`, `<FilePrefix>_000001.png`, ...

## Smooth timing notes

- Capture timing is frame-driven (`Time.captureFramerate`) rather than wall-clock driven.
- Optional VSync disable during capture helps avoid realtime pacing jitter.
- Keep scripted events tied to deterministic frame progression during capture sessions.
