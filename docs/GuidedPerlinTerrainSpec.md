# Guided Perlin Terrain Generator - Unity 6 Editor Tool Specification

## Overview

This tool provides guided procedural terrain generation for Unity 6 Terrain objects.

Unlike traditional terrain generators, it is designed to work *with* manual terrain sculpting rather than replacing it.

The user first creates large-scale terrain features using Unity's built-in terrain tools. The generator then applies configurable multi-octave Perlin noise while selectively damping generation around manually authored features.

Primary goals:

- Multi-octave Perlin noise generation
- Per-octave frequency and amplitude control
- Per-octave soft upper/lower contribution caps
- Terrain-guided damping
- Strong damping for low frequencies
- Weak damping for high frequencies
- Preserve manually sculpted terrain while adding natural detail

---

# Invocation

Do not attach the script to Terrain GameObjects.

Recommended implementation:

```text
Tools
└── Terrain
    └── Guided Perlin Apply
```

Implement as:

```csharp
public class GuidedPerlinWindow : EditorWindow
{
    [MenuItem("Tools/Terrain/Guided Perlin Apply")]
    public static void ShowWindow()
    {
        GetWindow<GuidedPerlinWindow>();
    }
}
```

Alternative invocation options:

- Context menu on Terrain
- Custom editor toolbar button
- Terrain preset asset
- ScriptableObject-based generation profile

---

# User Interface

## Global Settings

```text
Target Terrain
Seed
Baseline Height
Preview Strength
Blend Mode
```

Blend modes:

```text
Additive
Replace From Baseline
Lerp Towards Generated
```

---

## Octave List

Each octave contains:

```csharp
[Serializable]
public class NoiseOctave
{
    public bool enabled = true;

    public float frequency = 1f;
    public float amplitude = 0.03f;

    public float softLowerCap = -0.05f;
    public float softUpperCap =  0.05f;

    public float capSoftness = 0.02f;

    [Range(0,1)]
    public float maxDamping = 0.8f;

    public float dampingStart = 0.005f;
    public float dampingFull = 0.05f;
}
```

---

# Recommended Default Octaves

```csharp
new NoiseOctave
{
    frequency = 0.75f,
    amplitude = 0.080f,
    maxDamping = 1.00f
},

new NoiseOctave
{
    frequency = 1.50f,
    amplitude = 0.040f,
    maxDamping = 0.75f
},

new NoiseOctave
{
    frequency = 3.00f,
    amplitude = 0.020f,
    maxDamping = 0.45f
},

new NoiseOctave
{
    frequency = 6.00f,
    amplitude = 0.010f,
    maxDamping = 0.20f
},

new NoiseOctave
{
    frequency = 12.0f,
    amplitude = 0.005f,
    maxDamping = 0.05f
};
```

Rationale:

| Octave | Purpose |
|----------|----------|
| 1 | Large mountain ranges and valleys |
| 2 | Major hills |
| 3 | Secondary terrain forms |
| 4 | Small ridges |
| 5 | Fine detail |

---

# Terrain Guidance System

## Principle

Generation should be strongest where the terrain remains at the baseline height.

Generation should weaken rapidly as the terrain differs from the baseline.

This allows manual sculpting to control terrain shape while procedural generation fills in untouched regions.

---

## Baseline Height

Typically:

```csharp
baselineHeight = 0f;
```

Alternative options:

```text
Use Constant Value
Use Average Terrain Height
Use Terrain Center Height
```

---

# Damping Calculation

Measure distance from baseline:

```csharp
float deviation =
    Mathf.Abs(inputHeight - baselineHeight);
```

Convert to damping factor:

```csharp
float t =
    Mathf.InverseLerp(
        octave.dampingStart,
        octave.dampingFull,
        deviation);

t = Mathf.SmoothStep(0f, 1f, t);
```

Apply maximum damping:

```csharp
float damping =
    t * octave.maxDamping;
```

Convert into generation weight:

```csharp
float applyWeight =
    1f - damping;
```

