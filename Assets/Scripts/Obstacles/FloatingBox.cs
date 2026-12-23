using System.Collections;
using UnityEngine;

public class FloatingBox : MonoBehaviour
{
    [SerializeField] private float speed = 0.3f;
    [SerializeField] private float changeDirectionTime = 2.0f;
    [SerializeField] private float sinkingSpeed = 1.5f;

    private Vector3 direction;
    private bool isSinking;

    private void Start()
    {
        ChangeDirection();
        InvokeRepeating("ChangeDirection", changeDirectionTime, changeDirectionTime);
    }

    private void Update()
    {
        if (!isSinking)
            transform.Translate(direction * speed * Time.deltaTime);
    }

    private void ChangeDirection()
    {
        direction = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)).normalized;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isSinking || !other.CompareTag("Player")) return;

        isSinking = true;
        CancelInvoke();
        StartCoroutine(SinkAndDestroy());
    }

    private IEnumerator SinkAndDestroy()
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
