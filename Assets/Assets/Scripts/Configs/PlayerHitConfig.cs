using UnityEngine;

// tuning for what happens to the player when an enemy hits them
// they get knocked back and a bit up and then they are stunned until they land and have lain there for the stun time
// create it from the asset create menu under config
[CreateAssetMenu(menuName = "Config/Player Hit Config", fileName = "PlayerHitConfig")]
public class PlayerHitConfig : ScriptableObject
{
    [Header("Knockback")]
    [Tooltip("How fast the hit throws you away from whatever hit you along the ground.")]
    public float knockbackSpeed = 8f;
    [Tooltip("How fast the hit throws you upward. Keep this above 0 or the stun falling animation is skipped because you never leave the ground.")]
    public float knockbackUpSpeed = 7f;
    [Tooltip("How quickly the knockback slides to a stop once you are on the ground. Bigger stops sooner.")]
    public float groundFriction = 25f;

    [Header("Stun")]
    [Tooltip("Seconds you stay stunned after touching down. This only counts down while you are on the ground, so time spent falling doesn't use it up. Match it to the get up animation.")]
    public float stunTime = 0.9f;
    [Tooltip("Seconds after you recover during which you can't be hit again, so enemies can't chain stun you.")]
    public float immunityTime = 1.2f;

    [Header("Facing")]
    [Tooltip("Turn to face whatever hit you at the moment of the hit.")]
    public bool faceAttacker = true;
    [Tooltip("Extra turn in degrees to fit the stun animations, the same idea as the grapple facing offset.")]
    public float facingYawOffset = 0f;
}
