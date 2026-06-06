# Guided Perlin terrain (editor)

Add multi-octave Perlin detail to a Unity Terrain while **damping** generation near manually sculpted areas. Low-frequency octaves respect large authored forms; high-frequency octaves add fine detail with lighter damping.

## Open the tool

**Tools → Terrain → Guided Perlin Apply**

Optional settings asset: **Tools → Terrain → Create Guided Perlin Settings**.

## Workflow

1. Sculpt large forms on the terrain, or use **Reset Terrain to Baseline** for a flat plane at **Baseline Height** (default `0.5` normalized).
2. Assign **Target Terrain** (selection auto-fills).
3. Tune octaves; **Preview**, then **Apply** (Undo supported on Apply).

**Preview** always uses the heightmap captured before the first preview in the session for damping.

## Global settings

| Field | Role |
|-------|------|
| **Baseline height** | Normalized 0–1 reference. Full noise where height equals baseline; damping grows with \|height − baseline\| (same above and below). Default `0.5`. |
| **Noise strength** | Multiplier on all octave contributions before blend. Default `1`. |
| **Seed** | Perlin offset (repeatable). |
| **Blend mode** | Additive, Replace from baseline, or Lerp towards generated. |
| **Preview strength** | Blend toward result during Preview only. |

## Reset terrain to baseline

Fills the entire heightmap with **Baseline Height** (Undo supported). Use before sculpting or to return to a flat starting point.

## Octave fields (tooltips in editor)

- **Soft lower / upper** — soft limits on this octave’s signed noise contribution before damping.
- **Cap softness** — `0` = hard clamp at caps; higher = gentler rolloff past caps.
- **Damp start / full (m)** — world meters of \|height − baseline\| where damping begins / reaches **Max damping**.

## Limits

- Heights are normalized 0–1 (× Terrain Size Y for world meters).
- Preview has no Undo; **Apply** and **Reset Terrain to Baseline** do.
