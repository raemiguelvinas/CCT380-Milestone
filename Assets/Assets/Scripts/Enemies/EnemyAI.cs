using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// shared brain for every enemy type
// it is a small state machine with patrol and chase and attack and distracted and helpless and dead
// the vision cone and the lose sight timer and the distraction from grapple noise all live here
// each enemy type is a small script on top of this that decides how it moves and how it attacks
// animations are all optional so a missing animator or parameter is just skipped and clips can be added later
// the numbers live in the enemy config assets and each type has its own config class
public abstract class EnemyAI : MonoBehaviour
{
    public enum State { Patrol, Chase, Attack, Distracted, Helpless, Dead }

    [Header("References")]
    [Tooltip("Leave empty to find the object tagged Player.")]
    [SerializeField] protected Transform player;
    [Tooltip("The path to follow. Drag empty objects in here in order.")]
    [SerializeField] protected Transform[] waypoints;
    [Tooltip("The child object the player's grapple attaches to when it targets this enemy. The rope and the pull and the boost all aim at it. Leave empty to use the middle of its body.")]
    [SerializeField] protected Transform grapplePoint;
    [Tooltip("Raised at its position when it notices the player. Hook a sound to it.")]
    [SerializeField] protected PointNormalGameEvent spottedEvent;
    [Tooltip("Raised at its position when a noise distracts it.")]
    [SerializeField] protected PointNormalGameEvent distractedEvent;
    [Tooltip("Raised at its position when it starts a melee swing.")]
    [SerializeField] protected PointNormalGameEvent attackEvent;
    [Tooltip("Raised at its position when it dies.")]
    [SerializeField] protected PointNormalGameEvent diedEvent;
    [Tooltip("A trail renderer that only draws while it attacks. Put it on the weapon or the body and drag it in here. Turn Emitting off on it.")]
    [SerializeField] protected TrailRenderer attackTrail;
    [Tooltip("A particle system played just before an attack as a warning glint.")]
    [SerializeField] protected ParticleSystem attackGlint;
    [Tooltip("A particle effect spawned on the body when it dies so extra particles play while it fades. It goes when the body does.")]
    [SerializeField] protected GameObject deathFadeEffect;
    [Tooltip("The player's health asset so attacks can hurt.")]
    [SerializeField] protected GameEventSO playerHealth;
    [Tooltip("Raised by the player when a grapple lands on a surface that can't be grappled so enemies out of sight can look at it.")]
    [SerializeField] protected Vector3GameEvent noiseEvent;
    [Tooltip("The shared icons config for the spotted and searching icons above its head.")]
    [SerializeField] protected AlertIconConfig alertIconConfig;


    [Header("Animation (all optional)")]
    [Tooltip("Leave empty to look for one on this object or a child.")]
    [SerializeField] protected Animator animator;
    [SerializeField] protected string speedParam = "Speed"; // float of how fast it is moving and use it for a stand and walk blend
    [SerializeField] protected string attackTrigger = "Attack";
    [SerializeField] protected string dieTrigger = "Die";
    [SerializeField] protected string helplessBool = "Helpless"; // true while it is being dragged by a grapple
    [SerializeField] protected string distractedBool = "Distracted"; // true while it stands looking at a noise


    [Header("Events")]
    [Tooltip("Raised when it dies so you can hook up sounds and effects.")]
    public UnityEvent onDeath;

    protected EnemyConfig cfg;
    protected State state = State.Patrol;
    protected bool seesPlayer;
    protected float timeSinceSeen;
    protected Vector3 lastKnownPosition;
    protected float attackCooldownTimer;

    private int waypointIndex;

    private float attackTimer;
    private float attackHitTimer;
    private bool attackHitPending;
    private float distractTimer;
    private Vector3 distractPoint;
    private Collider bodyCollider;
    private Collider playerCollider;
    private PlayerMovementInput playerController;
    private Vector3 lastPosition;
    private readonly HashSet<string> animatorParams = new HashSet<string>();
    private readonly RaycastHit[] sightHits = new RaycastHit[16];
    private bool turningToOpen; // turning toward open space after finding itself facing a wall
    private Vector3 openDirection;
    private float blockedCheckTimer;
    private bool sightWasCloseOnly; // the last sighting came from the close range sense and not from the vision cone

    private const int blockedViewRays = 5;
    private const float blockedCheckInterval = 0.25f;
    private static readonly float[] turnAngles = { 180f, 135f, -135f, 90f, -90f, 45f, -45f }; // straight behind comes first so a tie means turning around

