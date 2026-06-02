using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class UnitMovement : MonoBehaviour
{
    private NavMeshAgent agent;
    private Selectable selectable;

    [Header("이동 설정")]
    [SerializeField] private float spreadRadius = 1f;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        selectable = GetComponent<Selectable>();
    }

    public void MoveToPosition(Vector3 destination, Vector3 offset)
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(destination + offset);
        }
    }

    public bool IsMoving()
    {
        return agent != null && agent.remainingDistance > agent.stoppingDistance;
    }

    public void Stop()
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
        }
    }
}