using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShipAndJetSkiGenerator : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private GameObject[] shipsAndJetSkis;
    [SerializeField] private float spawnInterval = 5.0f;
    [SerializeField] private float waterWidth = 30.0f;
    [SerializeField] private float waterLengthStart = 28.93f;
    [SerializeField] private float waterLengthEnd = -750.0f;
    [SerializeField] private float waterPosX = 0.0f;

    private const int HiddenSpawnAttempts = 24;
    private const float MinimumReactionSeconds = 3.5f;
    private const float MaximumPlayerSpeed = 30f;
    private const float TrafficSpeedIncrease = 1.5f;
    private readonly List<GameObject> spawnedShips = new List<GameObject>();

    private void Start()
    {
        ResetForNewRun();
    }

    public void ResetForNewRun()
    {
        StopAllCoroutines();
        for (int i = 0; i < spawnedShips.Count; i++)
        {
            if (spawnedShips[i] == null) continue;
            spawnedShips[i].SetActive(false);
            Destroy(spawnedShips[i]);
        }
        spawnedShips.Clear();
        ResolveScenePlayer();
        StartCoroutine(SpawnShipsAndJetSkis());
    }

    private void ResolveScenePlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) player = playerObject.transform;
    }

    private IEnumerator SpawnShipsAndJetSkis()
    {
        while (true)
        {
            GenerateRandomShipOrJetSki();
            float density = Mathf.Max(0.1f, SupRaceState.TrafficDensity);
            yield return new WaitForSeconds(Mathf.Max(1.5f, spawnInterval / density));
        }
    }

    private void GenerateRandomShipOrJetSki()
    {
        if (shipsAndJetSkis == null || shipsAndJetSkis.Length == 0) return;

        Camera mainCamera = Camera.main;
        if (mainCamera == null) return;

        int randomIndex = Random.Range(0, shipsAndJetSkis.Length);
        GameObject selectedObject = shipsAndJetSkis[randomIndex];
        if (selectedObject == null) return;

        float referenceZ = player != null ? player.position.z : waterLengthStart;
        int directionSign = SupRunSession.Instance != null
            ? SupRunState.DirectionSign(SupRunSession.Instance.Direction)
            : -1;
        float endZ = directionSign < 0
            ? Mathf.Min(waterLengthStart, waterLengthEnd)
            : Mathf.Max(waterLengthStart, waterLengthEnd);
        float remaining = (endZ - referenceZ) * directionSign;
        float movementSpeed = GetTrafficSpeed(selectedObject.name) *
            TrafficSpeedIncrease * SupRaceState.TrafficSpeedMultiplier;
        float nearDistance = Mathf.Max(70f,
            MinimumReactionSeconds * (MaximumPlayerSpeed + movementSpeed));
        if (remaining < nearDistance + 10f) return;

        float farDistance = Mathf.Min(220f, remaining - 10f);
        if (farDistance < nearDistance) return;
        float nearZ = referenceZ + directionSign * nearDistance;
        float farZ = referenceZ + directionSign * farDistance;
        Quaternion spawnRotation = Quaternion.Euler(0f, directionSign > 0 ? 180f : 0f, 0f);
        Vector3 initialPosition = new Vector3(waterPosX, transform.position.y,
            referenceZ + directionSign * farDistance);

        GameObject newShip = Instantiate(selectedObject, initialPosition, spawnRotation, transform);
        spawnedShips.Add(newShip);
        newShip.SetActive(false);
        Renderer[] renderers = newShip.GetComponentsInChildren<Renderer>(true);
        Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(mainCamera);
        bool hiddenPositionFound = false;
        Vector3 farthestSafePosition = initialPosition;
        float farthestSafeDistance = -1f;

        for (int attempt = 0; attempt < HiddenSpawnAttempts; attempt++)
        {
            Vector3 candidatePosition = new Vector3(
                Random.Range(waterPosX - waterWidth / 2f, waterPosX + waterWidth / 2f),
                transform.position.y,
                Random.Range(Mathf.Min(nearZ, farZ), Mathf.Max(nearZ, farZ)));
            newShip.transform.SetPositionAndRotation(candidatePosition, spawnRotation);

            if (!TryGetCombinedBounds(renderers, out Bounds bounds)) continue;
            float nearestZ = directionSign < 0
                ? bounds.center.z + bounds.extents.z
                : bounds.center.z - bounds.extents.z;
            float nearestDistance = (nearestZ - referenceZ) * directionSign;
            if (nearestDistance < MinimumReactionSeconds *
                (MaximumPlayerSpeed + movementSpeed)) continue;

            if (nearestDistance > farthestSafeDistance)
            {
                farthestSafeDistance = nearestDistance;
                farthestSafePosition = candidatePosition;
            }
            if (!IsHiddenFromCamera(mainCamera, frustumPlanes, bounds)) continue;

            hiddenPositionFound = true;
            break;
        }

        if (!hiddenPositionFound)
        {
            if (farthestSafeDistance < 0f)
            {
                Destroy(newShip);
                return;
            }

            // Open water can leave no hidden point. Use the farthest safe candidate
            // instead of silently removing all traffic from the run.
            newShip.transform.SetPositionAndRotation(farthestSafePosition, spawnRotation);
        }

        newShip.SetActive(true);
        SupOncomingTraffic traffic = newShip.GetComponent<SupOncomingTraffic>();
        if (traffic == null) traffic = newShip.AddComponent<SupOncomingTraffic>();
        traffic.Configure(movementSpeed, directionSign, player, waterPosX, waterWidth);
        ApplyShipColor(newShip);
        ConfigureAudio(newShip);
    }

    private static bool TryGetCombinedBounds(Renderer[] renderers, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;
        foreach (Renderer rend in renderers)
        {
            if (rend == null) continue;
            Bounds localBounds = rend.localBounds;
            Vector3 min = localBounds.center - localBounds.extents;
            Vector3 max = localBounds.center + localBounds.extents;
            Matrix4x4 localToWorld = rend.localToWorldMatrix;
            for (int x = 0; x <= 1; x++)
            {
                for (int y = 0; y <= 1; y++)
                {
                    for (int z = 0; z <= 1; z++)
                    {
                        Vector3 worldPoint = localToWorld.MultiplyPoint3x4(new Vector3(
                            x == 0 ? min.x : max.x,
                            y == 0 ? min.y : max.y,
                            z == 0 ? min.z : max.z));
                        Bounds pointBounds = new Bounds(worldPoint, Vector3.zero);
                        if (!found)
                        {
                            bounds = pointBounds;
                            found = true;
                        }
                        else bounds.Encapsulate(pointBounds);
                    }
                }
            }
        }
        return found;
    }

    private static bool IsHiddenFromCamera(Camera camera, Plane[] frustumPlanes, Bounds bounds)
    {
        if (!GeometryUtility.TestPlanesAABB(frustumPlanes, bounds)) return true;
        if (HasLineOfSight(camera, bounds.center)) return false;

        Vector3 extents = bounds.extents;
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    int nonZeroAxes = 0;
                    if (x != 0) nonZeroAxes++;
                    if (y != 0) nonZeroAxes++;
                    if (z != 0) nonZeroAxes++;
                    if (nonZeroAxes == 0) continue;

                    Vector3 sample = bounds.center + new Vector3(
                        extents.x * x, extents.y * y, extents.z * z);
                    if (HasLineOfSight(camera, sample)) return false;
                }
            }
        }
        return true;
    }

    private static bool HasLineOfSight(Camera camera, Vector3 target)
    {
        Vector3 delta = target - camera.transform.position;
        float distance = delta.magnitude;
        if (distance < 0.01f) return true;

        float rayDistance = Mathf.Max(0.01f, distance - 1f);
        bool occluded = Physics.Raycast(camera.transform.position, delta / distance,
            rayDistance, ~0, QueryTriggerInteraction.Ignore);
        return !occluded;
    }

    private static float GetTrafficSpeed(string objectName)
    {
        string value = objectName.ToLowerInvariant();
        if (value.Contains("teplohod")) return 5f;
        if (value.Contains("hidr") || value.Contains("jetski")) return 15f;
        if (value.Contains("motoboat")) return 9.5f;
        if (value.Contains("fisherboat")) return 6.5f;
        if (value.Contains("oldrowboat")) return 3.5f;
        return 7f;
    }

    private static void ConfigureAudio(GameObject ship)
    {
        AudioSource source = ship.GetComponent<AudioSource>();
        if (source == null) return;

        string objectName = ship.name.ToLowerInvariant();
        bool isJetSki = objectName.Contains("hidr") || objectName.Contains("jetski");
        if (source.clip == null)
        {
            string clipPath = isJetSki
                ? "Audio/Sounds/Boats/Hydrocycle-001"
                : (objectName.Contains("motoboat") || objectName.Contains("oldrowboat")
                    ? "Audio/Sounds/Boats/water-boat"
                    : "Audio/Sounds/Boats/boat-medium");
            source.clip = Resources.Load<AudioClip>(clipPath);
        }

        if (source.clip == null) return;
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 5f;
        source.maxDistance = 70f;
        source.dopplerLevel = 0f;
        source.volume = isJetSki ? 0.45f : 0.55f;
        if (!source.isPlaying) source.Play();
    }

    private static void ApplyShipColor(GameObject ship)
    {
        if (IsTeplohodType(ship))
        {
            ApplyTeplohodLivery(ship);
            return;
        }

        if (IsKazankaType(ship))
        {
            ApplyKazankaTopColor(ship);
            return;
        }

        Renderer[] renderers = ship.GetComponentsInChildren<Renderer>();
        foreach (Renderer rend in renderers)
        {
            string meshName = rend.gameObject.name.ToLowerInvariant();
            if (meshName.Contains("corpus") || meshName.Contains("yamaha 1"))
            {
                rend.material = new Material(rend.material);
                rend.material.color = GetRandomColor();
            }
        }
    }

    private static bool IsTeplohodType(GameObject obj)
    {
        return obj.name.ToLowerInvariant().Contains("teplohod");
    }

    private static readonly Color[] TeplohodHullColors =
    {
        new Color(0.045f, 0.25f, 0.47f, 1f),
        new Color(0.035f, 0.18f, 0.34f, 1f),
        new Color(0.07f, 0.31f, 0.52f, 1f),
        new Color(0.10f, 0.22f, 0.34f, 1f)
    };

    private static void ApplyTeplohodLivery(GameObject ship)
    {
        Color hullColor = TeplohodHullColors[Random.Range(0, TeplohodHullColors.Length)];
        Renderer[] renderers = ship.GetComponentsInChildren<Renderer>();
        foreach (Renderer rend in renderers)
        {
            Material[] materials = rend.materials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null) continue;
                if (TryGetTeplohodColor(material.name, hullColor, out Color color))
                {
                    material.color = color;
                    changed = true;
                }
            }
            if (changed) rend.materials = materials;
        }
    }

    private static bool TryGetTeplohodColor(string materialName, Color hullColor, out Color color)
    {
        string value = materialName.ToLowerInvariant();
        if (value.Contains("корпус_синий"))
        {
            color = hullColor;
            return true;
        }
        if (value.Contains("корпус_белая") || value.Contains("ограждение_белый") || value.Contains("_круг_белый"))
        {
            color = new Color(0.93f, 0.94f, 0.92f, 1f);
            return true;
        }
        if (value.Contains("стекло"))
        {
            color = new Color(0.025f, 0.07f, 0.11f, 1f);
            return true;
        }
        if (value.Contains("_круг_красный"))
        {
            color = new Color(0.95f, 0.32f, 0.06f, 1f);
            return true;
        }

        color = Color.clear;
        return false;
    }

    private static bool IsKazankaType(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        foreach (Renderer rend in renderers)
        {
            if (rend.material == null) continue;
            string matName = rend.material.name.ToLowerInvariant();
            string goName = rend.gameObject.name.ToLowerInvariant();
            if (matName.Contains("kazanka_top") || goName.Contains("kazanka")) return true;
        }
        return false;
    }

    private static void ApplyKazankaTopColor(GameObject ship)
    {
        Color uniformColor = GetRandomKazankaColor();
        Renderer[] renderers = ship.GetComponentsInChildren<Renderer>();
        foreach (Renderer rend in renderers)
        {
            string rendererName = rend.gameObject.name.ToLowerInvariant();
            string materialName = rend.material != null ? rend.material.name.ToLowerInvariant() : "";
            if (rendererName.Contains("kazanka") || materialName.Contains("kazanka_top"))
            {
                rend.material = new Material(rend.material);
                rend.material.color = uniformColor;
            }
        }
    }

    private static Color GetRandomKazankaColor()
    {
        return Random.ColorHSV(0f, 1f, 0.25f, 0.55f, 0.55f, 0.8f);
    }

    private static Color GetRandomColor()
    {
        return Random.ColorHSV(0f, 1f, 0.5f, 1f, 0.7f, 1f);
    }
}
