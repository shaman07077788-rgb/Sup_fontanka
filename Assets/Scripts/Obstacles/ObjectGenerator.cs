using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectGenerator : MonoBehaviour
{
    public GameObject[] objectsToGenerate; // Массив объектов для генерации
    private readonly List<GameObject> generatedObjects = new List<GameObject>();

    // Цвет и награда каждого предмета связаны одним именем префаба.
    private readonly List<string> bottleObjects = new List<string>
    {
        "waterBottle 1", "cola_can", "BoosterBottle", "Plastic Water Bottle Full"
    };

    private const float bottleVisibleSize = 1.4f;
    private const float barrelVisibleSize = 1.6f;
    private const float mineVisibleSize = 1.8f;
    private const float GoldenCrateChance = 0.1f;
    private static readonly Color GoldenCrateColor = new Color(1f, 0.72f, 0.08f, 1f);

    // Список деревянных объектов
    private List<string> woodenObjects = new List<string>
    {
        "wodenCrate", "WoodBox", "WoodBox2", "WoodenBarrel"
    };

    void Start()
    {
        GenerateRandomObject();
    }

    public void ResetForNewRun()
    {
        for (int i = 0; i < generatedObjects.Count; i++)
        {
            if (generatedObjects[i] == null) continue;
            generatedObjects[i].SetActive(false);
            Destroy(generatedObjects[i]);
        }
        generatedObjects.Clear();
        GenerateRandomObject();
    }

    void GenerateRandomObject()
    {
        if (objectsToGenerate == null || objectsToGenerate.Length == 0) return;

        int randomIndex = Random.Range(0, objectsToGenerate.Length);
        GameObject selectedObject = objectsToGenerate[randomIndex];
        if (selectedObject == null) return;

        bool dangerous = IsDangerousObject(selectedObject.name);
        float density = dangerous ? SupRaceState.ObstacleDensity : 1f;
        if (dangerous && density < 1f && Random.value > density) return;

        int spawnCount = 1;
        if (dangerous && density > 1f && Random.value < density - 1f) spawnCount = 2;

        for (int i = 0; i < spawnCount; i++)
        {
            Vector3 position = transform.position;
            if (i > 0)
            {
                int directionSign = SupRunState.DirectionSign(SupRunState.SelectedDirection);
                position += Vector3.forward * directionSign * 4f;
            }

            GameObject newObject = Instantiate(selectedObject, position, transform.rotation, transform);
            generatedObjects.Add(newObject);
            NormalizeObstacleSize(newObject);
            if (!TryMakeGoldenCrate(newObject)) ApplyColorChange(newObject);
        }
    }

    private bool TryMakeGoldenCrate(GameObject obj)
    {
        string objName = obj.name.Replace("(Clone)", "").Trim();
        if (!woodenObjects.Contains(objName) || Random.value >= GoldenCrateChance) return false;

        Obstacle obstacle = obj.GetComponent<Obstacle>();
        if (obstacle != null)
        {
            obstacle.enabled = false;
            Destroy(obstacle);
        }

        obj.AddComponent<SupGoldenCrateReward>();
        obj.name = objName + " Golden";

        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer rend in renderers)
        {
            Material[] materials = rend.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null) materials[i].color = GoldenCrateColor;
            }
            rend.materials = materials;
        }
        return true;
    }

    private bool IsDangerousObject(string objectName)
    {
        string value = objectName.Replace("(Clone)", "").Trim();
        if (bottleObjects.Contains(value)) return false;
        string lower = value.ToLowerInvariant();
        return !lower.Contains("money") && !lower.Contains("fish");
    }

    void ApplyColorChange(GameObject obj)
    {
        // Убираем "(Clone)" из имени
        string objName = obj.name.Replace("(Clone)", "").Trim();

        if (bottleObjects.Contains(objName))
        {
            ApplyBottleColor(obj);
        }
        else if (woodenObjects.Contains(objName))
        {
            ApplyWoodColor(obj);
        }
    }

    private void ApplyBottleColor(GameObject obj)
    {
        string objName = obj.name.Replace("(Clone)", "").Trim();
        Color bodyColor;
        switch (objName)
        {
            case "waterBottle 1":
                bodyColor = new Color(0.12f, 0.62f, 1f); // Голубой: +20 SP
                break;
            case "cola_can":
                bodyColor = new Color(0.18f, 0.78f, 0.28f); // Зелёный: +35 SP
                break;
            case "BoosterBottle":
                bodyColor = new Color(1f, 0.82f, 0.1f); // Жёлтый: ×1,5 на 4 с
                break;
            case "Plastic Water Bottle Full":
                bodyColor = new Color(1f, 0.43f, 0.08f); // Оранжевый: ×2 на 5 с
                break;
            default:
                return;
        }

        Color capColor = bodyColor * 0.72f;
        capColor.a = 1f;
        ConfigureBottleReward(obj, objName);
        NormalizeBottleSize(obj);

        if (objName == "Plastic Water Bottle Full")
        {
            Transform bottle = obj.transform.Find("PlasticBottle");
            if (bottle != null)
            {
                Renderer rend = bottle.GetComponent<Renderer>();
                if (rend != null)
                {
                    foreach (Material mat in rend.materials)
                    {
                        if (mat.name.Contains("WaterBottle")) mat.color = bodyColor;
                    }
                }
            }

            Transform cap = obj.transform.Find("BottleCap");
            if (cap != null) SetRendererColor(cap.GetComponent<Renderer>(), capColor);
            return;
        }

        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        foreach (Renderer rend in renderers)
        {
            string meshName = rend.gameObject.name.ToLowerInvariant();
            if (objName == "cola_can" || meshName.Contains("bodybottle"))
                SetRendererColor(rend, bodyColor);
            else if (meshName.Contains("capbottle"))
                SetRendererColor(rend, capColor);
        }
    }

    private static void SetRendererColor(Renderer rend, Color color)
    {
        if (rend == null) return;
        foreach (Material mat in rend.materials) mat.color = color;
    }

    private static void ConfigureBottleReward(GameObject obj, string objName)
    {
        WaterBottle staminaReward = obj.GetComponent<WaterBottle>();
        if (staminaReward != null)
        {
            staminaReward.Configure(objName == "cola_can" ? 35f : 20f);
            return;
        }

        ColaCan colaReward = obj.GetComponent<ColaCan>();
        if (colaReward != null)
        {
            colaReward.Configure(objName == "cola_can" ? 35f : 20f);
            return;
        }

        SpeedBoostBottle speedReward = obj.GetComponent<SpeedBoostBottle>();
        if (speedReward == null) return;
        if (objName == "BoosterBottle") speedReward.Configure(1.5f, 4f);
        else if (objName == "Plastic Water Bottle Full") speedReward.Configure(2f, 5f);
    }

    private static void NormalizeBottleSize(GameObject obj)
    {
        NormalizeVisibleSize(obj, bottleVisibleSize, false);
    }

    private static void NormalizeObstacleSize(GameObject obj)
    {
        string objName = obj.name.Replace("(Clone)", "").Trim();
        float targetSize = 0f;
        if (objName == "Oil_barrel" || objName == "WoodenBarrel") targetSize = barrelVisibleSize;
        else if (objName == "SeaMine") targetSize = mineVisibleSize;
        if (targetSize > 0f) NormalizeVisibleSize(obj, targetSize, true);
    }

    private static void NormalizeVisibleSize(GameObject obj, float targetSize, bool shrinkOnly)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        Vector3 size = bounds.size;
        float largestDimension = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        if (largestDimension <= 0.0001f || (shrinkOnly && largestDimension <= targetSize)) return;

        obj.transform.localScale *= targetSize / largestDimension;
    }

    void ApplyWoodColor(GameObject obj)
    {
        // Генерируем случайный множитель яркости в диапазоне [0.7, 1.3]
        float brightness = Random.Range(0.7f, 1.3f);
        Color brightnessTint = new Color(brightness, brightness, brightness, 1f);

        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        foreach (Renderer rend in renderers)
        {
            // Создаем копию материала, чтобы не менять общий материал
            rend.material = new Material(rend.material);
            // Вместо полного изменения цвета, умножаем текущий цвет на brightnessTint.
            // Если исходный цвет материала белый (1,1,1), то результат — чистое затемнение или осветление.
            rend.material.color *= brightnessTint;
            Debug.Log($"[DEBUG] Wood renderer: {rend.gameObject.name}, brightness factor: {brightness}", rend.gameObject);
        }
    }
}
