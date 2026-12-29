using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PersRBController : MonoBehaviour
{
    [SerializeField] private float turnSpeed = 0.4f;
    [SerializeField] private float speed = 20f;
    [SerializeField] private float drag = 1f;
    [SerializeField] private float mobileTurnSpeed = 50f;
    [SerializeField] private float steeringResponse = 4f;
    [SerializeField] private float maxForwardSpeed = 8f;
    [SerializeField] private float maxSprintSpeed = 15f;
    [SerializeField] private float sprintForceMultiplier = 2.5f;

    private Transform supTransform;
    private Vector3 direction;
    private Rigidbody rb;
    private Stamina stamina;
    private bool isKeyDown;
    private float h;
    private float v;
    private float impactMovementMultiplier = 1f;
    private float impactEndTime;
    private float speedBoostMultiplier = 1f;
    private float speedBoostEndTime;

    public float Speed
    {
        get { return speed; }
        set { speed = value; }
    }

    public bool IsKeyDown
    {
        get { return isKeyDown; }
        set { isKeyDown = value; }
    }

    public float Steering
    {
        get { return h; }
    }

    public float ForwardInput
    {
        get { return v; }
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        supTransform = transform;
        stamina = GetComponent<Stamina>();
        rb.drag = drag;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Update()
    {
        h = Mathf.MoveTowards(h, SupControlState.Steering, steeringResponse * Time.deltaTime);
        v = SupControlState.AutoMove ? 1f : Input.GetAxis("Vertical");
        direction = supTransform.TransformDirection(Vector3.forward);
        isKeyDown = Mathf.Abs(v) > 0.01f || Mathf.Abs(h) > 0.01f;
    }

    public void ApplyObstacleImpact(float movementMultiplier, float duration, float pushSpeed, Vector3 sourcePosition)
    {
        float clampedMultiplier = Mathf.Clamp(movementMultiplier, 0.05f, 1f);
        if (duration > 0f && clampedMultiplier < 1f)
        {
            impactMovementMultiplier = Time.time < impactEndTime
                ? Mathf.Min(impactMovementMultiplier, clampedMultiplier)
                : clampedMultiplier;
            impactEndTime = Mathf.Max(impactEndTime, Time.time + duration);
        }

        if (pushSpeed <= 0f || rb == null) return;

        Vector3 pushDirection = Vector3.ProjectOnPlane(transform.position - sourcePosition, Vector3.up);
        if (pushDirection.sqrMagnitude < 0.001f)
            pushDirection = transform.forward;

        rb.AddForce(pushDirection.normalized * pushSpeed, ForceMode.VelocityChange);
    }

    public void ApplyRacerContact(Vector3 sourcePosition, float pushSpeed)
    {
        ApplyObstacleImpact(0.85f, 0.45f, pushSpeed, sourcePosition);
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        float clampedMultiplier = Mathf.Clamp(multiplier, 1f, 3f);
        if (duration <= 0f || clampedMultiplier <= 1f) return;

        speedBoostMultiplier = Time.time < speedBoostEndTime
            ? Mathf.Max(speedBoostMultiplier, clampedMultiplier)
            : clampedMultiplier;
        speedBoostEndTime = Mathf.Max(speedBoostEndTime, Time.time + duration);
    }

    public void ResetForNewRun()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (supTransform == null) supTransform = transform;
        if (stamina == null) stamina = GetComponent<Stamina>();
        h = 0f;
        v = 0f;
        direction = supTransform.forward;
        isKeyDown = false;
        impactMovementMultiplier = 1f;
        impactEndTime = 0f;
        speedBoostMultiplier = 1f;
        speedBoostEndTime = 0f;
        enabled = true;
    }

    private void FixedUpdate()
    {
        if (EndGame.HasEnded ||
            (SupRunSession.Instance != null && SupRunSession.Instance.IsResolving)) return;

        // The original controller used positive yaw for positive horizontal input.
        float rotation = h * mobileTurnSpeed * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, rotation, 0f));

        if (Time.time >= impactEndTime)
        {
            impactEndTime = 0f;
            impactMovementMultiplier = 1f;
        }
        if (Time.time >= speedBoostEndTime)
        {
            speedBoostEndTime = 0f;
            speedBoostMultiplier = 1f;
        }

        bool sprinting = stamina != null && stamina.IsSprinting;
        float movementMultiplier = impactMovementMultiplier * speedBoostMultiplier;
        float force = speed * (sprinting ? sprintForceMultiplier : 1f) * movementMultiplier;
        rb.AddForce(direction * force * -v, ForceMode.Force);

        Vector3 planarVelocity = Vector3.ProjectOnPlane(rb.velocity, Vector3.up);
        float maxSpeed = (sprinting ? maxSprintSpeed : maxForwardSpeed) * movementMultiplier;
        if (planarVelocity.magnitude > maxSpeed)
        {
            Vector3 limited = planarVelocity.normalized * maxSpeed;
            rb.velocity = new Vector3(limited.x, rb.velocity.y, limited.z);
        }
    }
}
