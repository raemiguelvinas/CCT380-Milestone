using UnityEngine;

// the bird flies along its path and when it sees the player it closes in and makes an attack run
// the run is a loop de loop and then a glide at the player and then another loop de loop
// after the run it attacks again if the player is still in view and goes back to its path if not
// it doesn't use the nav mesh so the height of the waypoints is the height it flies at
// it only has one flying animation so the flap speed is changed per state instead
// patrol flaps normally and chase flaps faster and hovering to look at a noise flaps slowly
// during the glide the animation is frozen on one chosen frame so the wings hold a gliding pose
public class BirdEnemy : EnemyAI
{
    private enum RunPhase { LoopIn, Glide, LoopOut }

    [SerializeField] private BirdConfig config;
    [SerializeField] private string flyStateName = "Fly"; // the animator state whose frame is held during the glide

    private readonly RaycastHit[] avoidHits = new RaycastHit[8];
    private RunPhase phase;
    private Vector3 loopForward; // the level direction the loop is flown along
    private float loopStartAngle; // how far the heading already points up or down when the loop begins
    private float loopAngle; // degrees flown so far on this loop
    private Vector3 glideDirection;
    private float glideTimer;

    protected override EnemyConfig getConfig()
    {
        if (config == null)
        {
            Debug.LogError($"{name}: No BirdConfig assigned. Using defaults.", this);
            config = ScriptableObject.CreateInstance<BirdConfig>();
        }
        return config;
    }

    protected override void onAwake()
    {
        setFlapSpeed(config.patrolAnimSpeed);
    }

    // the bird's attack is the loop and glide run so the plain melee swing is never used
    protected override bool usesMelee()
    {
        return false;
    }

    // the bird goes for the middle of the player and not their feet
    protected override Vector3 getTargetPoint()
    {
        return getPlayerCenter();
    }

