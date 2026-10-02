using System.Collections;
using System.Diagnostics;
using UnityEngine;

public class GPULiDAR : MonoBehaviour
{
    [Header("GPU")]
    [SerializeField]
    private ComputeShader lidarCompute;


    [Header("Vertical Scan")]
    [SerializeField]
    private int verticalChannels = 32;

    [SerializeField]
    private float minElevationAngle = -15f;

    [SerializeField]
    private float maxElevationAngle = 15f;


    [Header("Horizontal Scan")]
    [SerializeField]
    private int horizontalResolution = 1024;

    [SerializeField]
    private float horizontalFOV = 360f;


    [Header("Range")]
    [SerializeField]
    private float minRange = 0.5f;

    [SerializeField]
    private float maxRange = 100f;


    [Header("Scan Rate")]
    [SerializeField]
    private float scanRate = 10f;


    [Header("Performance Measurement")]
    [SerializeField]
    private bool enablePerformanceMeasurement = true;

    [SerializeField]
    private int performanceSampleCount = 20;


    // ------------------------------------------------------------
    // GPU DATA
    // ------------------------------------------------------------

    private ComputeBuffer pointBuffer;

    private int kernel;

    private Vector3[] gpuMeasuredPoints;

    private Vector3[] sensorFramePoints;

    private Vector3[] worldPoints;

    private float[] measuredRanges;


    // ------------------------------------------------------------
    // SCENE GEOMETRY
    // ------------------------------------------------------------

    private GPULiDARSceneGeometry sceneGeometry;


    // ------------------------------------------------------------
    // VISUALIZATION
    // ------------------------------------------------------------

    private LiDARPointCloud pointCloudRenderer;


    // ------------------------------------------------------------
    // SCAN LOOP
    // ------------------------------------------------------------

    private Coroutine scanCoroutine;


    // ------------------------------------------------------------
    // SCAN RATE REPORTING
    // ------------------------------------------------------------

    private int scansThisSecond = 0;

    private float scanRateTimer = 0f;


    // ------------------------------------------------------------
    // VALIDATION
    // ------------------------------------------------------------

    private bool centerVerificationDone = false;


    // ------------------------------------------------------------
    // PERFORMANCE MEASUREMENT
    // ------------------------------------------------------------

    private Stopwatch scanStopwatch =
        new Stopwatch();

    private double accumulatedScanMilliseconds = 0.0;

    private int performanceSamples = 0;

    private float accumulatedFrameTime = 0f;

    private int accumulatedFrames = 0;

    private bool performanceWindowStarted = false;

    private bool performanceCompleted = false;


    // ------------------------------------------------------------
    // PUBLIC CONFIGURATION
    // ------------------------------------------------------------

    public int VerticalChannels =>
        verticalChannels;

    public float MinElevationAngle =>
        minElevationAngle;

    public float MaxElevationAngle =>
        maxElevationAngle;

    public int HorizontalResolution =>
        horizontalResolution;

    public float HorizontalFOV =>
        horizontalFOV;

    public float MinRange =>
        minRange;

    public float MaxRange =>
        maxRange;

    public float ScanRate =>
        scanRate;


    // ------------------------------------------------------------
    // D3: CPU-ACCESSIBLE SENSOR FRAME OUTPUT
    // ------------------------------------------------------------

    public Vector3[] SensorFramePoints =>
        sensorFramePoints;

    public float[] MeasuredRanges =>
        measuredRanges;


    // ------------------------------------------------------------
    // START
    // ------------------------------------------------------------

