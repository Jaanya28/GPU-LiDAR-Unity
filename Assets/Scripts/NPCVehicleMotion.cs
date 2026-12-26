
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NPCVehicleMotion : MonoBehaviour
{
    [Header("Movement Settings")]
    public float speed = 1.5f;
    public float travelDistance = 3f;

    private Rigidbody rb;
    private float startX;
    private int direction = 1;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        startX = rb.position.x;
        direction = 1;

        // Keep the NPC stable while moving horizontally.
        rb.useGravity = false;
        rb.isKinematic = false;
        rb.constraints =
            RigidbodyConstraints.FreezePositionY |
            RigidbodyConstraints.FreezePositionZ |
            RigidbodyConstraints.FreezeRotation;
    }

    void FixedUpdate()
    {
        float currentX = rb.position.x;

        // Reverse direction at either end of the travel range.
        if (currentX >= startX + travelDistance)
        {
            direction = -1;
        }
        else if (currentX <= startX - travelDistance)
        {
            direction = 1;
        }

        // Move along the X-axis while preserving other velocity components.
        rb.linearVelocity = new Vector3(
            direction * speed,
            0f,
            0f
        );
    }

    void OnDisable()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
        }
    }
}