    public bool IsDead
    {
        get
        {
            return state == State.Dead;
        }
    }

    // the alert icon reads these
    // alerted means it has spotted the player and is chasing or attacking them
    public bool IsAlerted
    {
        get
        {
            return state == State.Chase || state == State.Attack;
        }
    }

    public bool SeesPlayer
    {
        get
        {
            return seesPlayer;
        }
    }

    public float TimeSinceSeen
    {
        get
        {
            return timeSinceSeen;
        }
    }

    public float HeadHeight
    {
        get
        {
            return cfg.eyeHeight;
        }
    }

    public AlertIconConfig AlertIcons
    {
        get
        {
            return alertIconConfig;
        }
    }

    // where the grapple attaches and the rope follows this while the enemy is being dragged in
    // it is the grapple point child if one is assigned and the middle of its body if not
    public Vector3 GrapplePoint
    {
        get
        {
            if (grapplePoint != null)
            {
                return grapplePoint.position;
            }
            return getCenter();
        }
    }

    
// true while it hasn't spotted the player and that means walking its path or looking at a noise
    // the grapple uses this to decide if a brute can be taken out
    public bool IsUnaware
    {
        get
        {
            return state == State.Patrol || state == State.Distracted;
        }
    }

    // what each enemy type has to provide
    protected abstract EnemyConfig getConfig();
    protected abstract void moveToward(Vector3 point, float speed);
    protected abstract void stopMoving();
    protected abstract bool hasReached(Vector3 point, float distance);

    // what each enemy type can change and these do nothing or the basic thing by default
    protected virtual void onAwake()
    {
    }

    protected virtual void onStateChanged(State from, State to)
    {
    }

    protected virtual void onGrabbed()
    {
    }

    protected virtual void onReleased()
    {
    }

    protected virtual void onDied()
    {
    }

    protected virtual void updateDead(float dt)
    {
    }

    protected virtual void tickTimers(float dt)
    {
    }

    // holds off attacks for a moment and the types with their own attack timers add to this
    // the larger of the two waits is kept so a longer cooldown that is already running isn't cut short
    protected virtual void delayAttacks(float seconds)
    {
        attackCooldownTimer = Mathf.Max(attackCooldownTimer, seconds);
    }


    protected virtual bool usesMelee()
    {
        return true;
    }

    // the point the enemy goes toward when it chases and it's the player's feet by default
    protected virtual Vector3 getTargetPoint()
    {
        return player.position;
    }

    private void Awake()
    {
        cfg = getConfig();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        // remember which parameters exist once so a missing one is skipped without any warnings
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (var p in animator.parameters)
            {
                animatorParams.Add(p.name);
            }
        }

