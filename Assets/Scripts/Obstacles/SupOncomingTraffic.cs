using UnityEngine;
using UnityEngine.AI;

public class SupOncomingTraffic : MonoBehaviour
{
    private float speed = 5f;
    private float waterHeight;
    private Rigidbody body;
    private Camera mainCamera;

    private void Awake()
    {
        NavAgent navigation = GetComponent<NavAgent>();
        if (navigation != null) navigation.enabled = false;

        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = false;

        body = GetComponent<Rigidbody>();
        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
        }
        waterHeight = transform.position.y;
        mainCamera = Camera.main;
    }

    public void Configure(float movementSpeed)
    {
        speed = Mathf.Max(0.5f, movementSpeed);
    }

    private void FixedUpdate()
    {
        Vector3 position = body != null ? body.position : transform.position;
        position += Vector3.forward * speed * Time.fixedDeltaTime;
        position.y = waterHeight;

        if (body != null)
            body.MovePosition(position);
        else
            transform.position = position;
    }

    private void Update()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera != null && transform.position.z > mainCamera.transform.position.z + 40f)
            Destroy(gameObject);
    }
}
