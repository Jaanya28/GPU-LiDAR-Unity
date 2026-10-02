# Validation and Performance Record

## D5 — Metric validation

### What was checked

The LiDAR sensor was checked using a centre-ray measurement and a known approximately 4.5 m verification target in the Unity scene.

The implementation identifies the centre sample using:

- horizontal index = horizontal resolution / 2
- vertical index = vertical channels / 2

The corresponding ray is treated as the sensor's forward direction.

### Recorded result

The final Unity run reported:

- **GPU centre-ray range:** 4.500161 m
- **D3 centre sensor-frame point:** (0.00, 0.04, 4.50)

The same implementation contains a CPU `Physics.Raycast` reference for the centre direction so that the GPU result can be compared against Unity's physics raycast during validation.

### Additional scan statistics

For the 32-channel × 1024-sample configuration:

- Total rays: 32,768
- Valid points: 22,893
- Closest valid range: 3.863703 m
- Furthest valid range: 39.47465 m

These values demonstrate that the scan is returning structured metric 3D measurements rather than only producing a visual effect.

## D6 — Performance

The assignment asks for at least three ray counts spanning at least one order of magnitude, with scan time, achievable scan rate, frame rate and GPU model reported.

The recorded runs were made on:

**Apple M3 GPU, Metal**

| Configuration | Rays | Scan time | Achievable rate | FPS |
|---|---:|---:|---:|---:|
| 32 × 256 | 8,192 | 5.552 ms | 180.12 Hz | 146.9 |
| 32 × 1,024 | 32,768 | 4.152 ms | 240.85 Hz | 82.5 |
| 32 × 4,096 | 131,072 | 13.032 ms | 76.74 Hz | 42.5 |

### Interpretation

The 131,072-ray configuration is 16× the ray count of the 8,192-ray configuration. It also produces a substantially higher scan time and lower frame rate.

The 8,192 and 32,768 measurements should be treated as recorded benchmark observations rather than as a strict monotonic scaling curve because GPU workloads include synchronisation and scheduling effects.

## Evidence captured

The repository should include the following screenshots in `Documentation/figures/`:

1. `lidar_072937.png` — 32,768-ray LiDAR output and D6 result.
2. `lidar_073040.png` — 8,192-ray configuration and D6 result.
3. `performance_073217.png` — 131,072-ray configuration and D6 result.
4. `performance_073542.png` — final point cloud and metric validation console output.

## Recommended final validation run

Before submission, run the scene once more and capture:

1. LiDAR point cloud visible in Game view.
2. Inspector showing sensor configuration.
3. Console showing centre-ray range and valid-point count.
4. Three D6 benchmark results.
5. Unity version and GPU/API visible if possible.

This gives the mentor a direct visual link between configuration, output, validation and performance.
