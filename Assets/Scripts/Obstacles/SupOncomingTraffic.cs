using UnityEngine;
using UnityEngine.AI;

public class SupOncomingTraffic : MonoBehaviour
{
    private const float JetSkiWaterMargin = 2f;
    private const float JetSkiMaxOffset = 4f;
    private const float JetSkiMinPeriod = 5f;
    private const float JetSkiMaxPeriod = 7f;

    private float speed = 5f;
    private float waterHeight;
    private int playerDirectionSign = -1;
    private Transform player;
    private Rigidbody body;
    private Camera mainCamera;

    private bool maneuveringJetSki;
    private float maneuverCenterX;
    private float maneuverOffset;
    private float maneuverPhase;
    private float maneuverAngularSpeed;
    private float maneuverElapsed;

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

    public void Configure(float movementSpeed, int directionSign, Transform playerTransform,
        float waterCenterX = 0f, float waterWidth = 0f)
    {
        speed = Mathf.Max(0.5f, movementSpeed);
        playerDirectionSign = directionSign < 0 ? -1 : 1;
        if (playerTransform != null) player = playerTransform;

        string objectName = gameObject.name.ToLowerInvariant();
        maneuveringJetSki = (objectName.Contains("hidr") || objectName.Contains("jetski")) &&
            waterWidth > JetSkiWaterMargin * 2f;
        maneuverElapsed = 0f;
        maneuverOffset = 0f;
        if (!maneuveringJetSki) return;

        float minX = waterCenterX - waterWidth / 2f + JetSkiWaterMargin;
        float maxX = waterCenterX + waterWidth / 2f - JetSkiWaterMargin;
        float initialX = body != null ? body.position.x : transform.position.x;
        maneuverCenterX = Mathf.Clamp(initialX, minX, maxX);
        float availableOffset = Mathf.Max(0f,
            Mathf.Min(initialX - minX, maxX - initialX));
        maneuverOffset = Mathf.Min(JetSkiMaxOffset, availableOffset);
        maneuverPhase = Random.value < 0.5f ? 0f : Mathf.PI;
        maneuverAngularSpeed = Mathf.PI * 2f / Random.Range(JetSkiMinPeriod, JetSkiMaxPeriod);
    }

    private void FixedUpdate()
    {
        if (EndGame.HasEnded) return;
        float deltaTime = Time.fixedDeltaTime;
        float forwardSpeed = -playerDirectionSign * speed;
        Vector3 position = body != null ? body.position : transform.position;
        position += Vector3.forward * forwardSpeed * deltaTime;

        float lateralSpeed = 0f;
        if (maneuveringJetSki)
        {
            maneuverElapsed += deltaTime;
            float angle = maneuverPhase + maneuverElapsed * maneuverAngularSpeed;
            position.x = maneuverCenterX + maneuverOffset * Mathf.Sin(angle);
            lateralSpeed = maneuverOffset * maneuverAngularSpeed * Mathf.Cos(angle);
        }
        position.y = waterHeight;

        if (body != null)
        {
            body.MovePosition(position);
            if (maneuveringJetSki)
                body.MoveRotation(Quaternion.Euler(0f,
                    Mathf.Atan2(lateralSpeed, forwardSpeed) * Mathf.Rad2Deg, 0f));
        }
        else
        {
            transform.position = position;
            if (maneuveringJetSki)
                transform.rotation = Quaternion.Euler(0f,
                    Mathf.Atan2(lateralSpeed, forwardSpeed) * Mathf.Rad2Deg, 0f);
        }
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
