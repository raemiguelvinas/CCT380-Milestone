using UnityEngine;
using UnityEngine.AI;

// lab 9 and it sends the agent after the player
// the navmesh does the path finding so it goes around walls and up ramps by itself
// speed and acceleration are tuned on the nav mesh agent component
[RequireComponent(typeof(NavMeshAgent))]
public class ChasePlayer : MonoBehaviour
{
    [Tooltip("Drag the player character's Transform here.")]
    public Transform player;

    private NavMeshAgent agent;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Update()
    {
        if (player == null)
        {
            return;
        }

        // the destination is updated every frame so it keeps following when the player moves
        agent.SetDestination(player.position);
    }
}
