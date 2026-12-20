using UnityEngine;
using UnityEngine.Events;

public class FinishLineTrigger : MonoBehaviour
{
    [SerializeField] private UnityEvent End;
    //[SerializeField] private GameObject ending;
    //private EndPanel _endPanel;

    private void Start()
    {
        
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (SupRunSession.Instance != null)
            {
                SupRunSession.Instance.RequestPlayerFinish(other);
                return;
            }

            EndGame.Success = true;
            End?.Invoke();
        }
    }
}