Behavior:

```text
Untouched terrain:
    applyWeight = 1

Heavily modified terrain:
    applyWeight approaches
    (1 - maxDamping)
```

---

# Noise Generation

Generate Perlin noise:

```csharp
float raw =
    Mathf.PerlinNoise(
        nx * octave.frequency + seedX,
        ny * octave.frequency + seedY);
```

Convert to signed range:

```csharp
float centered =
    raw * 2f - 1f;
```

Apply amplitude:

```csharp
float contribution =
    centered * octave.amplitude;
```

---

# Soft Contribution Caps

Purpose:

- Create plateaus
- Create basins
- Prevent excessive peaks
- Avoid hard clipping artifacts

Implementation:

```csharp
float SoftClamp(
    float value,
    float min,
    float max,
    float softness)
{
    if (softness <= 0)
        return Mathf.Clamp(value, min, max);

    if (value < min)
    {
        return min +
               (value - min) /
               (1f +
                Mathf.Abs(value - min) / softness);
    }

    if (value > max)
    {
        return max +
               (value - max) /
               (1f +
                Mathf.Abs(value - max) / softness);
    }

    return value;
}
```

Apply:

```csharp
contribution =
    SoftClamp(
        contribution,
        octave.softLowerCap,
        octave.softUpperCap,
        octave.capSoftness);
```

---

# Generation Loop

```csharp
float[,] original =
    terrainData.GetHeights(
        0,
        0,
        resolution,
        resolution);

float[,] output =
    (float[,])original.Clone();

for (int y = 0; y < resolution; y++)
{
    for (int x = 0; x < resolution; x++)
    {
        float height =
            original[y, x];

        float totalContribution = 0f;

        foreach (var octave in octaves)
        {
            if (!octave.enabled)
                continue;

            float nx =
                (float)x / (resolution - 1);

            float ny =
                (float)y / (resolution - 1);

            float raw =
                Mathf.PerlinNoise(
                    nx * octave.frequency + seedX,
                    ny * octave.frequency + seedY);

            float centered =
                raw * 2f - 1f;

            float contribution =
                centered * octave.amplitude;

            contribution =
                SoftClamp(
                    contribution,
                    octave.softLowerCap,
                    octave.softUpperCap,
                    octave.capSoftness);

            float deviation =
                Mathf.Abs(
                    height - baselineHeight);

            float t =
                Mathf.InverseLerp(
                    octave.dampingStart,
                    octave.dampingFull,
                    deviation);

            t = Mathf.SmoothStep(0, 1, t);

            float applyWeight =
                1f -
                (t * octave.maxDamping);

            totalContribution +=
                contribution *
                applyWeight;
        }

        output[y, x] =
            Mathf.Clamp01(
                height +
                totalContribution);
    }
}
```

---

# Undo Support

Required:

```csharp
Undo.RegisterCompleteObjectUndo(
    terrainData,
    "Apply Guided Perlin");
```

Apply:

```csharp
terrainData.SetHeights(
    0,
    0,
    output);
```

---

# Future Enhancements

## Damping Visualization

Display heatmap showing:

```text
Green = full generation
Red = fully damped
```

---

## Noise Preview

Preview individual octaves before applying.

---

## Presets

Allow saving:

```text
Mountainous
Rolling Hills
Island
Plateau
Canyon
```

as ScriptableObject assets.

---

## Alternative Noise Types

Future extension:

```text
Perlin
Simplex
OpenSimplex
Ridged Noise
Worley Noise
```

---

# Expected Workflow

1. Create Terrain.
2. Sculpt major mountains, valleys, rivers and roads manually.
3. Open Guided Perlin Apply.
4. Use strong damping on low-frequency octaves.
5. Use weak damping on high-frequency octaves.
6. Preview.
7. Apply.
8. Repeat as needed.

Result:

- Manual terrain remains recognizable.
- Large terrain forms stay under artist control.
- Small-scale terrain detail is automatically generated.
- Authored features avoid becoming unnaturally smooth.
