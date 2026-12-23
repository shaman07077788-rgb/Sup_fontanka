using System.Collections;
using UnityEngine;

public class SinkBuoy : MonoBehaviour
{
    [SerializeField] private float sinkingSpeed = 2.0f;

    private bool isSinking;

    private void OnTriggerEnter(Collider other)
    {
        if (isSinking || !other.CompareTag("Player")) return;

        isSinking = true;

        Floater floater = GetComponent<Floater>();
        if (floater != null) floater.enabled = false;

        SinkAndFloat sinkAndFloat = GetComponent<SinkAndFloat>();
        if (sinkAndFloat != null) sinkAndFloat.enabled = false;

        StartCoroutine(Sink());
    }

    private IEnumerator Sink()
    {
        float travelled = 0f;
        while (travelled < 5f)
        {
            float step = Mathf.Min(sinkingSpeed * Time.deltaTime, 5f - travelled);
            transform.Translate(Vector3.down * step);
            travelled += step;
            yield return null;
        }

        Destroy(gameObject);
    }
}
