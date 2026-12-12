using UnityEngine;

// the archer follows its path and when it sees the player it runs in until it's in range and then aims
// a laser points at the player while it aims and it creeps closer while facing them and it can walk in any direction
// then the laser turns off and the direction is locked and after a short grace period the arrow fires that way
// so the player can dodge sideways once the laser goes off
// if the player gets right up close it drops the aim and swings instead
// animator parameters are optional so you can add clips later
public class ArcherEnemy : GroundEnemy
{
    [SerializeField] private ArcherConfig config;
    [Tooltip("Where the laser and arrow start such as the bow. Leave empty to use the eyes.")]
    [SerializeField] private Transform shotOrigin;
    [Tooltip("Leave empty and one is made for you.")]
    [SerializeField] private LineRenderer laser;
    [Tooltip("The soft glow line drawn around the laser. It shrinks just before the shot as a warning. Leave empty for no halo.")]
    [SerializeField] private LineRenderer laserHalo;
    [Tooltip("Raised at its position when it starts drawing the bow.")]
    [SerializeField] private PointNormalGameEvent drawEvent;
    [Tooltip("Raised at its position when the aim locks on.")]
    [SerializeField] private PointNormalGameEvent lockEvent;
    [Tooltip("Raised at its position when the arrow is fired.")]
    [SerializeField] private PointNormalGameEvent shootEvent;
    [Tooltip("Leave empty and a plain stick is made for you.")]
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private string aimingBool = "Aiming"; // true from the start of the aim until the arrow fires so the aim pose is held through the lock
    [SerializeField] private string shootTrigger = "Shoot"; // the moment the arrow fires
    [SerializeField] private string moveXParam = "MoveX"; // sideways speed while aiming and it works like the player's
    [SerializeField] private string moveYParam = "MoveY"; // forward speed while aiming and negative is backwards

    private enum ShotPhase { Draw, Aiming, Locked, Recover, Melee }
    private ShotPhase phase;
    private float phaseTimer;
    private float shotCooldownTimer;
    private Vector3 lockedDirection;

    protected override EnemyConfig getConfig()
    {
        if (config == null)
        {
            Debug.LogError($"{name}: No ArcherConfig assigned. Using defaults.", this);
            config = ScriptableObject.CreateInstance<ArcherConfig>();
        }
        return config;
    }

    protected override void onAwake()
    {
        base.onAwake();

        if (laser == null)
        {
            laser = createLaser();
        }

        if (laserHalo != null)
        {
            laserHalo.positionCount = 2;
            laserHalo.useWorldSpace = true;
        }
        setLaserVisible(false);
    }

    protected override void tickTimers(float dt)
    {
        shotCooldownTimer -= dt;
        updateAimMoveParams(dt);
    }

    // the shot waits as well as the melee swing
    protected override void delayAttacks(float seconds)
    {
        base.delayAttacks(seconds);
        shotCooldownTimer = Mathf.Max(shotCooldownTimer, seconds);
    }


    // feeds the four direction blend while it walks and aims
    // the agent's velocity is in world space so it's turned into the archer's own left and right and forward
    // dividing by the aim walk speed makes full speed in any direction a length of 1
    // every other time the values go back to 0 so the blend settles on the idle pose
    private void updateAimMoveParams(float dt)
    {
        float moveX = 0f;
        float moveY = 0f;

        if (state == State.Attack && phase == ShotPhase.Aiming && agent.enabled && agent.isOnNavMesh)
        {
            Vector3 local = transform.InverseTransformDirection(agent.velocity);
            float scale = Mathf.Max(config.aimWalkSpeed, 0.0001f);
            moveX = local.x / scale;
            moveY = local.z / scale;
        }

        setFloat(moveXParam, moveX, dt);
        setFloat(moveYParam, moveY, dt);
    }

