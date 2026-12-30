using System.Collections;
using UnityEngine;

public class SupBridgeSpectatorPlacement : MonoBehaviour
{
    private const string SpectatorRootName = "SUP Bridge Spectators";
    private static readonly Vector3 BankBridgePosition = new Vector3(-2.5f, 12.5f, -157.6f);
    private static readonly Vector3 ItalianBridgePosition = new Vector3(-2.5f, 12.5f, -350f);
    private static readonly string[] HeroNames = { "metarig6-11", "girl_supper", "racer 1" };

    private void Start()
    {
        StartCoroutine(PlaceSpectators());
    }

    private IEnumerator PlaceSpectators()
    {
        // Let the run session configure the existing player and both bridges first.
        yield return null;

        if (GameObject.Find(SpectatorRootName) != null) yield break;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("Bridge spectators were not created: the existing Player is missing.");
            yield break;
        }

        Transform[] sources = new Transform[HeroNames.Length];
        for (int i = 0; i < HeroNames.Length; i++)
            sources[i] = player.transform.Find(HeroNames[i]);

        GameObject root = new GameObject(SpectatorRootName);
        CreateBridgeGroup(root.transform, "A16 Bank Bridge", BankBridgePosition, 3.2f, 0, sources);
        CreateBridgeGroup(root.transform, "A17 Italian Bridge", ItalianBridgePosition, 3.983f, 1, sources);
    }

    private static void CreateBridgeGroup(Transform parent, string bridgeName, Vector3 bridgePosition,
        float centerDeckTop, int heroOffset, Transform[] sources)
    {
        if (GameObject.Find(bridgeName) == null)
        {
            Debug.LogWarning("Bridge spectators were not created for missing " + bridgeName + ".");
            return;
        }

        GameObject group = new GameObject(bridgeName + " Spectators");
        group.transform.SetParent(parent, false);

        for (int i = 0; i < 3; i++)
        {
            Transform source = sources[(i + heroOffset) % sources.Length];
            if (source == null) continue;

            float x = (i - 1) * 12f;
            float deckTop = centerDeckTop;
            if (bridgeName == "A17 Italian Bridge" && i != 1)
                deckTop = 3.791f;

            float z = i == 1 ? 1.55f : -1.55f;
            GameObject anchor = new GameObject("Spectator " + (i + 1));
            anchor.transform.SetParent(group.transform, false);
            anchor.transform.position = bridgePosition + new Vector3(x, deckTop, z);
            anchor.transform.rotation = Quaternion.Euler(0f, z < 0f ? 180f : 0f, 0f);

            GameObject visual = Instantiate(source.gameObject, anchor.transform, false);
            visual.name = HeroNames[(i + heroOffset) % HeroNames.Length] + " Spectator";
            visual.transform.localPosition = source.localPosition;
            // The anchor already faces the water; do not apply the source's 180° yaw twice.
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = source.localScale;
            visual.SetActive(true);

            RemoveGameplayComponents(visual);
            HidePaddles(visual);
            ConfigureIdle(visual, (i + heroOffset) / 3f);
        }
    }

    private static void RemoveGameplayComponents(GameObject visual)
    {
        MonoBehaviour[] behaviours = visual.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour == null) continue;
            behaviour.enabled = false;
            Destroy(behaviour);
        }

        Collider[] colliders = visual.GetComponentsInChildren<Collider>(true);
        foreach (Collider collider in colliders)
        {
            if (collider != null) Destroy(collider);
        }

        Rigidbody[] bodies = visual.GetComponentsInChildren<Rigidbody>(true);
        foreach (Rigidbody body in bodies)
        {
            if (body != null) Destroy(body);
        }

        AudioSource[] audioSources = visual.GetComponentsInChildren<AudioSource>(true);
        foreach (AudioSource source in audioSources)
        {
            if (source == null) continue;
            source.enabled = false;
            Destroy(source);
        }
    }

    private static void HidePaddles(GameObject visual)
    {
        Transform[] transforms = visual.GetComponentsInChildren<Transform>(true);
        foreach (Transform item in transforms)
        {
            string itemName = item.name.ToLowerInvariant();
            if (!itemName.Contains("veslo") && !itemName.Contains("paddle")) continue;
            Renderer[] renderers = item.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (renderer != null) renderer.enabled = false;
            }
        }
    }

    private static void ConfigureIdle(GameObject visual, float normalizedOffset)
    {
        Animator[] animators = visual.GetComponentsInChildren<Animator>(true);
        foreach (Animator animator in animators)
        {
            if (animator == null) continue;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            animator.speed = 0.5f;
            if (animator.runtimeAnimatorController == null) continue;

            animator.SetFloat("horizontalMove", 0f);
            animator.SetFloat("verticalMove", 0f);
            animator.SetBool("SwimForward", false);
            animator.SetBool("isMove", false);
            animator.Play("idle", 0, Mathf.Repeat(normalizedOffset, 1f));
        }
    }
}
