using UnityEngine;

// extra tuning for the archer and it adds to the enemy config
// create it from the asset create menu under config
[CreateAssetMenu(menuName = "Config/Archer Config", fileName = "ArcherConfig")]
public class ArcherConfig : EnemyConfig
{
    [Header("Shot")]
    [Tooltip("Seconds the laser follows the player.")]
    public float aimTime = 1.6f;
    [Tooltip("After the laser turns off it waits this long before the arrow fires in the locked direction. This is the dodge grace period.")]
    public float lockTime = 0.5f;
    [Tooltip("Seconds it stands still after shooting.")]
    public float shotRecoverTime = 0.4f;
    [Tooltip("Seconds before it can start aiming again.")]
    public float shotCooldown = 2f;

    [Header("Approach and Aim")]
    [Tooltip("Once it sees the player it runs in until it is this close and then starts aiming. If this is bigger than the vision range it starts aiming the moment it sees the player.")]
    public float aimRange = 14f;
    [Tooltip("Seconds it stands still drawing the bow before the laser comes on. Match this to the Aim Start clip in the animator.")]
    public float aimStartTime = 1f;
    
[Tooltip("Speed it walks toward the player while the laser is on.")]
    public float aimWalkSpeed = 1.5f;
    [Tooltip("It stops creeping closer once it is this near the player while aiming. Keep it bigger than the melee attack range.")]
    public float aimStopDistance = 6f;

    
[Header("Arrow")]
    public float arrowSpeed = 22f;
    public float arrowDamage = 15f;
    [Tooltip("Seconds before an arrow that hit nothing is removed.")]
    public float arrowLifetime = 4f;
    [Tooltip("Thickness of the arrow for hit detection.")]
    public float arrowRadius = 0.15f;

    [Header("Laser")]
    public float laserRange = 40f;
    public float laserWidth = 0.05f;
    public Color laserColor = Color.red;

    // the archer sees further and walks slower than the basic enemy
    public ArcherConfig()
    {
        walkSpeed = 2.5f;
        visionRange = 25f;
    }

    [Header("Laser Halo")]
    [Tooltip("Width of the soft glow line around the laser while it aims.")]
    public float laserHaloWidth = 0.35f;
    [Tooltip("How much of the core line's width the halo shrinks to just before the shot. Under 1 makes it thinner than the core so it reads as a warning.")]
    public float laserHaloEndWidthScale = 0.5f;
    [Tooltip("Seconds before the lock during which the halo shrinks down.")]
    public float laserHaloShrinkTime = 0.6f;
}
