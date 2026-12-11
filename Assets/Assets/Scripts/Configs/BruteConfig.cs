using UnityEngine;

// extra tuning for the brute and it adds to the enemy config
// create it from the asset create menu under config
[CreateAssetMenu(menuName = "Config/Brute Config", fileName = "BruteConfig")]
public class BruteConfig : EnemyConfig
{
    [Header("Charge")]
    [Tooltip("It starts a charge when it can see you and is this close.")]
    public float chargeTriggerRange = 7f;
    [Tooltip("Seconds it winds up before the charge. This is your dodge warning.")]
    public float chargeWindup = 0.7f;
    public float chargeSpeed = 14f;
    [Tooltip("Seconds the charge lasts if it doesn't hit anything.")]
    public float chargeDuration = 0.7f;
    [Tooltip("How close it needs to get to you for the tackle to land.")]
    public float chargeHitRadius = 1.4f;
    public float chargeDamage = 20f;
    [Tooltip("Seconds it is stuck recovering after a charge.")]
    public float chargeRecoverTime = 1.2f;
    [Tooltip("Seconds before it can charge again.")]
    public float chargeCooldown = 3f;

    // the brute walks slower than the basic enemy
    public BruteConfig()
    {
        walkSpeed = 1.8f;
        chaseSpeed = 2.6f;
    }
}