    // chasing for an archer means running in until it's in range and then aiming
    // up close it swings instead and it never shoots from point blank with the swing ready
    protected override void updateChase()
    {
        if (seesPlayer)
        {
            float distance = distanceToPlayer();

            if (distance <= cfg.attackRange)
            {
                stopMoving();
                turnToward(player.position, cfg.turnSpeed);
                if (attackCooldownTimer <= 0f)
                {
                    phase = ShotPhase.Melee;
                    startMeleeAttack();
                }
                return;
            }

            // too far to aim so run in
            if (distance > config.aimRange)
            {
                moveToward(getTargetPoint(), cfg.chaseSpeed);
                return;
            }

            if (shotCooldownTimer <= 0f)
            {
                startAiming();
                return;
            }

            // in range but the last shot hasn't cooled down so face the player and wait
            stopMoving();
            turnToward(player.position, cfg.turnSpeed);
            return;
        }

        // lost sight so head for where the player was last seen and give up after a while
        moveToward(lastKnownPosition, cfg.chaseSpeed);
        if (timeSinceSeen >= cfg.loseSightTime)
        {
            returnToPatrol();
        }
    }

    private void startAiming()
    {
        setState(State.Attack);

        // it draws the bow first and the laser only comes on once the draw is done
        // the animator plays aim start for as long as aiming is true and then blends into the aim
        phase = ShotPhase.Draw;
        phaseTimer = config.aimStartTime;
        stopMoving();
        setBool(aimingBool, true);
        raiseSound(drawEvent);

        // it walks one way while facing another so the agent must not turn the body by itself
        agent.updateRotation = false;
    }

    protected override void updateAttack()
    {
        // the melee swing is the same as the basic enemy's
        if (phase == ShotPhase.Melee)
        {
            base.updateAttack();
            return;
        }

        float dt = Time.deltaTime;
        phaseTimer -= dt;
        Vector3 origin = getShotOrigin();

        // while drawing or aiming the shot can still be given up
        if (phase == ShotPhase.Draw || phase == ShotPhase.Aiming)
        {
            // the player ducked out of sight so give up the shot and go look for them
            if (!seesPlayer)
            {
                stopAiming();
                setState(State.Chase);
                return;
            }

            // the player got too close so drop the aim and swing
            if (distanceToPlayer() <= cfg.attackRange && attackCooldownTimer <= 0f)
            {
                stopAiming();
                stopMoving();
                phase = ShotPhase.Melee;
                startMeleeAttack();
                return;
            }
        }

        switch (phase)
        {
            case ShotPhase.Draw:
                // it can turn to face the player while it draws but it can't move until the draw is done
                stopMoving();
                turnToward(player.position, cfg.turnSpeed);
                if (phaseTimer <= 0f)
                {
                    phase = ShotPhase.Aiming;
                    phaseTimer = config.aimTime;
                    setLaserVisible(true);
                }
                break;

            case ShotPhase.Aiming:
            {
                // always face the player and creep closer until the stop distance
                turnToward(player.position, cfg.turnSpeed);
                if (distanceToPlayer() > config.aimStopDistance)
                {
                    moveToward(getTargetPoint(), config.aimWalkSpeed);
                }
                else
                {
                    stopMoving();
                }

                // the laser itself is drawn in late update once the animation has moved the bow hand
                Vector3 toPlayer = (getPlayerCenter() - origin).normalized;

                if (phaseTimer <= 0f)
                {
                    // lock the direction in and stand still and turn the laser off so the player knows it's about to fire
                    lockedDirection = toPlayer;
                    stopMoving();
                    stopLaser();
                    phase = ShotPhase.Locked;
                    raiseSound(lockEvent);
                    playGlint();
                    phaseTimer = config.lockTime;
                }
                break;
            }

            case ShotPhase.Locked:
                // once locked the shot is committed even if the player walks up close
                if (phaseTimer <= 0f)
                {
                    shoot(origin);
                    phase = ShotPhase.Recover;
                    phaseTimer = config.shotRecoverTime;
                    shotCooldownTimer = config.shotCooldown;
                }
                break;

            case ShotPhase.Recover:
                if (phaseTimer <= 0f)
                {
                    setState(State.Chase);
                }
                break;
        }
    }

    // the laser is drawn after the animator has moved the shot origin and after the player has moved
    // doing it in update would use last frame's bow hand so the start of the line lags and looks choppy
    // it would also leave the line on its old positions for the first frame it's switched on
    private void LateUpdate()
    {
        if (state == State.Attack && phase == ShotPhase.Aiming && laser.enabled)
        {
            Vector3 origin = getShotOrigin();
            updateLaser(origin, (getPlayerCenter() - origin).normalized);
            updateHaloWidth();
        }
    }

