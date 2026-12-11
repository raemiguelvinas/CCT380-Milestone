using UnityEngine;

// freezes the game for a split second when an event asset fires
// put it on an object and drop in the event and the config
// works with every event type so game event or bool or float or vector3 or point normal
// any value the event carries is ignored
// it slows the whole game by setting the time scale and puts it back when the freeze is over
// the freeze is timed in real seconds because game time is the thing that is stopped
// a second hit during a freeze restarts the timer instead of stacking
// animators and movement and particles all freeze with it and audio keeps playing
public class HitStop : MonoBehaviour
{
    [Tooltip("Any event asset: Game Event, Bool, Float, Vector3 or Point Normal")]
    [SerializeField] private ScriptableObject gameEvent;
    [SerializeField] private HitStopConfig config;

    private bool frozen;
    private float savedTimeScale; // the speed to go back to when the freeze ends
    private float endTime; // the real time when the freeze ends

    private void Awake()
    {
        if (config == null)
        {
            Debug.LogError($"{name}: No HitStopConfig assigned. Using defaults", this);
            config = ScriptableObject.CreateInstance<HitStopConfig>();
        }

        if (gameEvent == null)
        {
            Debug.LogWarning($"{name}: HitStop has no event assigned", this);
        }
        else if (!isSupported(gameEvent))
        {
            Debug.LogError($"{name}: HitStop can't use '{gameEvent.name}', it isn't an event asset", this);
        }
    }

    // stops a non event asset like a config from being dropped into the slot
    private void OnValidate()
    {
        if (gameEvent != null && !isSupported(gameEvent))
        {
            Debug.LogError($"HitStop: '{gameEvent.name}' isn't an event asset so the slot was cleared", this);
            gameEvent = null;
        }
    }

    private void OnEnable()
    {
        switch (gameEvent)
        {
            case GameEvent e:
                e.register(play);
                break;
            case BoolGameEvent e:
                e.register(play);
                break;
            case FloatGameEvent e:
                e.register(play);
                break;
            case Vector3GameEvent e:
                e.register(play);
                break;
            case PointNormalGameEvent e:
                e.register(play);
                break;
        }
    }

    private void OnDisable()
    {
        switch (gameEvent)
        {
            case GameEvent e:
                e.unregister(play);
                break;
            case BoolGameEvent e:
                e.unregister(play);
                break;
            case FloatGameEvent e:
                e.unregister(play);
                break;
            case Vector3GameEvent e:
                e.unregister(play);
                break;
            case PointNormalGameEvent e:
                e.unregister(play);
                break;
        }

        // never leave the game stuck frozen if this is switched off or the scene is left mid freeze
        if (frozen)
        {
            release();
        }
    }

    private bool isSupported(ScriptableObject asset)
    {
        return asset is GameEvent || asset is BoolGameEvent || asset is FloatGameEvent
            || asset is Vector3GameEvent || asset is PointNormalGameEvent;
    }

    // update still runs while the time scale is 0 and the real clock is what ends the freeze
    private void Update()
    {
        if (frozen && Time.unscaledTime >= endTime)
        {
            release();
        }
    }

    private void release()
    {
        frozen = false;
        Time.timeScale = savedTimeScale;
    }

    // one play overload per event type
    // value is ignored because we only care that it fired
    private void play()
    {
        if (config.duration <= 0f)
        {
            return;
        }

        // the speed is only remembered at the start of a freeze so a hit in the middle of one doesn't save the frozen speed
        if (!frozen)
        {
            frozen = true;
            savedTimeScale = Time.timeScale;
        }

        Time.timeScale = config.frozenTimeScale;
        endTime = Time.unscaledTime + config.duration;
    }

    private void play(bool value)
    {
        play();
    }

    private void play(float value)
    {
        play();
    }

    private void play(Vector3 value)
    {
        play();
    }

    private void play(Vector3 point, Vector3 normal)
    {
        play();
    }
}
