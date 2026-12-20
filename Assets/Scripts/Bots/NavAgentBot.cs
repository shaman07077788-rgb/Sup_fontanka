using UnityEngine;
using UnityEngine.AI;

public class NavAgentBot : MonoBehaviour
{
    private Transform finishPoint;
    private NavMeshAgent _agent;

    void Start()
    {
        GameObject finishObject = GameObject.FindGameObjectWithTag("FinishPoint");
        _agent = GetComponent<NavMeshAgent>();
        if (finishObject == null || _agent == null || !_agent.enabled || !_agent.isOnNavMesh)
            return;

        finishPoint = finishObject.transform;
        _agent.SetDestination(finishPoint.position);
        Debug.Log($"{gameObject.name} : Точка назначения = {finishPoint.position}");
    }
}
