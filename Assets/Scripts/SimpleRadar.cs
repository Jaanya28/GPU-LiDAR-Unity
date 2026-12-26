
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class SimpleRadar : MonoBehaviour
{
    [Header("Radar Settings")]
    public float detectionRange = 50f;

    [Range(1f, 180f)]
    public float fieldOfView = 60f;

    public float scanInterval = 0.2f;

    [Header("Radar Display")]
    public TMP_Text radarReadout;
    public int maxDisplayedObjects = 5;

    private float scanTimer;

    private class RadarDetection
    {
        public string objectName;
        public float distance;
        public float relativeSpeed;
    }

    void Update()
    {
        scanTimer += Time.deltaTime;

        if (scanTimer >= scanInterval)
        {
            scanTimer = 0f;
            ScanForObjects();
        }
    }

    void ScanForObjects()
    {
        Collider[] objects = Physics.OverlapSphere(
            transform.position,
            detectionRange
        );

        List<RadarDetection> detections =
            new List<RadarDetection>();

        Rigidbody ownRb = GetComponentInParent<Rigidbody>();

        Vector3 ownVelocity = Vector3.zero;

        if (ownRb != null)
        {
            ownVelocity = ownRb.linearVelocity;
        }

        foreach (Collider obj in objects)
        {
            // Ignore objects belonging to this vehicle
            if (obj.transform.root == transform.root)
                continue;

            Vector3 direction =
                obj.bounds.center - transform.position;

            float distance = direction.magnitude;

            // Ignore objects outside the radar field of view
            float angle = Vector3.Angle(
                transform.forward,
                direction
            );

            if (angle > fieldOfView / 2f)
                continue;

            // Objects without a Rigidbody are treated as stationary
            Rigidbody targetRb = obj.attachedRigidbody;

            Vector3 targetVelocity = Vector3.zero;

            if (targetRb != null)
            {
                targetVelocity = targetRb.linearVelocity;
            }

            // Calculate relative velocity along radar forward direction
            float relativeSpeed = Vector3.Dot(
                targetVelocity - ownVelocity,
                transform.forward
            );

            RadarDetection detection = new RadarDetection();

            detection.objectName = obj.name;
            detection.distance = distance;
            detection.relativeSpeed = relativeSpeed;

            detections.Add(detection);
        }

        // Display nearest detected objects first
        detections.Sort(
            (a, b) => a.distance.CompareTo(b.distance)
        );

        UpdateRadarDisplay(detections);
    }

    void UpdateRadarDisplay(List<RadarDetection> detections)
    {
        if (radarReadout == null)
            return;

        radarReadout.text = "";

        if (detections.Count == 0)
        {
            radarReadout.text = "No objects detected";
            return;
        }

        int displayCount = Mathf.Min(
            detections.Count,
            maxDisplayedObjects
        );

        for (int i = 0; i < displayCount; i++)
        {
            RadarDetection detection = detections[i];

            radarReadout.text +=
                detection.objectName + "\n" +
                "Distance: " +
                detection.distance.ToString("F2") + " m\n" +
                "Relative speed: " +
                detection.relativeSpeed.ToString("F2") + " m/s\n\n";
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );

        Vector3 left = Quaternion.Euler(
            0,
            -fieldOfView / 2f,
            0
        ) * transform.forward;

        Vector3 right = Quaternion.Euler(
            0,
            fieldOfView / 2f,
            0
        ) * transform.forward;

        Gizmos.DrawRay(
            transform.position,
            left * detectionRange
        );

        Gizmos.DrawRay(
            transform.position,
            right * detectionRange
        );
    }
}
