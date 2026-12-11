using UnityEngine;
using UnityEngine.AI;

// shared movement for every enemy that walks on the nav mesh
// the nav mesh agent does the path finding so it goes around walls by itself
[RequireComponent(typeof(NavMeshAgent))]
public abstract class GroundEnemy : EnemyAI
{
    protected NavMeshAgent agent;

    protected override void onAwake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = cfg.walkSpeed;
    }

    protected override void moveToward(Vector3 point, float speed)
    {
        if (!agent.enabled || !agent.isOnNavMesh)
        {
            return;
        }

        agent.isStopped = false;
        agent.speed = speed;
        agent.SetDestination(point);
    }

    protected override void stopMoving()
    {
        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    // the remaining distance isn't valid until the path has finished calculating
    // so wait for that or it would count waypoints as reached too early
    protected override bool hasReached(Vector3 point, float distance)
    {
        if (!agent.enabled || !agent.isOnNavMesh)
        {
            return false;
        }
        return !agent.pathPending && agent.remainingDistance <= distance;
    }

    // moves it by an exact amount and the nav mesh still stops it at edges and walls
    protected void moveDirectly(Vector3 offset)
    {
        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.Move(offset);
        }
    }

    // being dragged by the grapple so the agent has to switch off or it fights the pull
    protected override void onGrabbed()
    {
        agent.enabled = false;
    }

    // let go so put the agent back on the nav mesh wherever it ended up
    protected override void onReleased()
    {
        agent.enabled = true;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
        }
    }

    protected override void onDied()
    {
        agent.enabled = false;
    }
}