    // flies in at the player until it is close enough and then starts an attack run
    // while the attack is cooling down it hovers and keeps facing the player
    protected override void updateChase()
    {
        if (!seesPlayer)
        {
            // heads for where the player was last seen and gives up after a while
            base.updateChase();
            return;
        }

        if (distanceToPlayer() > config.attackStartDistance)
        {
            moveToward(getTargetPoint(), cfg.chaseSpeed);
            return;
        }

        if (attackCooldownTimer <= 0f)
        {
            startAttackRun();
            return;
        }

        Vector3 toPlayer = getPlayerCenter() - transform.position;
        if (toPlayer.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(toPlayer);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, config.flyTurnSpeed * Time.deltaTime);
        }
    }

    private void startAttackRun()
    {
        setState(State.Attack);
        stopMoving();
        phase = RunPhase.LoopIn;

        // the loop carries on from the way it is already flying so there is no snap
        beginLoop(transform.forward);
    }

    protected override void updateAttack()
    {
        float dt = Time.deltaTime;
        switch (phase)
        {
            case RunPhase.LoopIn:
                if (flyLoop(dt))
                {
                    startGlide();
                }
                break;
            case RunPhase.Glide:
                if (flyGlide(dt))
                {
                    endGlide();
                    beginLoop(glideDirection);
                    phase = RunPhase.LoopOut;
                }
                break;
            case RunPhase.LoopOut:
                if (flyLoop(dt))
                {
                    // done so it goes back to chasing and that attacks again if it still sees the player or patrols again if it doesn't
                    attackCooldownTimer = cfg.attackCooldown;
                    setState(State.Chase);
                }
                break;
        }
    }

    // sets up a loop that carries on from the given heading
    private void beginLoop(Vector3 heading)
    {
        heading = heading.normalized;

        // the level direction the loop is flown along
        Vector3 level = new Vector3(heading.x, 0f, heading.z);
        if (level.sqrMagnitude < 0.0001f)
        {
            // heading straight up or down so use the way the body is facing
            level = new Vector3(transform.forward.x, 0f, transform.forward.z);
        }
        if (level.sqrMagnitude < 0.0001f)
        {
            level = Vector3.forward;
        }
        loopForward = level.normalized;

        // how far the heading already points up or down as an angle so the loop carries on smoothly from it
        // the sine of that angle is the height part of the heading so the arcsine gets the angle back
        loopStartAngle = Mathf.Asin(Mathf.Clamp(heading.y, -1f, 1f)) * Mathf.Rad2Deg;
        loopAngle = 0f;
    }

    // flies one frame of the loop and gives back true when the loop is over
    private bool flyLoop(float dt)
    {
        // a full circle is 360 degrees so this many degrees per second makes the loop last the loop duration
        float degreesPerSecond = 360f / Mathf.Max(config.loopDuration, 0.1f);
        loopAngle = Mathf.Min(loopAngle + degreesPerSecond * dt, 360f);

        // the heading swings from level up and over and round and cosine and sine of the angle say how much of level and how much of up to use
        float radians = (loopStartAngle + loopAngle) * Mathf.Deg2Rad;
        Vector3 heading = loopForward * Mathf.Cos(radians) + Vector3.up * Mathf.Sin(radians);

        // the body's up is a quarter circle ahead of the heading so its back always faces the middle of the loop
        Vector3 bodyUp = Vector3.up * Mathf.Cos(radians) - loopForward * Mathf.Sin(radians);
        transform.rotation = Quaternion.LookRotation(heading, bodyUp);

        // speed times dt is how far to fly this frame and a wall in the way ends the loop early
        float step = config.loopSpeed * dt;
        if (pathBlocked(heading, step + config.avoidRadius))
        {
            return true;
        }
        transform.position += heading * step;

        return loopAngle >= 360f;
    }

    private void startGlide()
    {
        phase = RunPhase.Glide;
        glideDirection = transform.forward;
        glideTimer = config.glideMaxTime;
        raiseSound(attackEvent);
        playGlint();
        setAttackTrail(true);
        holdGlidePose(true);
    }

    // flies one frame of the glide and gives back true when it is over
    // that is when it hits the player or runs out of time or runs into something
    private bool flyGlide(float dt)
    {
        glideTimer -= dt;

        // it keeps turning toward the player but only by a limited amount per second so a quick sidestep works
        // rotate towards works in radians so the degrees are converted first
        Vector3 toPlayer = (getPlayerCenter() - transform.position).normalized;
        glideDirection = Vector3.RotateTowards(glideDirection, toPlayer, config.glideTurnSpeed * Mathf.Deg2Rad * dt, 0f);
        transform.rotation = Quaternion.LookRotation(glideDirection, Vector3.up);

        float step = config.glideSpeed * dt;
        if (pathBlocked(glideDirection, step + config.avoidRadius))
        {
            return true;
        }
        transform.position += glideDirection * step;

        if (distanceToPlayer() <= config.glideHitRadius)
        {
            damagePlayer(cfg.attackDamage);
            return true;
        }

        return glideTimer <= 0f;
    }

    private void endGlide()
    {
        setAttackTrail(false);
        holdGlidePose(false);
    }

    // freezes the flying animation on one frame for the glide and lets it flap again afterwards
    private void holdGlidePose(bool hold)
    {
        if (animator == null)
        {
            return;
        }

        if (hold)
        {
            int hash = Animator.StringToHash(flyStateName);
            if (animator.HasState(0, hash))
            {
                // jump to the chosen frame of the clip and then stop the animation there
                animator.Play(hash, 0, config.glidePoseTime);
            }
            animator.speed = 0f;
        }
        else
        {
            setFlapSpeed(config.chaseAnimSpeed);
        }
    }

    protected override void moveToward(Vector3 point, float speed)
    {
        Vector3 toPoint = point - transform.position;
        float distance = toPoint.magnitude;
        if (distance < 0.01f)
        {
            return;
        }

        Vector3 direction = steerAroundWalls(toPoint / distance, distance);

        // turn smoothly to face the way it's flying
        Quaternion target = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, config.flyTurnSpeed * Time.deltaTime);

        // speed times dt is how far to fly this frame and the min stops it overshooting the point
        transform.position += direction * Mathf.Min(speed * Time.deltaTime, distance);
    }

    // it hovers where it is
    protected override void stopMoving()
    {
    }

    protected override bool hasReached(Vector3 point, float distance)
    {
        return Vector3.Distance(transform.position, point) <= distance;
    }

    // looks ahead for a wall and if there is one it slides along it instead of flying into it
    // only walls in front of the point it is flying to count so the floor behind the player can't push it around when it is right above them
    private Vector3 steerAroundWalls(Vector3 direction, float targetDistance)
    {
        float lookAhead = Mathf.Min(config.avoidDistance, targetDistance);
        int count = Physics.SphereCastNonAlloc(transform.position, config.avoidRadius, direction, avoidHits, lookAhead, ~0, QueryTriggerInteraction.Ignore);

        float nearest = float.MaxValue;
        Vector3 normal = Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            // the player and other enemies are not walls
            if (avoidHits[i].collider.transform.IsChildOf(player) || avoidHits[i].collider.GetComponentInParent<EnemyAI>() != null)
            {
                continue;
            }

            if (avoidHits[i].distance < nearest)
            {
                nearest = avoidHits[i].distance;
                normal = avoidHits[i].normal;
            }
        }

        if (nearest == float.MaxValue)
        {
            return direction;
        }

        // project on plane keeps only the part of the direction that runs along the wall
        Vector3 along = Vector3.ProjectOnPlane(direction, normal);
        if (along.sqrMagnitude < 0.0001f)
        {
            // flying straight at the wall so go up
            return Vector3.up;
        }
        return along.normalized;
    }

    // is something solid in the way for the next stretch of flying
    // the player and other enemies don't count
    private bool pathBlocked(Vector3 direction, float distance)
    {
        int count = Physics.SphereCastNonAlloc(transform.position, config.avoidRadius, direction, avoidHits, distance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = avoidHits[i].collider;
            if (hit.transform.IsChildOf(player) || hit.GetComponentInParent<EnemyAI>() != null)
            {
                continue;
            }
            return true;
        }
        return false;
    }

    protected override void onStateChanged(State from, State to)
    {
        switch (to)
        {
            case State.Patrol:
                setFlapSpeed(config.patrolAnimSpeed);
                break;
            case State.Chase:
            case State.Attack:
                setFlapSpeed(config.chaseAnimSpeed);
                break;
            case State.Distracted:
                setFlapSpeed(config.idleAnimSpeed);
                break;
            default:
                setFlapSpeed(1f);
                break;
        }
    }

    private void setFlapSpeed(float value)
    {
        if (animator != null)
        {
            animator.speed = value;
        }
    }

    // a dead bird falls until it reaches the ground
    protected override void updateDead(float dt)
    {
        if (Physics.Raycast(transform.position, Vector3.down, 0.3f, ~0, QueryTriggerInteraction.Ignore))
        {
            return;
        }
        transform.position += Vector3.down * config.deathFallSpeed * dt;
    }
}
