using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// LAB 10 - GOALS 1, 2 & 3
///
/// Read the plain-language comments above each section, then fill in the blanks 
/// marked "TODO" - those are the only lines you need to write yourself.
///
/// This is Lab 9's ChasePlayer, refactored: the Chase() method below is
/// word-for-word what you already wrote there. What's new is everything
/// around it. You need a Patrol state, and a vision cone deciding which state is
/// currently active.
///
/// What this script does when the game starts:
///   1. Starts in the Patrol state, cycling between waypoints.
///   2. Every frame, checks whether it can actually see the player -
///      close enough, within its field of view, and with nothing
///      blocking the line of sight (CanSeePlayer()).
///   3. If it can see the player, switches to Chase. If it can't (or no
///      longer can), switches back to Patrol.
///
/// Setup reminder: this goes on the same Chaser object from Lab 9,
/// alongside its NavMeshAgent. Drag Player into the Player field, and a
/// few empty GameObjects (placed around the scene) into the Waypoints
/// array.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class GuardAI : MonoBehaviour
{
    public enum AIState { Patrol, Chase }

    [Header("References")]
    [Tooltip("Drag the player character's Transform here.")]
    public Transform player;

    [Tooltip("Drag a few empty GameObjects here, placed around the scene as patrol points.")]
    public Transform[] waypoints;

    [Header("Vision Cone")]
    [Tooltip("How far this AI can see.")]
    public float visionRange = 10f;

    [Tooltip("The full width of the vision cone, in degrees.")]
    public float fieldOfView = 60f;

    private AIState state = AIState.Patrol;
    private NavMeshAgent agent;
    private int waypointIndex;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Update()
    {
        // ------------------------------------------------------------
        // TODO (one line):
        // Set state to AIState.Chase if CanSeePlayer() returns true,
        // otherwise AIState.Patrol. A ternary (the ?: pattern) does
        // exactly this in one line:
        //     state = condition ? valueIfTrue : valueIfFalse;
        //
        // Write your one line below this comment:

        state = CanSeePlayer() ? AIState.Chase : AIState.Patrol;

        // ------------------------------------------------------------

        if (state == AIState.Chase)
        {
            Chase();
        }
        else
        {
            Patrol();
        }
    }

    // This is the same as Lab 9 and doesn't need to change
    private void Chase()
    {
        agent.SetDestination(player.position);
    }

    // Cycles through waypoints, advancing once close enough to the
    // current one. You don't need to write anything in this method.
    private void Patrol()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Transform target = waypoints[waypointIndex];
        agent.SetDestination(target.position);

        if (agent.remainingDistance < 0.5f)
        {
            waypointIndex = (waypointIndex + 1) % waypoints.Length;
        }
    }

    // The vision cone: three checks, all of which must be true. The
    // distance check is done for you - the other two are below.
    private bool CanSeePlayer()
    {
        if (player == null) return false;

        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > visionRange) return false;

        Vector3 directionToPlayer = (player.position - transform.position).normalized;

        // ------------------------------------------------------------
        // TODO (two lines):
        // Calculate the angle between where this object is facing and
        // the direction to the player, then check whether that angle is
        // small enough to be inside the field of view.
        //
        // The method you want is:
        //     float angle = Vector3.Angle(a, b);
        //
        // The two vectors to compare are transform.forward and
        // directionToPlayer (declared just above).
        //
        // Then check: if that angle is greater than fieldOfView / 2f,
        // return false - the player is outside the cone.
        //
        // Write your two lines below this comment:

        float angle = Vector3.Angle(transform.forward, directionToPlayer);
        if (angle > fieldOfView / 2f) return false;

        // ------------------------------------------------------------

        // ------------------------------------------------------------
        // TODO (one if-statement):
        // Cast a ray from this object's position toward the player, out
        // to visionRange. If it hits something, and that something is
        // NOT the player, the view is blocked - return false.
        //
        // The method you want is:
        //     Physics.Raycast(origin, direction, out RaycastHit hit, maxDistance)
        //
        // After a successful raycast, hit.transform tells you what was
        // actually hit first - compare it to player.
        //
        // Write your check below this comment:

        if (Physics.Raycast(transform.position, directionToPlayer, out RaycastHit hit, visionRange) && hit.transform != player) return false;

        // ------------------------------------------------------------

        return true;
    }
}
