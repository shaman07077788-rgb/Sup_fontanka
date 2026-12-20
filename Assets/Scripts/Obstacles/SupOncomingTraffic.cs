using UnityEngine;
using UnityEngine.AI;

public class SupOncomingTraffic : MonoBehaviour
{
    private float speed = 5f;
    private float waterHeight;
    private int playerDirectionSign = -1;
    private Transform player;
    private Rigidbody body;
    private Camera mainCamera;

    private void Awake()
    {
        NavAgent navigation = GetComponent<NavAgent>();
        if (navigation != null) navigation.enabled = false;

        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = false;

        ShipDestroyer oldDestroyer = GetComponent<ShipDestroyer>();
        if (oldDestroyer != null) oldDestroyer.enabled = false;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) player = playerObject.transform;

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
        Configure(movementSpeed, -1, player);
    }

    public void Configure(float movementSpeed, int directionSign, Transform playerTransform)
    {
        speed = Mathf.Max(0.5f, movementSpeed);
        playerDirectionSign = directionSign < 0 ? -1 : 1;
        if (playerTransform != null) player = playerTransform;
    }

    private void FixedUpdate()
    {
        if (EndGame.HasEnded) return;
        Vector3 position = body != null ? body.position : transform.position;
        position += Vector3.forward * -playerDirectionSign * speed * Time.fixedDeltaTime;
        position.y = waterHeight;

        if (body != null)
            body.MovePosition(position);
        else
            transform.position = position;
    }

    private void Update()
    {
        if (player != null)
        {
            float distanceAhead = (transform.position.z - player.position.z) * playerDirectionSign;
            if (distanceAhead < -40f) Destroy(gameObject);
            return;
        }

        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera != null &&
            (transform.position.z - mainCamera.transform.position.z) * playerDirectionSign < -40f)
            Destroy(gameObject);
    }
}
