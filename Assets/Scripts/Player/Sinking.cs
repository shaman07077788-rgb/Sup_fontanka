using System.Collections;
using UnityEngine;

public class Sinking : MonoBehaviour
{
    [SerializeField] private GameObject player;
    [SerializeField] private float sinkingSpeed = 2.0f;
    [SerializeField] private float sinkDuration = 3.0f;

    public IEnumerator sinkCoroutine;
    private bool isSinking;

    public void PlayerSink()
    {
        if (isSinking) return;
        isSinking = true;
        if (player == null) player = gameObject;
        sinkCoroutine = Sink(player);
        StartCoroutine(sinkCoroutine);
    }

    private IEnumerator Sink(GameObject playerObject)
    {
        float elapsedTime = 0.0f;
        Vector3 originalPosition = playerObject.transform.position;
        while (elapsedTime < sinkDuration)
        {
            playerObject.transform.position = originalPosition - Vector3.up * sinkingSpeed * elapsedTime;
            elapsedTime += Time.deltaTime;
            yield return null;
        }
    }

    public void ResetForNewRun()
    {
        StopAllCoroutines();
        sinkCoroutine = null;
        isSinking = false;
    }
}
