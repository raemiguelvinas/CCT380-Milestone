using UnityEngine;

// shared tuning for every enemy type
// each type has its own config that adds to this one like the brute config and the archer config
// make one asset per enemy type so each can have its own numbers
// create it from the asset create menu under config
[CreateAssetMenu(menuName = "Config/Enemy Config", fileName = "EnemyConfig")]
public class EnemyConfig : ScriptableObject
{
    [Header("Movement")]
    [Tooltip("Speed while following the path.")]
    public float walkSpeed = 3f;
    [Tooltip("Speed while chasing.")]
    public float chaseSpeed = 4.5f;
    [Tooltip("Degrees per second when turning on the spot.")]
    public float turnSpeed = 240f;
    [Tooltip("Degrees per second it turns to face the player while the player's grapple drags it in. Fast so it is facing them almost at once.")]
    public float pullTurnSpeed = 900f;

    [Tooltip("How close to a waypoint counts as reaching it.")]
    public float waypointReachDistance = 0.6f;

    [Header("Vision")]
    public float visionRange = 12f;
    [Tooltip("The full width of the vision cone in degrees.")]
    public float fieldOfView = 90f;
    [Tooltip("Height of the eyes above the pivot.")]
    public float eyeHeight = 1.2f;

    [Header("Close Awareness")]
    [Tooltip("The player is noticed from any side, even from behind, when this close and in clear view. Keep it under the grapple kill distance or an unaware brute notices you before the boost can take it out. 0 turns it off.")]
    public float closeSenseRange = 1.5f;
    [Tooltip("Seconds an enemy can't attack after it first notices the player from the close range sense, so there is a short moment to react. It doesn't apply when the player was seen in the vision cone. 0 turns it off.")]
    public float closeSenseAttackDelay = 0.4f;

    [Tooltip("An enemy standing still with no path turns toward open space when a wall straight ahead is this close and blocks most of its view. It is measured along rays spread across the vision cone so a wall about half this far away blocks all of them. 0 turns it off.")]
    public float blockedViewDistance = 2f;
    [Tooltip("How much of the vision cone has to be blocked by the wall before it turns. 0.8 means four rays in five.")]
    [Range(0.1f, 1f)] public float blockedViewShare = 0.8f;

    [Header("Losing the Player")]
    [Tooltip("Seconds out of sight before it gives up and goes back to its path.")]
    public float loseSightTime = 4f;

    [Header("Distraction")]
    [Tooltip("A grapple landing on a surface that can't be grappled is noticed within this distance when the player is out of sight.")]
    public float hearRange = 30f;
    [Tooltip("Seconds it stands still and looks at the noise.")]
    public float distractTime = 2.5f;

    [Header("Melee Attack")]
    [Tooltip("How close it needs to be to start an attack.")]
    public float attackRange = 1.8f;
    [Tooltip("How far away the player can be when the hit lands. Bigger than the attack range so a small step back doesn't dodge it.")]
    public float attackHitReach = 2.4f;
    [Tooltip("Seconds between the attack starting and the hit landing. Match this to the swing in the animation.")]
    public float attackHitDelay = 0.3f;
    [Tooltip("Seconds the attack takes in total.")]
    public float attackDuration = 0.8f;
    [Tooltip("Seconds before it can attack again.")]
    public float attackCooldown = 1.2f;
    public float attackDamage = 10f;

    [Header("Death")]
    [Tooltip("Seconds the body stays before it is removed. Leave time for the death animation.")]
    public float corpseTime = 3f;
    [Tooltip("Seconds after death before the body starts fading out. Leave time for the death animation to play.")]
    public float deathFadeDelay = 0.8f;
    [Tooltip("Seconds the body takes to fade away. The body is only removed once the fade has finished so the corpse time is raised to cover the delay and fade if it is shorter.")]
    public float deathFadeTime = 1f;


    [Header("Animation")]
    [Tooltip("How smoothly the speed parameter changes. Higher is slower.")]
    public float speedDampTime = 0.1f;
}
