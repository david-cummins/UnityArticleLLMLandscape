# Terrain height lerp

Use this when you want one primary terrain to morph through a sequence of supplementary terrains.

## Setup

1. Create settings asset from `Tools/Terrain/Create Terrain Height Lerp Settings`.
2. Select your primary Terrain object and run `Tools/Terrain/Add Terrain Height Lerp Controller To Selected`.
3. In `TerrainHeightLerpController`, assign the `TerrainHeightLerpSettings` asset.
4. In settings:
   - assign the primary terrain (optional if controller is on the primary terrain object)
   - add supplementary terrain entries in the desired sequence order
   - set global `Start Delay Seconds`
   - set per-entry `Step Delay Seconds` and `Step Period Seconds`
   - choose lerp function (`Linear`, `SmoothStep`, `EaseIn`, `EaseOut`, `EaseInOut`, or `AnimationCurve`)
5. Enter Play Mode and use the inspector `Start / Stop / Reset` buttons, or enable `Auto Start On Play`.

## Sequential behavior

- Lerping is sequential: the controller interpolates from current primary heights to each supplementary terrain in list order.
- Each step starts from the primary's current heights after the prior step finishes.
- Optional looping reruns the sequence from the original primary height state captured at sequence start.

## Resolution and terrain size behavior

- Different heightmap resolutions are supported.
- Supplementary terrains are sampled into the primary terrain resolution using bilinear sampling in normalized UV space.
- If world size differs between terrains, the tool logs warnings and still runs, but the result may appear stretched.

## UnityEvents for custom logic

The controller exposes UnityEvents so custom effects can run without changing core code:

- `onSequenceStarted`
- `onSequenceCompleted`
- `onStepLerpStarted`
- `onStepLerpCompleted`

Examples:

- trigger particle or audio effects per step start/end
- enable or disable scene objects during a transition step
- call custom scripts through inspector event bindings
