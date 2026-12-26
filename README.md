# GPU LiDAR and Multi-Sensor Vehicle Simulation in Unity

## Project Overview

This project was developed as part of an Autonomous Mobility Systems Lab internship assignment. It began with the implementation of a GPU-based 3D LiDAR sensor and was extended into an integrated vehicle simulation environment with multiple sensor visualizations and a telemetry dashboard.

The simulation combines a controllable vehicle, GPU LiDAR point-cloud generation, a front-facing camera, depth visualization, radar-based target detection, and live telemetry in a single Unity scene.

## Software and Hardware

- Unity Editor: **6000.1.17f1**
- Render pipeline: **Universal Render Pipeline (URP)**
- Development and testing platform: **Apple M3 / Metal**
- Implementation: **C#, Unity Compute Shaders, Shader Graph**
- LiDAR computation: GPU-based ray–triangle intersection

Performance measurements are platform-specific and were collected on Apple M3 using Metal.

## System Components

### 1. GPU-Based 3D LiDAR

The LiDAR sensor generates a configurable 3D ray pattern and performs ray–triangle intersection calculations on the GPU using a compute shader.

The implementation identifies the nearest valid intersection for each ray and makes the resulting point data available to the Unity application for visualization.

Main configuration demonstrated:

- Vertical channels: **32**
- Horizontal resolution: **1,024 samples**
- Total rays: **32,768**
- Horizontal field of view: **360°**
- Vertical field of view: **-15° to +15°**
- Configured scan rate: **10 Hz**
- Minimum range: **0.5 m**
- Maximum range: **100 m**

The point cloud is visualized in Unity and updates as the vehicle moves through the environment.

Key implementation files:

- `Assets/Scripts/GPULiDAR.cs`
- `Assets/Scripts/LiDARScan.compute`
- `Assets/Scripts/GPULiDARSceneGeometry.cs`

### 2. Vehicle Simulation

A controllable SportCar vehicle is integrated into the scene. The vehicle can move through the environment while the attached sensor outputs update.

Controls:

| Key | Action |
|---|---|
| W | Accelerate |
| S | Reverse |
| A | Steer left |
| D | Steer right |

The vehicle setup includes the LiDAR sensor, display camera, depth camera, and radar sensor.

### 3. Front-Facing Camera

A camera mounted on the vehicle provides a live front-facing view of the simulated environment. Its output is displayed on the dashboard.

### 4. Depth Camera Visualization

The depth camera uses a Render Texture and a Shader Graph-based visualization pipeline to display depth information as a grayscale image.

This is a depth visualization output, not a semantic or AI-based object-recognition system.

### 5. Radar Sensor

The radar component detects nearby scene objects using Unity physics queries. It evaluates target distance and angle within its configured detection range and field of view.

The dashboard displays detected targets and available relative-motion information.

### 6. Telemetry Dashboard

A screen-space dashboard brings the sensor outputs together:

- Front-facing camera feed
- LiDAR point-cloud visualization
- Depth camera visualization
- Radar detection readout
- Vehicle speed and sensor telemetry

The telemetry includes the configured LiDAR scan rate, total ray count, valid point information, and radar detection count.

## Performance Measurements

The following measurements were recorded during testing on Apple M3 using Metal.

| Ray Count | Compute Time | Compute Throughput | Application FPS |
|---:|---:|---:|---:|
| 8,192 | 3.276 ms | 305.25 Hz | 75.8 |
| 32,768 | 4.089 ms | 244.58 Hz | 75.1 |
| 131,072 | 13.577 ms | 73.65 Hz | 23.1 |

Compute throughput is a measurement of the time taken by the GPU computation. It is distinct from the configured LiDAR sensor scan rate of 10 Hz.

These values are hardware- and platform-specific and should not be treated as universal performance results.

## Repository Structure

Important project files include:

```text
Assets/
├── Materials/
├── Scenes/
│   └── SampleScene.unity
├── Scripts/
│   ├── GPULiDAR.cs
│   ├── LiDARScan.compute
│   ├── GPULiDARSceneGeometry.cs
│   ├── SimpleCarController.cs
│   ├── SimpleRadar.cs
│   ├── NPCVehicleMotion.cs
│   └── DashboardTelemetry.cs
├── Settings/
└── Sport Car - 3D model/

Documentation/
└── Final_Demo.mov


Then verify the README was written correctly:

```bash
head -n 25 README.md
git status --short
