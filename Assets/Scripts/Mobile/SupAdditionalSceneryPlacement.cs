using System.Collections;
using UnityEngine;

public class SupAdditionalSceneryPlacement : MonoBehaviour
{
    private static readonly Vector3 ItalianBridgePosition = new Vector3(-2.5f, 12.5f, -350f);
    private static readonly Vector3 HistoricHousePosition = new Vector3(50.5f, 14.5f, -425f);

    private void Start()
    {
        StartCoroutine(PlaceScenery());
    }

    private IEnumerator PlaceScenery()
    {
        GameObject bridge = CreateTexturedModel(
            "A17/A17_ItalianBridge_Unity",
            "A17/A17_BaseColor",
            "A17 Italian Bridge",
            ItalianBridgePosition,
            Quaternion.identity,
            false);

        if (bridge != null)
            AddItalianBridgeColliders(bridge);

        CreateTexturedModel(
            "C1/C1_HistoricHouse_3x6_Unity",
            "C1/C1_HistoricHouse_3x6_BaseColor",
            "C1 Historic House Left Bank",
            HistoricHousePosition,
            Quaternion.Euler(0f, -90f, 0f),
            true);

        yield return null;
        ClearGeneratedObstaclesNearBridge();
    }

    private static GameObject CreateTexturedModel(string modelPath, string texturePath,
        string rootName, Vector3 position, Quaternion rotation, bool historicHouse)
    {
        GameObject source = Resources.Load<GameObject>(modelPath);
        if (source == null)
        {
            Debug.LogWarning("Scenery model is missing: Assets/Resources/" + modelPath + ".fbx");
            return null;
        }

        GameObject root = new GameObject(rootName);
        root.transform.position = position;
        root.transform.rotation = rotation;
        root.transform.localScale = Vector3.one;

        GameObject visual = Instantiate(source, root.transform);
        visual.name = rootName + " Visual";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;

        Texture2D texture = Resources.Load<Texture2D>(texturePath);
        if (texture == null)
            Debug.LogWarning("Scenery texture is missing: Assets/Resources/" + texturePath + ".png");
        else
            ApplyTexture(visual, texture, historicHouse);

        if (historicHouse)
        {
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 7.1f, 0f);
            collider.size = new Vector3(18.44f, 14.2f, 10.67f);
        }
        return root;
    }

    private static void ApplyTexture(GameObject visual, Texture2D texture, bool historicHouse)
    {
        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.materials;
            foreach (Material material in materials)
            {
                if (material == null) continue;

                if (historicHouse && material.name.Contains("Facade"))
                {
                    Color facadeColor;
                    if (ColorUtility.TryParseHtmlString("#E9C46A", out facadeColor))
                    {
                        if (material.HasProperty("_Color")) material.SetColor("_Color", facadeColor);
                        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", facadeColor);
                    }
                    continue;
                }

                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            }
            renderer.materials = materials;
        }
    }

    private static void AddItalianBridgeColliders(GameObject root)
    {
        AddRotatedBox(root, "Deck 00", new Vector3(-19.521f, 3.0746f, 0f), new Vector3(4.3315453f, 0.538f, 5.8f), 3.79655f);
        AddRotatedBox(root, "Deck 01", new Vector3(-15.19f, 3.33f, 0f), new Vector3(4.3457768f, 0.538f, 5.8f), 2.9545798f);
        AddRotatedBox(root, "Deck 02", new Vector3(-10.85f, 3.522f, 0f), new Vector3(4.3429483f, 0.538f, 5.8f), 2.1113306f);
        AddRotatedBox(root, "Deck 03", new Vector3(-6.51f, 3.65f, 0f), new Vector3(4.3410616f, 0.538f, 5.8f), 1.2671654f);
        AddRotatedBox(root, "Deck 04", new Vector3(-2.17f, 3.714f, 0f), new Vector3(4.340118f, 0.538f, 5.8f), 0.4224497f);
        AddRotatedBox(root, "Deck 05", new Vector3(2.17f, 3.714f, 0f), new Vector3(4.340118f, 0.538f, 5.8f), -0.4224497f);
        AddRotatedBox(root, "Deck 06", new Vector3(6.51f, 3.65f, 0f), new Vector3(4.3410616f, 0.538f, 5.8f), -1.2671654f);
        AddRotatedBox(root, "Deck 07", new Vector3(10.85f, 3.522f, 0f), new Vector3(4.3429483f, 0.538f, 5.8f), -2.1113306f);
        AddRotatedBox(root, "Deck 08", new Vector3(15.19f, 3.33f, 0f), new Vector3(4.3457768f, 0.538f, 5.8f), -2.9545798f);
        AddRotatedBox(root, "Deck 09", new Vector3(19.521f, 3.0746f, 0f), new Vector3(4.3315453f, 0.538f, 5.8f), -3.79655f);
        AddRotatedBox(root, "Right Abutment", new Vector3(20.785f, 1.25f, 0f), new Vector3(1.83f, 3.19f, 5.8f), 0f);
        AddRotatedBox(root, "Left Abutment", new Vector3(-20.785f, 1.25f, 0f), new Vector3(1.83f, 3.19f, 5.8f), 0f);
    }

    private static void AddRotatedBox(GameObject root, string name, Vector3 position,
        Vector3 size, float rotationZ)
    {
        GameObject collisionObject = new GameObject(name + " Collision");
        collisionObject.transform.SetParent(root.transform, false);
        collisionObject.transform.localPosition = position;
        collisionObject.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
        BoxCollider collider = collisionObject.AddComponent<BoxCollider>();
        collider.size = size;
    }

    private static void ClearGeneratedObstaclesNearBridge()
    {
        Obstacle[] obstacles = FindObjectsOfType<Obstacle>();
        foreach (Obstacle obstacle in obstacles)
        {
            Vector3 position = obstacle.transform.position;
            bool insideBridgeZone = Mathf.Abs(position.z - ItalianBridgePosition.z) < 9f &&
                                    Mathf.Abs(position.x - ItalianBridgePosition.x) < 23f &&
                                    Mathf.Abs(position.y - ItalianBridgePosition.y) < 5f;
            if (insideBridgeZone)
                obstacle.gameObject.SetActive(false);
        }
    }
}
