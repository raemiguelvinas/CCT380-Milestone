using UnityEngine;

// same as the basic enemy but slower and instead of a melee swing it does a charge tackle
// when it can see you and is close enough it winds up for a moment and then runs straight at you
// the charge direction is locked at the end of the wind up so you can dodge sideways
// animator parameters are optional so you can add clips later
public class BruteEnemy : GroundEnemy
{
    [SerializeField] private BruteConfig config;
    [SerializeField] private string chargeStartTrigger = "ChargeStart"; // the wind up before the charge
    [SerializeField] private string chargingBool = "Charging"; // true during the charge itself
    [SerializeField] private string chargeImpactTrigger = "ChargeImpact"; // played when the charge connects with the player
    [Tooltip("Raised at its position when the wind up starts.")]
    [SerializeField] private PointNormalGameEvent windupEvent;
    [Tooltip("Raised at its position when the charge connects with the player.")]
    [SerializeField] private PointNormalGameEvent impactEvent;

    private enum ChargePhase { Windup, Charging, Recover }
    private ChargePhase phase;
    private float phaseTimer;
    private float chargeCooldownTimer;
    private Vector3 chargeDirection;

    protected override EnemyConfig getConfig()
    {
        if (config == null)
        {
            Debug.LogError($"{name}: No BruteConfig assigned. Using defaults.", this);
            config = ScriptableObject.CreateInstance<BruteConfig>();
        }
        return config;
    }

    // the charge is its attack so no melee swing
    protected override bool usesMelee()
    {
        return false;
    }

    protected override void tickTimers(float dt)
    {
        chargeCooldownTimer -= dt;
    }

    // the charge is its attack so it waits too
    protected override void delayAttacks(float seconds)
    {
        base.delayAttacks(seconds);
        chargeCooldownTimer = Mathf.Max(chargeCooldownTimer, seconds);
    }


    protected override void updateChase()
    {
        if (seesPlayer && chargeCooldownTimer <= 0f && distanceToPlayer() <= config.chargeTriggerRange)
        {
            startCharge();
            return;
        }
        base.updateChase();
    }

    private void startCharge()
    {
        setState(State.Attack);
        stopMoving();
        phase = ChargePhase.Windup;
        phaseTimer = config.chargeWindup;
        resetTrigger(chargeImpactTrigger);
        raiseSound(windupEvent);
        playGlint();
        setTrigger(chargeStartTrigger);
    }

    protected override void updateAttack()
    {
        float dt = Time.deltaTime;
        phaseTimer -= dt;

        switch (phase)
        {
            case ChargePhase.Windup:
                // keep facing the player during the wind up and then lock on
                turnToward(player.position, cfg.turnSpeed);
                if (phaseTimer <= 0f)
                {
                    // the direction to the player flattened so it charges along the ground and not into the sky
                    Vector3 toPlayer = player.position - transform.position;
                    toPlayer.y = 0f;
                    chargeDirection = toPlayer.normalized;
                    phase = ChargePhase.Charging;
                    phaseTimer = config.chargeDuration;
                    setBool(chargingBool, true);
                    setAttackTrail(true);
                }
                break;

            case ChargePhase.Charging:
                // speed times dt is how far to move this frame
                moveDirectly(chargeDirection * config.chargeSpeed * dt);
                turnToward(transform.position + chargeDirection, cfg.turnSpeed * 4f);

                bool hitPlayer = distanceToPlayer() <= config.chargeHitRadius;
                if (hitPlayer)
                {
                    damagePlayer(config.chargeDamage);

                    // the impact animation takes over from the charge loop
                    setTrigger(chargeImpactTrigger);
                    raiseSound(impactEvent);
                }

                // the charge ends when it hits the player or runs out of time
                if (hitPlayer || phaseTimer <= 0f)
                {
                    phase = ChargePhase.Recover;
                    phaseTimer = config.chargeRecoverTime;
                    setBool(chargingBool, false);
                    setAttackTrail(false);
                }
                break;

            case ChargePhase.Recover:
                if (phaseTimer <= 0f)
                {
                    chargeCooldownTimer = config.chargeCooldown;
                    setState(State.Chase);
                }
                break;
        }
    }

    protected override void onStateChanged(State from, State to)
    {
        // never leave the charging bool stuck on if it gets interrupted
        if (from == State.Attack)
        {
            setBool(chargingBool, false);
        }
    }
}
