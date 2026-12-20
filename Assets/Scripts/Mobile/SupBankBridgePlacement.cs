using System.Collections;
using UnityEngine;

public class SupBankBridgePlacement : MonoBehaviour
{
    [SerializeField] private string modelResourcePath = "A16/A16_BankBridge_Unity";
    [SerializeField] private string textureResourcePath = "A16/A16_BaseColor";
    [SerializeField] private Vector3 placement = new Vector3(-2.5f, 12.5f, -157.6f);

    private void Start()
    {
        StartCoroutine(PlaceBridge());
    }

    private IEnumerator PlaceBridge()
    {
        GameObject source = Resources.Load<GameObject>(modelResourcePath);
        if (source == null)
        {
            Debug.LogWarning("A16 bridge model is not imported yet: Assets/Resources/" + modelResourcePath + ".fbx");
            yield break;
        }

        GameObject root = new GameObject("A16 Bank Bridge");
        root.transform.position = placement;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        GameObject visual = Instantiate(source, root.transform);
        visual.name = "A16 Bank Bridge Visual";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;
        ApplyBridgeTexture(visual);

        AddBox(root, new Vector3(-20.6f, 1.6f, 0f), new Vector3(2.2f, 3.2f, 4.8f));
        AddBox(root, new Vector3(20.6f, 1.6f, 0f), new Vector3(2.2f, 3.2f, 4.8f));
        AddBox(root, new Vector3(0f, 3f, 0f), new Vector3(39.4f, 0.4f, 4.8f));

        yield return null;
        ClearGeneratedObstacles();
    }

    private void ApplyBridgeTexture(GameObject visual)
    {
        Texture2D texture = Resources.Load<Texture2D>(textureResourcePath);
        if (texture == null)
        {
            Debug.LogWarning("A16 color texture is missing: Assets/Resources/" + textureResourcePath + ".png");
            return;
        }

        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.materials;
            foreach (Material material in materials)
            {
                if (material == null) continue;
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            }
            renderer.materials = materials;
        }
    }

    private static void AddBox(GameObject root, Vector3 center, Vector3 size)
    {
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.center = center;
        collider.size = size;
    }

    private void ClearGeneratedObstacles()
    {
        Obstacle[] obstacles = FindObjectsOfType<Obstacle>();
        foreach (Obstacle obstacle in obstacles)
        {
            Vector3 position = obstacle.transform.position;
            bool insideBridgeZone = Mathf.Abs(position.z - placement.z) < 8f &&
                                    Mathf.Abs(position.x - placement.x) < 23f &&
                                    Mathf.Abs(position.y - placement.y) < 5f;
            if (insideBridgeZone)
                obstacle.gameObject.SetActive(false);
        }
    }
}
