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

    private void FixedUpdate()
    {
        if (EndGame.HasEnded ||
            (SupRunSession.Instance != null && SupRunSession.Instance.IsResolving)) return;

        // The original controller used positive yaw for positive horizontal input.
        float rotation = h * mobileTurnSpeed * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, rotation, 0f));

        bool sprinting = stamina != null && stamina.IsSprinting;
        float force = speed * (sprinting ? sprintForceMultiplier : 1f);
        rb.AddForce(direction * force * -v, ForceMode.Force);

        Vector3 planarVelocity = Vector3.ProjectOnPlane(rb.velocity, Vector3.up);
        float maxSpeed = sprinting ? maxSprintSpeed : maxForwardSpeed;
        if (planarVelocity.magnitude > maxSpeed)
        {
            Vector3 limited = planarVelocity.normalized * maxSpeed;
            rb.velocity = new Vector3(limited.x, rb.velocity.y, limited.z);
        }
    }
}
