using UnityEngine;

// the basic enemy follows its path and chases the player on sight and swings at them when close enough
// everything it does is in the shared enemy script so this only picks its config
// animator parameters are on the shared script and all optional
// attack plays the attack and helpless plays while it is dragged by a grapple and die and hurt do what they say
public class BasicEnemy : GroundEnemy
{
    [SerializeField] private EnemyConfig config;

    protected override EnemyConfig getConfig()
    {
        if (config == null)
        {
            Debug.LogError($"{name}: No EnemyConfig assigned. Using defaults.", this);
            config = ScriptableObject.CreateInstance<EnemyConfig>();
        }
        return config;
    }
}
