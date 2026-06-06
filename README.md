# Article LLM Landscape

This Unity project generates educational animated image sequences and GIF-ready frame outputs.

Scenes are intended to run non-interactively with scripted timing, then be captured frame-by-frame as high-quality images.

## Focus

- **Editor tooling** — Author and configure scene content (splines, terrain interpolation, shot preparation).
- **Runtime** — Deterministic motion, property animation, 2D annotation overlays in 3D scenes, and capture-friendly timing.

## Features (details in `docs/`)

| Topic | Summary |
|--------|--------|
| [Terrain height lerp](docs/TerrainHeightLerp.md) | Morph a primary terrain through a sequence of supplementary terrains with timed steps and optional UnityEvents. |
| [Terrain relief map](docs/TerrainReliefMap.md) | Color terrain by world Y using a configurable gradient, soft or hard blending, with timed refresh for animated heights. |
| [Frame capture](docs/FrameCapture.md) | Unity Recorder (preferred) or `FrameCaptureRunner` for PNG sequences, naming, and deterministic frame timing. |

Add new feature guides under [docs/](docs/) and link them here in one line each so this file stays a short index.