    private IEnumerator Start()
    {
        yield return null;


        // --------------------------------------------------------
        // Validate compute shader
        // --------------------------------------------------------

        if (lidarCompute == null)
        {
            UnityEngine.Debug.LogError(
                "GPULiDAR: No Compute Shader assigned."
            );

            yield break;
        }


        // --------------------------------------------------------
        // Find compute kernel
        // --------------------------------------------------------

        kernel =
            lidarCompute.FindKernel(
                "CSMain"
            );


        // --------------------------------------------------------
        // Find scene geometry component
        // --------------------------------------------------------

        sceneGeometry =
            GetComponent<GPULiDARSceneGeometry>();


        if (sceneGeometry == null)
        {
            UnityEngine.Debug.LogError(
                "GPULiDAR: " +
                "GPULiDARSceneGeometry component not found."
            );

            yield break;
        }


        // --------------------------------------------------------
        // Wait for scene geometry
        // --------------------------------------------------------

        while (
            sceneGeometry.TriangleBuffer == null
        )
        {
            yield return null;
        }


        UnityEngine.Debug.Log(
            "GPULiDAR: Connected to GPU scene geometry."
        );

        UnityEngine.Debug.Log(
            "GPULiDAR: Scene triangles = " +
            sceneGeometry.TriangleCount
        );


        // --------------------------------------------------------
        // Calculate total LiDAR measurements
        // --------------------------------------------------------

        int totalPoints =
            horizontalResolution *
            verticalChannels;


        // --------------------------------------------------------
        // Create GPU output buffer
        // --------------------------------------------------------

        pointBuffer =
            new ComputeBuffer(
                totalPoints,
                sizeof(float) * 3,
                ComputeBufferType.Structured
            );


        // --------------------------------------------------------
        // Send LiDAR configuration to GPU
        // --------------------------------------------------------

        lidarCompute.SetInt(
            "horizontalResolution",
            horizontalResolution
        );

        lidarCompute.SetInt(
            "verticalChannels",
            verticalChannels
        );

        lidarCompute.SetFloat(
            "minElevationAngle",
            minElevationAngle
        );

        lidarCompute.SetFloat(
            "maxElevationAngle",
            maxElevationAngle
        );

        lidarCompute.SetFloat(
            "horizontalFOV",
            horizontalFOV
        );

        lidarCompute.SetFloat(
            "minRange",
            minRange
        );

        lidarCompute.SetFloat(
            "maxRange",
            maxRange
        );


        // --------------------------------------------------------
        // Connect GPU scene triangle buffer
        // --------------------------------------------------------

        sceneGeometry.SetShaderData(
            lidarCompute,
            kernel
        );


        // --------------------------------------------------------
        // Connect GPU output buffer
        // --------------------------------------------------------

        lidarCompute.SetBuffer(
            kernel,
            "Result",
            pointBuffer
        );


        // --------------------------------------------------------
        // Allocate CPU arrays
        // --------------------------------------------------------

        gpuMeasuredPoints =
            new Vector3[totalPoints];

        sensorFramePoints =
            new Vector3[totalPoints];

        worldPoints =
            new Vector3[totalPoints];

        measuredRanges =
            new float[totalPoints];


        // --------------------------------------------------------
        // Print performance configuration
        // --------------------------------------------------------

        UnityEngine.Debug.Log(
            "===== LiDAR PERFORMANCE TEST ====="
        );

        UnityEngine.Debug.Log(
            "GPU: " +
            SystemInfo.graphicsDeviceName
        );

        UnityEngine.Debug.Log(
            "Graphics API: " +
            SystemInfo.graphicsDeviceType
        );

        UnityEngine.Debug.Log(
            "Scene triangles: " +
            sceneGeometry.TriangleCount
        );

        UnityEngine.Debug.Log(
            "Rays per scan: " +
            totalPoints
        );

        UnityEngine.Debug.Log(
            "Performance samples: " +
            performanceSampleCount
        );

        UnityEngine.Debug.Log(
            "=================================="
        );


        // --------------------------------------------------------
        // Initial GPU scan
        // --------------------------------------------------------

        PerformGPUScan();


        // --------------------------------------------------------
        // Create point cloud visualization
        // --------------------------------------------------------

        GameObject cloudObject =
            new GameObject(
                "LiDAR_PointCloud"
            );

        cloudObject.transform.SetParent(
            transform
        );

        cloudObject.transform.localPosition =
            Vector3.zero;

        cloudObject.transform.localRotation =
            Quaternion.identity;


        pointCloudRenderer =
            cloudObject.AddComponent<LiDARPointCloud>();


        pointCloudRenderer.SetPoints(
            worldPoints,
            measuredRanges
        );


        // --------------------------------------------------------
        // Initialization logs
        // --------------------------------------------------------

        UnityEngine.Debug.Log(
            "GPULiDAR: " +
            "GPU triangle-intersection LiDAR initialized."
        );

        UnityEngine.Debug.Log(
            "Scan configuration: " +
            verticalChannels +
            " channels × " +
            horizontalResolution +
            " azimuth samples"
        );

        UnityEngine.Debug.Log(
            "Total rays per scan: " +
            totalPoints
        );

        UnityEngine.Debug.Log(
            "D3 output: " +
            totalPoints +
            " sensor-frame points available from C#."
        );


        // --------------------------------------------------------
        // Start continuous scanning
        // --------------------------------------------------------

        scanCoroutine =
            StartCoroutine(
                ScanLoop()
            );
    }


