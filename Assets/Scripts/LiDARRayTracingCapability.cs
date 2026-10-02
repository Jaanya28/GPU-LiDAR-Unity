using UnityEngine;

public class LiDARRayTracingCapability : MonoBehaviour
{
    private void Start()
    {
        Debug.Log("===== LiDAR GPU CAPABILITY CHECK =====");

        Debug.Log(
            "Graphics API: " +
            SystemInfo.graphicsDeviceType
        );

        Debug.Log(
            "GPU: " +
            SystemInfo.graphicsDeviceName
        );

        Debug.Log(
            "GPU Vendor: " +
            SystemInfo.graphicsDeviceVendor
        );

        Debug.Log(
            "Compute Shaders Supported: " +
            SystemInfo.supportsComputeShaders
        );

        Debug.Log(
            "Ray Tracing Supported: " +
            SystemInfo.supportsRayTracing
        );

        Debug.Log(
            "Inline Ray Tracing Supported: " +
            SystemInfo.supportsInlineRayTracing
        );

        Debug.Log(
            "Ray Tracing Shaders Supported: " +
            SystemInfo.supportsRayTracingShaders
        );

        Debug.Log("======================================");
    }
}