    // the halo starts at its full width and in the last stretch before the lock it shrinks to a fraction of the core's width
    // progress is how far through that stretch it is and it goes from nothing to all
    private void updateHaloWidth()
    {
        if (laserHalo == null)
        {
            return;
        }

        // the stretch can't be longer than the aim itself
        float stretch = Mathf.Max(Mathf.Min(config.laserHaloShrinkTime, config.aimTime), 0.0001f);

        // the phase timer counts down to the lock so the time left divided by the stretch is all at the start of the stretch and nothing at the lock
        // flipping that gives progress
        float progress = 1f - Mathf.Clamp01(phaseTimer / stretch);

        // the end width is a share of the core's width so it always ends up thinner than the core when the share is under one
        float endWidth = laser.widthMultiplier * config.laserHaloEndWidthScale;
        laserHalo.widthMultiplier = Mathf.Lerp(config.laserHaloWidth, endWidth, progress);
    }

    private void setLaserVisible(bool visible)
    {
        laser.enabled = visible;
        if (laserHalo != null)
        {
            laserHalo.enabled = visible;
        }
    }

    private void stopAiming()
    {
        setLaserVisible(false);
        setBool(aimingBool, false);
    }

    private Vector3 getShotOrigin()
    {
        if (shotOrigin != null)
        {
            return shotOrigin.position;
        }
        return transform.position + Vector3.up * cfg.eyeHeight;
    }

    // the laser stops at the first thing in the way so it shows where the shot would really go
    private void updateLaser(Vector3 origin, Vector3 direction)
    {
        Vector3 end = origin + direction * config.laserRange;

        // the origin is at the hand and the ray can cross the archer's own body so its own colliders are skipped
        // of everything else the closest hit is where the line stops
        int count = Physics.RaycastNonAlloc(origin, direction, laserHits, config.laserRange, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (laserHits[i].collider.transform.IsChildOf(transform))
            {
                continue;
            }

            if (laserHits[i].distance < nearest)
            {
                nearest = laserHits[i].distance;
                end = laserHits[i].point;
            }
        }

        laser.SetPosition(0, origin);
        laser.SetPosition(1, end);

        if (laserHalo != null)
        {
            laserHalo.SetPosition(0, origin);
            laserHalo.SetPosition(1, end);
        }
    }

    private void shoot(Vector3 origin)
    {
        // the shoot animation plays out of the aim and the aim ends as the arrow leaves
        setTrigger(shootTrigger);
        raiseSound(shootEvent);
        setBool(aimingBool, false);

        GameObject arrow;
        if (arrowPrefab != null)
        {
            arrow = Instantiate(arrowPrefab, origin, Quaternion.LookRotation(lockedDirection));
        }
        else
        {
            arrow = createFallbackArrow(origin);
        }

        EnemyProjectile projectile = arrow.GetComponent<EnemyProjectile>();
        if (projectile == null)
        {
            projectile = arrow.AddComponent<EnemyProjectile>();
        }
        projectile.launch(lockedDirection, config.arrowSpeed, config.arrowDamage, config.arrowLifetime, config.arrowRadius, playerHealth, transform);
    }

    // a thin stick shape for when no arrow prefab is assigned
    private GameObject createFallbackArrow(Vector3 origin)
    {
        GameObject arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arrow.name = "Arrow";
        arrow.transform.position = origin;
        arrow.transform.rotation = Quaternion.LookRotation(lockedDirection);
        arrow.transform.localScale = new Vector3(0.06f, 0.06f, 0.7f);

        // the projectile does its own hit checks so the primitive's collider would only get in the way
        Destroy(arrow.GetComponent<Collider>());
        return arrow;
    }

    private readonly RaycastHit[] laserHits = new RaycastHit[16];

    private LineRenderer createLaser()
    {
        GameObject holder = new GameObject("Laser");
        holder.transform.SetParent(transform, false);
        LineRenderer line = holder.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.widthMultiplier = config.laserWidth;
        line.startColor = config.laserColor;
        line.endColor = config.laserColor;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // any plain unlit shader will do for a flat colored line
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            line.material = new Material(shader);
        }
        return line;
    }

    protected override void onStateChanged(State from, State to)
    {
        // never leave the laser stuck on or the agent's own turning switched off if it gets interrupted like when it's grabbed
        if (from == State.Attack)
        {
            stopAiming();
            agent.updateRotation = true;
        }
    }


// the laser goes off at the lock but the aim pose carries on until the arrow fires
    private void stopLaser()
    {
        setLaserVisible(false);
    }
}