    // ------------------------------------------------------------
    // PERFORM GPU SCAN
    // ------------------------------------------------------------

    private void PerformGPUScan()
    {
        int totalPoints =
            horizontalResolution *
            verticalChannels;


        // --------------------------------------------------------
        // Update sensor transform on GPU
        // --------------------------------------------------------

        lidarCompute.SetVector(
            "sensorPosition",
            transform.position
        );

        lidarCompute.SetVector(
            "sensorRight",
            transform.right
        );

        lidarCompute.SetVector(
            "sensorUp",
            transform.up
        );

        lidarCompute.SetVector(
            "sensorForward",
            transform.forward
        );


        // --------------------------------------------------------
        // Calculate GPU thread groups
        // --------------------------------------------------------

        int threadGroups =
            Mathf.CeilToInt(
                totalPoints / 64f
            );


        // --------------------------------------------------------
        // Start performance timer
        // --------------------------------------------------------

        if (
            enablePerformanceMeasurement &&
            !performanceCompleted
        )
        {
            if (!performanceWindowStarted)
            {
                accumulatedScanMilliseconds =
                    0.0;

                accumulatedFrameTime =
                    0f;

                accumulatedFrames =
                    0;

                performanceSamples =
                    0;

                performanceWindowStarted =
                    true;
            }

            scanStopwatch.Restart();
        }


        // --------------------------------------------------------
        // GPU DISPATCH
        // --------------------------------------------------------

        lidarCompute.Dispatch(
            kernel,
            threadGroups,
            1,
            1
        );


        // --------------------------------------------------------
        // GPU → CPU transfer
        // --------------------------------------------------------

        pointBuffer.GetData(
            gpuMeasuredPoints
        );


        // --------------------------------------------------------
        // Stop performance timer
        // --------------------------------------------------------

        if (
            enablePerformanceMeasurement &&
            !performanceCompleted
        )
        {
            scanStopwatch.Stop();

            double scanMilliseconds =
                scanStopwatch.Elapsed.TotalMilliseconds;

            accumulatedScanMilliseconds +=
                scanMilliseconds;

            performanceSamples++;


            if (
                performanceSamples >=
                performanceSampleCount
            )
            {
                ReportPerformance(
                    totalPoints
                );
            }
        }


        // --------------------------------------------------------
        // Process returned points
        // --------------------------------------------------------

        int validPoints = 0;

        float closestRange =
            float.MaxValue;

        float furthestRange =
            0f;


        for (
            int i = 0;
            i < totalPoints;
            i++
        )
        {
            Vector3 localPoint =
                gpuMeasuredPoints[i];


            float range =
                localPoint.magnitude;


            if (
                range >= minRange &&
                range <= maxRange &&
                range > 0.0001f
            )
            {
                sensorFramePoints[i] =
                    localPoint;

                measuredRanges[i] =
                    range;

                worldPoints[i] =
                    transform.TransformPoint(
                        localPoint
                    );

                validPoints++;


                if (range < closestRange)
                {
                    closestRange =
                        range;
                }


                if (range > furthestRange)
                {
                    furthestRange =
                        range;
                }
            }
            else
            {
                sensorFramePoints[i] =
                    Vector3.zero;

                worldPoints[i] =
                    Vector3.zero;

                measuredRanges[i] =
                    0f;
            }
        }


        // --------------------------------------------------------
        // Console summary
        // --------------------------------------------------------

        UnityEngine.Debug.Log(
            "GPU LiDAR scan complete. " +
            "Valid points: " +
            validPoints +
            " / " +
            totalPoints
        );


        if (validPoints > 0)
        {
            UnityEngine.Debug.Log(
                "LiDAR closest range: " +
                closestRange +
                " m"
            );

            UnityEngine.Debug.Log(
                "LiDAR furthest range: " +
                furthestRange +
                " m"
            );
        }


        // --------------------------------------------------------
        // CENTER-RAY VALIDATION
        // --------------------------------------------------------

        if (!centerVerificationDone)
        {
            centerVerificationDone = true;


            int centerHorizontalIndex =
                horizontalResolution / 2;

            int centerVerticalIndex =
                verticalChannels / 2;

            int centerIndex =
                centerVerticalIndex *
                horizontalResolution +
                centerHorizontalIndex;


            float gpuCenterRange =
                measuredRanges[centerIndex];

            Vector3 gpuCenterPoint =
                sensorFramePoints[centerIndex];


            UnityEngine.Debug.Log(
                "GPU center ray range: " +
                gpuCenterRange +
                " m"
            );

            UnityEngine.Debug.Log(
                "D3 center sensor-frame point: " +
                gpuCenterPoint
            );
        }
    }