        bodyCollider = findEnabledCollider(transform);

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found != null)
            {
                player = found.transform;
            }
        }

        if (player == null)
        {
            Debug.LogError($"{name}: No player found. Assign one or tag the player object Player.", this);
        }
        else
        {
            playerCollider = findEnabledCollider(player);
            playerController = player.GetComponentInParent<PlayerMovementInput>();
        }

        if (playerHealth == null)
        {
            Debug.LogWarning($"{name}: No player health assigned so its attacks won't hurt.", this);
        }

        lastPosition = transform.position;

        // the alert icon looks after itself so the prefabs don't need it added
        if (GetComponent<EnemyAlertIcon>() == null)
        {
            gameObject.AddComponent<EnemyAlertIcon>();
        }

        assignOutlineLayer();

        onAwake();
    }

    // the first collider that is switched on because a disabled one reports empty bounds
    private Collider findEnabledCollider(Transform root)
    {
        foreach (var c in root.GetComponentsInChildren<Collider>())
        {
            if (c.enabled)
            {
                return c;
            }
        }
        return null;
    }

    private void OnEnable()
    {
        if (noiseEvent != null)
        {
            noiseEvent.register(onNoise);
        }
    }

    private void OnDisable()
    {
        if (noiseEvent != null)
        {
            noiseEvent.unregister(onNoise);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        updateMeasuredSpeed(dt);

        if (state == State.Dead)
        {
            updateDead(dt);
            return;
        }

        // while helpless the player's grapple moves it so the brain does nothing
        if (state == State.Helpless)
        {
            return;
        }

        attackCooldownTimer -= dt;
        tickTimers(dt);
        updateVision(dt);

        switch (state)
        {
            case State.Patrol:
                updatePatrol();
                break;
            case State.Chase:
                updateChase();
                break;
            case State.Attack:
                updateAttack();
                break;
            case State.Distracted:
                updateDistracted(dt);
                break;
        }
    }

    // how fast it is really moving and this feeds the speed parameter so a stand and walk blend works for any type
    private void updateMeasuredSpeed(float dt)
    {
        // distance moved divided by time is the speed
        float speed = Vector3.Distance(transform.position, lastPosition) / Mathf.Max(dt, 0.0001f);
        lastPosition = transform.position;
        setFloat(speedParam, speed, dt);
    }

    // the vision cone needs the player close enough and inside the field of view and nothing in the way
    private void updateVision(float dt)
    {
        if (player == null)
        {
            seesPlayer = false;
            return;
        }

        bool couldSee = seesPlayer;
        seesPlayer = canSeePlayer();
        if (seesPlayer)
        {
            // noticed from the close range sense alone so it gets a short wait before it can attack
            if (!couldSee && sightWasCloseOnly && cfg.closeSenseAttackDelay > 0f)
            {
                delayAttacks(cfg.closeSenseAttackDelay);
            }

            timeSinceSeen = 0f;
            lastKnownPosition = getTargetPoint();
        }
        else
        {
            timeSinceSeen += dt;
        }
    }

    protected bool canSeePlayer()
    {
        // check 1 is the distance
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > cfg.visionRange)
        {
            return false;
        }

        // look from eye height to the middle of the player so floors and ramps don't block a clear view
        Vector3 eye = transform.position + Vector3.up * cfg.eyeHeight;
        Vector3 direction = (getPlayerCenter() - eye).normalized;

        // check 2 is the angle
        // the angle between where it faces and the direction to the player is in degrees
        // the field of view is the full width so the player can be half of it to either side
        // a player this close is noticed from any side so the enemy can't be walked up behind
        // the view still has to be clear below so it can't notice through a wall
        bool veryClose = distanceToPlayer() <= cfg.closeSenseRange;

        float angle = Vector3.Angle(transform.forward, direction);
        sightWasCloseOnly = veryClose && angle > cfg.fieldOfView / 2f;

        if (!veryClose && angle > cfg.fieldOfView / 2f)
        {
            return false;
        }

        // check 3 is line of sight
        // the ray hits the first thing in the way and if that isn't the player the view is blocked
        // other enemies don't block the view or they would stop each other seeing the player in a crowd
        int count = Physics.RaycastNonAlloc(eye, direction, sightHits, cfg.visionRange, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        bool nearestIsPlayer = false;
        for (int i = 0; i < count; i++)
        {
            Transform hitTransform = sightHits[i].transform;
            if (hitTransform.IsChildOf(transform) || hitTransform.GetComponentInParent<EnemyAI>() != null)
            {
                continue;
            }

            if (sightHits[i].distance < nearest)
            {
                nearest = sightHits[i].distance;
                nearestIsPlayer = hitTransform.IsChildOf(player);
            }
        }

        // if the first thing in the way isn't the player the view is blocked
        if (nearest != float.MaxValue && !nearestIsPlayer)
        {
            return false;
        }

        return true;
    }

    private void updatePatrol()
    {
        if (seesPlayer)
        {
            setState(State.Chase);
            return;
        }

        if (waypoints == null || waypoints.Length == 0)
        {
            stopMoving();
            turnAwayFromWall();
            return;
        }

        Transform target = waypoints[waypointIndex];
        moveToward(target.position, cfg.walkSpeed);

        if (hasReached(target.position, cfg.waypointReachDistance))
        {
            // adding 1 and taking the remainder by the count wraps back to the first waypoint after the last
            waypointIndex = (waypointIndex + 1) % waypoints.Length;
        }
    }

    // an enemy with no path stands where it lost the player and can end up staring at a wall
    // when a wall blocks most of its view from close up it turns toward the most open direction
    private void turnAwayFromWall()
    {
        if (cfg.blockedViewDistance <= 0f)
        {
            return;
        }

        // a turn that has started carries on until it faces the open way
        if (turningToOpen)
        {
            turnToward(transform.position + openDirection, cfg.turnSpeed);
            if (Vector3.Angle(flatForward(), openDirection) < 5f)
            {
                turningToOpen = false;
            }
            return;
        }

        // looking a few times a second is plenty
        blockedCheckTimer -= Time.deltaTime;
        if (blockedCheckTimer > 0f)
        {
            return;
        }
        blockedCheckTimer = blockedCheckInterval;

        if (viewMostlyBlocked() && findOpenDirection(out openDirection))
        {
            turningToOpen = true;
        }
    }

    // sends a few rays evenly across the vision cone and counts how many hit a wall close by
    private bool viewMostlyBlocked()
    {
        Vector3 eye = transform.position + Vector3.up * cfg.eyeHeight;
        Vector3 forward = flatForward();
        int blocked = 0;
        bool centerBlocked = false;
        for (int i = 0; i < blockedViewRays; i++)
        {
            // the share goes from 0 at the first ray to 1 at the last and the angle slides from one edge of the cone to the other
            // turning forward around the up axis by that angle swings it that far to the left or right
            float share = i / (float)(blockedViewRays - 1);
            float angle = Mathf.Lerp(-cfg.fieldOfView / 2f, cfg.fieldOfView / 2f, share);
            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * forward;
            if (freeDistance(eye, direction, cfg.blockedViewDistance) < cfg.blockedViewDistance)
            {
                blocked++;

                // with an odd number of rays the one in the middle looks straight ahead
                if (i == blockedViewRays / 2)
                {
                    centerBlocked = true;
                }
            }
        }

        // the share of rays that has to be blocked turned into a count and it is at least one
        int needed = Mathf.Max(1, Mathf.RoundToInt(blockedViewRays * cfg.blockedViewShare));

        // the wall has to be straight ahead as well or a narrow corridor with open space in front would count
        return centerBlocked && blocked >= needed;
    }

    // looks all the way round for the most open direction and only counts one that is clearer than the wall it faces
    private bool findOpenDirection(out Vector3 result)
    {
        Vector3 eye = transform.position + Vector3.up * cfg.eyeHeight;
        Vector3 forward = flatForward();
        float best = cfg.blockedViewDistance;
        bool found = false;
        result = forward;
        for (int i = 0; i < turnAngles.Length; i++)
        {
            Vector3 direction = Quaternion.AngleAxis(turnAngles[i], Vector3.up) * forward;
            float free = freeDistance(eye, direction, cfg.visionRange);
            if (free > best)
            {
                best = free;
                result = direction;
                found = true;
            }
        }
        return found;
    }

    // how far it can look in a direction before something solid is in the way and the max if nothing is
    // the player and other enemies are not walls
    private float freeDistance(Vector3 from, Vector3 direction, float maxDistance)
    {
        int count = Physics.RaycastNonAlloc(from, direction, sightHits, maxDistance, ~0, QueryTriggerInteraction.Ignore);
        float nearest = maxDistance;
        for (int i = 0; i < count; i++)
        {
            Transform hitTransform = sightHits[i].transform;
            if (hitTransform.IsChildOf(transform) || hitTransform.GetComponentInParent<EnemyAI>() != null)
            {
                continue;
            }

            if (player != null && hitTransform.IsChildOf(player))
            {
                continue;
            }

            if (sightHits[i].distance < nearest)
            {
                nearest = sightHits[i].distance;
            }
        }
        return nearest;
    }

    // the way it faces with the height taken out
    private Vector3 flatForward()
    {
        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f)
        {
            return Vector3.forward;
        }
        return forward.normalized;
    }


    // chasing is the same for every type until it is close enough and then the type decides what the attack is
    protected virtual void updateChase()
    {
        if (seesPlayer)
        {
            if (distanceToPlayer() <= cfg.attackRange)
            {
                // close enough so stand still facing the player and hit when the cooldown allows
                stopMoving();
                turnToward(player.position, cfg.turnSpeed);
                if (usesMelee() && attackCooldownTimer <= 0f)
                {
                    startMeleeAttack();
                }
                return;
            }

            moveToward(getTargetPoint(), cfg.chaseSpeed);
            return;
        }

        // lost sight so head for where the player was last seen and give up after a while
        moveToward(lastKnownPosition, cfg.chaseSpeed);
        if (timeSinceSeen >= cfg.loseSightTime)
        {
            returnToPatrol();
        }
    }

    protected void startMeleeAttack()
    {
        setState(State.Attack);
        stopMoving();
        attackTimer = cfg.attackDuration;
        attackHitTimer = cfg.attackHitDelay;
        attackHitPending = true;
        raiseSound(attackEvent);
        playGlint();
        setAttackTrail(true);
        setTrigger(attackTrigger);
    }

    // the default attack is a melee swing and the brute and the archer replace this
    protected virtual void updateAttack()
    {
        float dt = Time.deltaTime;
        attackTimer -= dt;

        if (attackHitPending)
        {
            // keep facing the player until the hit lands
            turnToward(player.position, cfg.turnSpeed);

            attackHitTimer -= dt;
            if (attackHitTimer <= 0f)
            {
                attackHitPending = false;
                if (distanceToPlayer() <= cfg.attackHitReach)
                {
                    damagePlayer(cfg.attackDamage);
                }
            }
        }

        if (attackTimer <= 0f)
        {
            attackCooldownTimer = cfg.attackCooldown;
            setState(State.Chase);
        }
    }

    private void updateDistracted(float dt)
    {
        // seeing the player always wins over a noise
        if (seesPlayer)
        {
            setState(State.Chase);
            return;
        }

        stopMoving();
        turnToward(distractPoint, cfg.turnSpeed);

        distractTimer -= dt;
        if (distractTimer <= 0f)
        {
            // a noise only distracts it while it's walking its path
            // the waypoint index wasn't touched so it carries on to the waypoint it was heading for
            setState(State.Patrol);
        }
    }

    // a grapple landed on a surface that can't be grappled and it makes a noise
    // only enemies that can't see the player and aren't busy care about it
    private void onNoise(Vector3 point)
    {
        // an enemy that has already spotted the player ignores noises
        // so only one walking its path or one already looking at an earlier noise reacts
        if (state != State.Patrol && state != State.Distracted)
        {
            return;
        }

        if (seesPlayer)
        {
            return;
        }

        if (Vector3.Distance(transform.position, point) > cfg.hearRange)
        {
            return;
        }

        distractPoint = point;
        distractTimer = cfg.distractTime;
        stopMoving();
        setState(State.Distracted);
    }

    // go back to the path and pick up from the closest waypoint
    protected void returnToPatrol()
    {
        if (waypoints != null && waypoints.Length > 0)
        {
            float best = float.MaxValue;
            for (int i = 0; i < waypoints.Length; i++)
            {
                // squared distance is cheaper and gives the same winner
                float d = (waypoints[i].position - transform.position).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    waypointIndex = i;
                }
            }
        }
        setState(State.Patrol);
    }

    protected void setState(State newState)
    {
        if (newState == state)
        {
            return;
        }

        State old = state;
        state = newState;

        // a turn toward open space only belongs to the patrol it started in
        turningToOpen = false;

        // the distracted animation plays for exactly as long as it's in the distracted state
        if (old == State.Distracted)
        {
            setBool(distractedBool, false);
        }
        if (newState == State.Distracted)
        {
            setBool(distractedBool, true);
        }

        // a swing or charge trail never carries on past the attack
        if (old == State.Attack)
        {
            setAttackTrail(false);
        }

        // noticing the player is going from walking its path or looking at a noise to chasing
        // going back to chasing after being let go is not noticing
        if (newState == State.Chase && (old == State.Patrol || old == State.Distracted))
        {
            raiseSound(spottedEvent);
        }

        if (newState == State.Distracted)
        {
            raiseSound(distractedEvent);
        }

        onStateChanged(old, newState);
    }

    // public so other things like the grapple can use these

    // the player's grapple grabbed it and it can't act until it's let go or killed
    public void grabbed()
    {
        if (state == State.Dead)
        {
            return;
        }

        setState(State.Helpless);
        stopMoving();
        onGrabbed();
        setBool(helplessBool, true);
    }

    // the grapple let go without killing it so it gets angry and goes after the player
    public void released()
    {
        if (state != State.Helpless)
        {
            return;
        }

        setBool(helplessBool, false);
        onReleased();
        timeSinceSeen = 0f;
        lastKnownPosition = getTargetPoint();
        setState(State.Chase);
    }

    // drags it toward a point and gives back how far from the point it is after moving
    public float pullToward(Vector3 target, float speed, float dt)
    {
        // the grapple point is the part that gets dragged to the target
        Vector3 center = GrapplePoint;

        // move toward moves by at most speed times dt so it never overshoots
        Vector3 newCenter = Vector3.MoveTowards(center, target, speed * dt);
        transform.position += newCenter - center;

        // it turns to face the player as it's dragged in
        if (player != null)
        {
            turnToward(player.position, cfg.pullTurnSpeed);
        }

        return Vector3.Distance(newCenter, target);
    }

    public void kill()
    {
        if (state == State.Dead)
        {
            return;
        }

        setState(State.Dead);

        // this has to come before the colliders are switched off because a disabled collider has no position
        raiseSound(diedEvent);
        setAttackTrail(false);

        // extra particles ride on the body while it fades and go with it
        if (deathFadeEffect != null)
        {
            GameObject fx = Instantiate(deathFadeEffect, getCenter(), Quaternion.identity, transform);
            if (cfg.deathFadeTime > 0f)
            {
                Destroy(fx, cfg.deathFadeDelay + cfg.deathFadeTime);
            }
        }
        stopMoving();
        setBool(helplessBool, false);
        setTrigger(dieTrigger);

        // switch off the colliders so it can't be grappled again or get in the way
        foreach (var c in GetComponentsInChildren<Collider>())
        {
            c.enabled = false;
        }

        // the red outline and rim light go at once and then the body fades out
        setModelLayers(gameObject.layer);
        if (cfg.deathFadeTime > 0f)
        {
            gameObject.AddComponent<EnemyDeathFade>().begin(cfg.deathFadeDelay, cfg.deathFadeTime);
        }

        onDied();
        onDeath.Invoke();

        // the body is only removed once the fade has finished
        Destroy(gameObject, Mathf.Max(cfg.corpseTime, cfg.deathFadeDelay + cfg.deathFadeTime));
    }

    public Vector3 getCenter()
    {
        if (bodyCollider != null)
        {
            return bodyCollider.bounds.center;
        }
        return transform.position + Vector3.up;
    }

    protected Vector3 getPlayerCenter()
    {
        if (playerCollider != null)
        {
            return playerCollider.bounds.center;
        }
        return player.position + Vector3.up;
    }

    protected float distanceToPlayer()
    {
        return Vector3.Distance(getCenter(), getPlayerCenter());
    }

    // a hit knocks the player back and stuns them
    // the player ignores it if they're already stunned or still immune and an ignored hit does no damage either
    protected void damagePlayer(float amount)
    {
        if (playerController != null && !playerController.takeHit(transform.position))
        {
            return;
        }

        if (playerHealth != null)
        {
            playerHealth.subtract(amount);
        }
    }

    // turns on the spot around the up axis only
    protected void turnToward(Vector3 point, float degreesPerSecond)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Quaternion target = Quaternion.LookRotation(direction);

        // rotate towards turns by at most degrees per second times dt each frame
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, degreesPerSecond * Time.deltaTime);
    }

    // animator helpers that skip anything that doesn't exist so clips can be added later without touching the code
    protected void setTrigger(string paramName)
    {
        if (hasParam(paramName))
        {
            animator.SetTrigger(paramName);
        }
    }

    // the attack trail only draws while this is on
    protected void setAttackTrail(bool on)
    {
        if (attackTrail == null)
        {
            return;
        }

        // clearing as it switches on stops a streak being drawn from wherever it was last
        if (on)
        {
            attackTrail.Clear();
        }
        attackTrail.emitting = on;
    }

    // the warning flash just before an attack lands
    protected void playGlint()
    {
        if (attackGlint != null)
        {
            attackGlint.Play();
        }
    }

    // tells the sound system where something happened so a sound can be played from there
    protected void raiseSound(PointNormalGameEvent soundEvent)
    {
        if (soundEvent != null)
        {
            soundEvent.raise(getCenter(), transform.forward);
        }
    }

    protected void resetTrigger(string paramName)
    {
        if (hasParam(paramName))
        {
            animator.ResetTrigger(paramName);
        }
    }

    protected void setBool(string paramName, bool value)
    {
        if (hasParam(paramName))
        {
            animator.SetBool(paramName, value);
        }
    }

    protected void setFloat(string paramName, float value, float dt)
    {
        if (hasParam(paramName))
        {
            animator.SetFloat(paramName, value, cfg.speedDampTime, dt);
        }
    }

    private bool hasParam(string paramName)
    {
        return animator != null && !string.IsNullOrEmpty(paramName) && animatorParams.Contains(paramName);
    }


    // the model's meshes go on the outline layer so the red outline and rim light can find them
    // the object this script is on keeps its own layer because the colliders and physics rely on it
    // so a mesh sitting directly on that object like the placeholder capsule gets no outline
    private void assignOutlineLayer()
    {
        int layer = LayerMask.NameToLayer("EnemyOutline");
        if (layer < 0)
        {
            return;
        }

        setModelLayers(layer);
    }

    // puts every mesh below this object on a layer and leaves this object itself alone
    private void setModelLayers(int layer)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r.gameObject == gameObject)
            {
                continue;
            }

            if (r is MeshRenderer || r is SkinnedMeshRenderer)
            {
                r.gameObject.layer = layer;
            }
        }
    }
}
