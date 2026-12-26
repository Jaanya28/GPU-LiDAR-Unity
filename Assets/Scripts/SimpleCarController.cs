
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SimpleCarController : MonoBehaviour
{
    [Header("Driving Settings")]
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float reverseSpeed = 5f;
    [SerializeField] private float maxSpeed = 12f;
    [SerializeField] private float steeringSpeed = 80f;
    [SerializeField] private float brakeStrength = 8f;
    [SerializeField] private float coastDrag = 1.5f;

    [Header("Steering Settings")]
    [SerializeField] private float minimumSteeringSpeed = 0.1f;
    [SerializeField] private float lateralGrip = 5f;

    [Header("Reset Settings")]
    [SerializeField] private Vector3 resetPosition =
        new Vector3(0f, 0.76f, -10f);

    private Rigidbody rb;

    private float throttleInput;
    private float steeringInput;
    private bool brakeInput;

    private Vector3 initialPosition;
    private Quaternion initialRotation;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        initialPosition = resetPosition;
        initialRotation = transform.rotation;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints |= RigidbodyConstraints.FreezeRotationX;
        rb.constraints |= RigidbodyConstraints.FreezeRotationZ;
    }

    private void Update()
    {
        // Keyboard input
        throttleInput = 0f;

        if (Input.GetKey(KeyCode.W))
            throttleInput = 1f;
        else if (Input.GetKey(KeyCode.S))
            throttleInput = -1f;

        steeringInput = 0f;

        if (Input.GetKey(KeyCode.A))
            steeringInput = -1f;
        else if (Input.GetKey(KeyCode.D))
            steeringInput = 1f;

        brakeInput = Input.GetKey(KeyCode.Space);

        if (Input.GetKeyDown(KeyCode.R))
            ResetCar();
    }

    private void FixedUpdate()
    {
        ApplyAcceleration();
        ApplyBraking();
        ApplySteering();
        ApplyLateralGrip();
        ApplyCoastDrag();
        LimitSpeed();
    }

    private void ApplyAcceleration()
    {
        Vector3 forward = transform.forward;
        float forwardSpeed = Vector3.Dot(rb.linearVelocity, forward);

        if (throttleInput > 0f && forwardSpeed < maxSpeed)
        {
            rb.AddForce(
                forward * acceleration * throttleInput,
                ForceMode.Acceleration
            );
        }
        else if (throttleInput < 0f && forwardSpeed > -reverseSpeed)
        {
            rb.AddForce(
                forward * acceleration * throttleInput,
                ForceMode.Acceleration
            );
        }
    }

    private void ApplyBraking()
    {
        if (!brakeInput)
            return;

        Vector3 horizontalVelocity =
            Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up);

        rb.AddForce(
            -horizontalVelocity * brakeStrength,
            ForceMode.Acceleration
        );
    }

    private void ApplySteering()
    {
        float speed = rb.linearVelocity.magnitude;

        if (speed < minimumSteeringSpeed)
            return;

        // Reduce steering at very low speed and preserve direction
        float direction = 1f;

        float forwardSpeed = Vector3.Dot(
            rb.linearVelocity,
            transform.forward
        );

        if (forwardSpeed < -0.1f)
            direction = -1f;

        float speedFactor = Mathf.Clamp01(speed / 2f);

        float turnAmount =
            steeringInput * steeringSpeed * speedFactor * direction
            * Time.fixedDeltaTime;

        Quaternion turnRotation = Quaternion.Euler(
            0f,
            turnAmount,
            0f
        );

        rb.MoveRotation(rb.rotation * turnRotation);
    }

    private void ApplyLateralGrip()
    {
        Vector3 lateralVelocity =
            Vector3.Project(rb.linearVelocity, transform.right);

        rb.AddForce(
            -lateralVelocity * lateralGrip,
            ForceMode.Acceleration
        );
    }

    private void ApplyCoastDrag()
    {
        if (Mathf.Abs(throttleInput) > 0.01f || brakeInput)
            return;

        Vector3 horizontalVelocity =
            Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up);

        rb.AddForce(
            -horizontalVelocity * coastDrag,
            ForceMode.Acceleration
        );
    }

    private void LimitSpeed()
    {
        Vector3 verticalVelocity =
            Vector3.Project(rb.linearVelocity, Vector3.up);

        Vector3 horizontalVelocity =
            Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up);

        float forwardSpeed = Vector3.Dot(
            horizontalVelocity,
            transform.forward
        );

        float allowedSpeed = forwardSpeed < 0f
            ? reverseSpeed
            : maxSpeed;

        if (horizontalVelocity.magnitude > allowedSpeed)
        {
            horizontalVelocity =
                horizontalVelocity.normalized * allowedSpeed;
        }

        rb.linearVelocity = horizontalVelocity + verticalVelocity;
    }

    public void ResetCar()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.position = initialPosition;
        rb.rotation = initialRotation;

        throttleInput = 0f;
        steeringInput = 0f;
        brakeInput = false;

        Debug.Log("Car reset successfully.");
    }
}