    // ------------------------------------------------------------
    // PERFORMANCE REPORT
    // ------------------------------------------------------------

    private void ReportPerformance(
        int totalPoints
    )
    {
        if (performanceSamples <= 0)
            return;


        double averageMilliseconds =
            accumulatedScanMilliseconds /
            performanceSamples;


        double achievableScanRate =
            1000.0 /
            averageMilliseconds;


        float averageFPS =
            0f;


        if (
            accumulatedFrameTime > 0f &&
            accumulatedFrames > 0
        )
        {
            averageFPS =
                accumulatedFrames /
                accumulatedFrameTime;
        }


        UnityEngine.Debug.Log(
            "================================================"
        );

        UnityEngine.Debug.Log(
            "D6 RESULT | Rays: " +
            totalPoints +
            " | Scan: " +
            averageMilliseconds.ToString("F3") +
            " ms | Rate: " +
            achievableScanRate.ToString("F2") +
            " Hz | FPS: " +
            averageFPS.ToString("F1")
        );

        UnityEngine.Debug.Log(
            "GPU: " +
            SystemInfo.graphicsDeviceName +
            " | API: " +
            SystemInfo.graphicsDeviceType
        );

        UnityEngine.Debug.Log(
            "================================================"
        );


        // --------------------------------------------------------
        // IMPORTANT:
        // Stop collecting measurements after ONE result.
        // The LiDAR itself continues scanning normally.
        // --------------------------------------------------------

        performanceCompleted =
            true;

        performanceWindowStarted =
            false;

        performanceSamples =
            0;

        accumulatedScanMilliseconds =
            0.0;

        accumulatedFrameTime =
            0f;

        accumulatedFrames =
            0;
    }


    // ------------------------------------------------------------
    // CONTINUOUS SCAN LOOP
    // ------------------------------------------------------------

    private IEnumerator ScanLoop()
    {
        if (scanRate <= 0f)
        {
            UnityEngine.Debug.LogError(
                "GPULiDAR: " +
                "Scan Rate must be greater than 0."
            );

            yield break;
        }


        float scanInterval =
            1f / scanRate;


        while (true)
        {
            PerformGPUScan();


            if (pointCloudRenderer != null)
            {
                pointCloudRenderer.SetPoints(
                    worldPoints,
                    measuredRanges
                );
            }


            scansThisSecond++;

            scanRateTimer +=
                scanInterval;


            if (scanRateTimer >= 1f)
            {
                UnityEngine.Debug.Log(
                    "LiDAR actual scan rate: " +
                    scansThisSecond +
                    " scans/sec"
                );


                scansThisSecond =
                    0;

                scanRateTimer =
                    0f;
            }


            yield return new WaitForSeconds(
                scanInterval
            );
        }
    }


    // ------------------------------------------------------------
    // FRAME RATE MEASUREMENT
    // ------------------------------------------------------------

    private void Update()
    {
        if (
            !enablePerformanceMeasurement ||
            performanceCompleted ||
            !performanceWindowStarted
        )
        {
            return;
        }


        if (Time.unscaledDeltaTime <= 0f)
            return;


        accumulatedFrameTime +=
            Time.unscaledDeltaTime;

        accumulatedFrames++;
    }


    // ------------------------------------------------------------
    // CLEANUP
    // ------------------------------------------------------------

    private void OnDestroy()
    {
        if (scanCoroutine != null)
        {
            StopCoroutine(
                scanCoroutine
            );

            scanCoroutine = null;
        }


        if (pointBuffer != null)
        {
            pointBuffer.Release();

            pointBuffer = null;
        }
    }
}