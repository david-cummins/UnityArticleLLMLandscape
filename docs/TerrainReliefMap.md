# Terrain relief map (height to color)

Drive terrain splat weights from **world height** so the surface reads like a relief or hypsometric map. Colors come from a **Gradient** (sorted color keys become terrain layers). **SoftBlend** lerps between adjacent stops; **HardBands** picks the nearest stop.

## Setup

1. Create settings: `Tools/Terrain/Create Terrain Relief Map Settings`.
2. Select your Terrain and run `Tools/Terrain/Add Terrain Relief Map Controller To Selected`.
3. Assign the settings asset on `TerrainReliefMapController`.
4. The controller uses the **Terrain** on the same GameObject. If the controller sits elsewhere, assign **Terrain Override** on the controller (not on the settings asset—assets cannot reference scene terrains).

## Height range

- **AutoFromTerrainHeights** — Min/max world Y are computed from the current heightmap each refresh (good when heights animate).
- **ManualRange** — Map `minWorldY` → relief parameter 0 and `maxWorldY` → 1. `maxWorldY` must be greater than `minWorldY`.

## Blending

- **SoftBlend** — Between two gradient stops, only those two terrain layers get weight; weights interpolate linearly in RGB (piecewise-linear ramp along the gradient).
- **HardBands** — Each point uses a single layer (nearest stop in gradient time).

## Updates

- **Continuous updates** — Refreshes on a timer, or every frame if `minUpdateIntervalSeconds` is 0.
- **Refresh on enable** — One refresh when the component enables (useful in Play Mode).

Call `RefreshRelief()` from scripts for a manual pass. After changing heights elsewhere, you can call `RequestNextFrameRefresh()` to pull the next update sooner.

## Matte vs shiny (URP)

URP **Terrain Lit** can treat the **diffuse texture alpha** as **smoothness**. Relief layers use opaque colors (alpha 1), which reads as very glossy unless smoothness is forced from a constant.

On **`TerrainReliefMapSettings`**, use **Layer Smoothness** `0` and **Layer Metallic** `0` (defaults). Each refresh sets every relief layer to `smoothnessSource = Constant` so the slider values apply.

For terrains **not** using this controller: select each **Terrain Layer** asset (or expand layers on the terrain), set **Smoothness Source** to **Constant**, **Smoothness** to `0`, **Metallic** to `0`. Alternatively assign a **Terrain Material** override on the Terrain component that matches your look (still URP Terrain Lit–compatible unless you use a custom shader).

## Limits and caveats

- Unity terrains support a limited number of splat layers (typically **8**). Extra gradient color keys are dropped with a console warning.
- This workflow **replaces** the terrain’s **TerrainLayer** list and **alphamaps** whenever stops change. Keep a backup or use a duplicate terrain if you rely on hand-painted splats.
- Runtime-created layers and 1×1 solid textures are owned by the controller and destroyed with it.

## Works with height lerp

If the heightmap changes over time (for example `TerrainHeightLerpController`), leave **AutoFromTerrainHeights** on and a non-zero or zero update interval so splats track the new heights.
