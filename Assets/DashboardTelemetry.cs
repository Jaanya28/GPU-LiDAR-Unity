
using UnityEngine;
using TMPro;

public class DashboardTelemetry : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody vehicleBody;
    [SerializeField] private GPULiDAR lidar;
    [SerializeField] private TMP_Text telemetryText;
    [SerializeField] private TMP_Text radarReadout;

    [Header("Refresh")]
    [SerializeField] private float refreshInterval = 0.2f;

    private float timer;

    private void Update()
    {
        timer += Time.deltaTime;

        if (timer < refreshInterval)
            return;

        timer = 0f;
        UpdateTelemetry();
    }

    private void UpdateTelemetry()
    {
        float speedKmh = 0f;

        if (vehicleBody != null)
            speedKmh = vehicleBody.linearVelocity.magnitude * 3.6f;

        int totalRays = 0;
        int validPoints = 0;
        float scanRate = 0f;

        if (lidar != null)
        {
            totalRays = lidar.VerticalChannels *
                        lidar.HorizontalResolution;

            scanRate = lidar.ScanRate;

            float[] ranges = lidar.MeasuredRanges;

            if (ranges != null)
            {
                foreach (float range in ranges)
                {
                    if (range > 0f)
                        validPoints++;
                }
            }
        }

        int radarCount = 0;

        if (radarReadout != null &&
            !string.IsNullOrEmpty(radarReadout.text) &&
            !radarReadout.text.Contains("Waiting"))
        {
            string source = radarReadout.text;
            int searchIndex = 0;

            while ((searchIndex = source.IndexOf(
                "Distance:", searchIndex)) != -1)
            {
                radarCount++;
                searchIndex += "Distance:".Length;
            }
        }

        if (telemetryText != null)
        {
            telemetryText.text =
                "SYSTEM TELEMETRY\n\n" +
                $"Vehicle Speed       {speedKmh:F1} km/h\n\n" +
                $"LiDAR Scan Rate      {scanRate:F1} Hz\n" +
                $"Total Rays           {totalRays:N0}\n" +
                $"Valid Points         {validPoints:N0}\n\n" +
                $"Radar Detections     {radarCount}";
        }
    }
}
