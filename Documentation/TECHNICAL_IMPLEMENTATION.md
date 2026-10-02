# Technical Implementation

## 1. Problem being solved

The assignment asks for a standalone 3D LiDAR sensor inside Unity. The important part is not simply drawing laser lines. Each LiDAR measurement must represent the location where a ray from the sensor intersects the simulated environment.

For every scan, the sensor therefore needs to answer:

> For this ray direction, what point in the scene does the ray hit, and how far away is that point?

The assignment requires the ray/scene intersection computation to happen on the GPU.

## 2. Sensor model

The sensor is configured as a vertical × horizontal sampling grid.

For the demonstrated default:

- 32 vertical channels
- -15° to +15° vertical field of view
- 360° horizontal field of view
- 1024 horizontal samples

This gives:

`32 × 1024 = 32,768 measurements per scan`

Changing horizontal resolution changes the total computational workload while leaving the vertical channel count fixed.

## 3. GPU computation

The C# `GPULiDAR` component creates a GPU `ComputeBuffer` containing one 3D result per LiDAR measurement.

The implementation uses a Unity Compute Shader. The shader is dispatched in groups of 64 threads:

`threadGroups = ceil(totalPoints / 64)`

The C# side sends the scan configuration to the compute shader, including:

- horizontal resolution
- vertical channels
- elevation limits
- horizontal FOV
- minimum range
- maximum range

The implementation also connects the GPU depth textures used by the LiDAR computation.

The important design decision is that the expensive per-ray scene-intersection work is performed in parallel on the GPU rather than by issuing thousands of CPU `Physics.Raycast` calls.

## 4. GPU → CPU data flow

The data path is:

1. Unity scene geometry is rendered into GPU depth information.
2. `GPULiDAR` provides the scan parameters to the Compute Shader.
3. The Compute Shader processes the ray samples on the GPU.
4. Each result is written to the GPU result buffer.
5. C# calls `ComputeBuffer.GetData(...)`.
6. The returned points are stored in CPU arrays.
7. Valid points remain in the sensor coordinate frame for D3.
8. A second representation converts valid points into world space for visualisation.

The implementation therefore keeps two concepts separate:

- **sensor-frame points**: the actual D3 output
- **world-space points**: used to place the point cloud correctly in Unity for display

## 5. Valid / invalid measurements

The implementation checks:

`minRange <= range <= maxRange`

and also rejects values effectively equal to zero.

For invalid measurements, the current implementation uses:

- sensor-frame point = `(0, 0, 0)`
- world-space point = `(0, 0, 0)`
- measured range = `0`

This is the documented invalid-point representation.

## 6. Point-cloud visualisation

The current scan is passed to `LiDARPointCloud`.

The visualiser receives:

- world-space points
- corresponding measured ranges

The points are displayed in Unity and coloured according to range. This makes the sensor output visually inspectable while keeping the actual D3 output in the sensor frame.

## 7. Continuous scanning

The sensor runs continuously using a scan loop.

The requested scan interval is:

`scan interval = 1 / scan rate`

After each scan:

1. GPU scan is performed.
2. Point cloud is updated.
3. Scan counters are updated.
4. The coroutine waits for the configured interval.
5. The next scan begins.

## 8. Validation approach

The implementation includes a centre-ray check.

The centre ray is approximately:

- horizontal angle = 0°
- vertical angle = 0°
- sensor direction = +Z

The code also contains an independent CPU `Physics.Raycast` reference for the same centre direction. This is used as a validation reference rather than as the LiDAR implementation itself.

The recorded GPU result reported:

- centre-ray range: **4.500161 m**
- centre sensor-frame point: **(0.00, 0.04, 4.50)**

The scene also reports:

- closest valid range: **3.863703 m**
- furthest valid range: **39.47465 m**
- valid points: **22,893 / 32,768**

The centre-ray result is consistent with the approximately 4.5 m verification target used in the scene.

## 9. Performance measurement

The demonstrated D6 measurements were collected on an Apple M3 using Metal.

| Rays / scan | Horizontal resolution | Scan time | Achievable scan rate | Frame rate |
|---:|---:|---:|---:|---:|
| 8,192 | 256 | 5.552 ms | 180.12 Hz | 146.9 FPS |
| 32,768 | 1,024 | 4.152 ms | 240.85 Hz | 82.5 FPS |
| 131,072 | 4,096 | 13.032 ms | 76.74 Hz | 42.5 FPS |

The three configurations span more than one order of magnitude in total ray count.

The 32,768-ray result has a lower measured scan time than the 8,192-ray result in the recorded run. This should not be interpreted as a general scaling law; the measurements are single recorded runs and can be affected by GPU scheduling, synchronisation, scene state and measurement overhead.

The 131,072-ray case clearly shows the expected increase in computational load: the scan takes longer and the running frame rate is lower.

## 10. Main engineering challenges

### Challenge 1 — Making LiDAR genuinely GPU-based

A CPU `Physics.Raycast` loop would be straightforward, but it would not satisfy the assignment. The solution was to move the ray/scene intersection computation to a Compute Shader and use GPU buffers for the results.

### Challenge 2 — Converting GPU results into useful C# data

The GPU result cannot simply be treated as an ordinary C# array. A `ComputeBuffer` is used as the bridge, followed by `GetData(...)` to retrieve the completed scan on the CPU.

### Challenge 3 — Separating data from visualisation

The assignment requires sensor-frame output. Unity visualisation, however, is easier when points are in world coordinates. The implementation therefore preserves sensor-frame points for D3 and separately transforms them into world space for display.

### Challenge 4 — Handling invalid points

Measurements outside the configured range need an explicit policy. The implementation uses `(0,0,0)` with range `0` so that invalid measurements are distinguishable from valid points.

## 11. Current limitations

- The documented performance measurements are platform-specific to Apple M3 / Metal.
- The current validation evidence includes the centre-ray measurement and an independent CPU raycast reference in code; a more extensive numerical error study across multiple known targets would strengthen D5.
- No intensity model, Gaussian range noise or motion distortion was implemented.
- The implementation is intended as a simulation sensor, not a physical LiDAR model with all hardware effects.
- `GetData(...)` introduces a GPU-to-CPU synchronisation/data-transfer step that may become significant at very high ray counts.

## 12. Possible improvements

Future work could include:

1. Asynchronous GPU readback to reduce CPU/GPU synchronisation.
2. Multiple known-distance validation targets.
3. Automated error statistics across all validation targets.
4. Configurable Gaussian range noise.
5. Per-point intensity based on material/surface properties.
6. Motion distortion across the scan period.
7. Additional profiling using GPU timing tools.
