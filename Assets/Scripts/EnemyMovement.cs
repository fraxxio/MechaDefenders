using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyMovement : MonoBehaviour
{
    NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        var goal = GameObject.FindGameObjectWithTag("Goal");
        if (goal != null) agent.SetDestination(goal.transform.position);
    }

    void Update()
    {
        // ponytail: despawn only for now; Phase 7 damages MainTower here
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f)
            Destroy(gameObject);
    }
}
