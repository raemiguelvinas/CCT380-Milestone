using UnityEngine;

// extra tuning for the bird and it adds to the enemy config
// the bird flies so the walk speed is its patrol flying speed and the chase speed is its chase flying speed
// create it from the asset create menu under config
[CreateAssetMenu(menuName = "Config/Bird Config", fileName = "BirdConfig")]
public class BirdConfig : EnemyConfig
{
    [Header("Flying")]
    [Tooltip("Degrees per second it can turn while flying.")]
    public float flyTurnSpeed = 200f;
    [Tooltip("How far ahead it looks for walls to fly around.")]
    public float avoidDistance = 3f;
    [Tooltip("Thickness of the check for walls.")]
    public float avoidRadius = 0.4f;
    [Tooltip("Speed it drops at once it is dead.")]
    public float deathFallSpeed = 8f;

    [Header("Flap Speed")]
    [Tooltip("Animation speed while following the path.")]
    public float patrolAnimSpeed = 1f;
    [Tooltip("Animation speed while chasing and attacking.")]
    public float chaseAnimSpeed = 1.8f;
    [Tooltip("Animation speed while hovering still to look at a noise or when stunned.")]
    public float idleAnimSpeed = 0.6f;

    [Header("Attack Run")]
    [Tooltip("It starts its attack run once it is this close to the player in meters.")]
    public float attackStartDistance = 12f;
    [Tooltip("Seconds one loop de loop takes.")]
    public float loopDuration = 1.2f;
    [Tooltip("How fast it flies during a loop in meters per second. A faster loop is a bigger loop because it covers more ground in the same time.")]
    public float loopSpeed = 10f;
    [Tooltip("How fast it flies while gliding at the player in meters per second.")]
    public float glideSpeed = 14f;
    [Tooltip("The most seconds a glide can last before it gives up and loops again.")]
    public float glideMaxTime = 2.5f;
    [Tooltip("Degrees per second the glide can turn toward the player. Lower is easier to dodge.")]
    public float glideTurnSpeed = 60f;
    [Tooltip("The glide hits the player when it gets this close in meters.")]
    public float glideHitRadius = 1.2f;
    [Tooltip("Which frame of the flying animation is held during the glide. 0 is the first frame and 1 is the last. Scrub the clip to find a gliding pose.")]
    [Range(0f, 1f)] public float glidePoseTime = 0.3f;

    // the bird flies faster than ground enemies walk
    public BirdConfig()
    {
        walkSpeed = 4f;
        chaseSpeed = 7f;
        attackRange = 1.5f;
        attackHitReach = 2.2f;
        visionRange = 18f;
        fieldOfView = 120f;
    }
}
