using System.Collections;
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

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
        }
        StartCoroutine(SpawnShipsAndJetSkis());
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
        if (remaining < 85f) return;

        float farDistance = Mathf.Min(220f, remaining - 10f);
        float nearZ = referenceZ + directionSign * 70f;
        float farZ = referenceZ + directionSign * farDistance;

        Vector3 randomPosition = new Vector3(
            Random.Range(waterPosX - waterWidth / 2f, waterPosX + waterWidth / 2f),
            transform.position.y,
            Random.Range(Mathf.Min(nearZ, farZ), Mathf.Max(nearZ, farZ)));

        GameObject newShip = Instantiate(selectedObject, randomPosition, Quaternion.identity, transform);
        SupOncomingTraffic traffic = newShip.GetComponent<SupOncomingTraffic>();
        if (traffic == null) traffic = newShip.AddComponent<SupOncomingTraffic>();
        traffic.Configure(GetTrafficSpeed(selectedObject.name) *
            SupRaceState.TrafficSpeedMultiplier, directionSign, player);
        ApplyShipColor(newShip);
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
