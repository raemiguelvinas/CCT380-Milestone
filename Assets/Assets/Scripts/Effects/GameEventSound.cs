using UnityEngine;

// plays a sound when an event asset fires
// put it on an object and drop in the event and the clip and a sound config
// works with every event type so game event or bool or float or vector3 or point normal
// events that carry a position make the sound play from there and the sound config says how much it comes from the world
// the other events carry no position so those sounds play flat from this object
// every sound goes through the sfx pool so overlapping repeats don't cut each other off or change each other's pitch
// volume and pitch and the world settings all come from the sound config
public class GameEventSound : MonoBehaviour
{
    [Tooltip("Any event asset: Game Event, Bool, Float, Vector3 or Point Normal")]
    [SerializeField] private ScriptableObject gameEvent;
    [SerializeField] private AudioClip clip;
    [SerializeField] private SoundConfig config;
    [Tooltip("Turn this on for a Vector3 event that carries a world position. Point Normal events always carry a position (duh)")]
    [SerializeField] private bool vectorIsPosition;

    private void Awake()
    {
        if (config == null)
        {
            Debug.LogError($"{name}: No SoundConfig assigned. Using defaults instead", this);
            config = ScriptableObject.CreateInstance<SoundConfig>();
        }

        if (gameEvent == null)
        {
            Debug.LogWarning($"{name}: GameEventSound has no event assigned...", this);
        }
        else if (!isSupported(gameEvent))
        {
            Debug.LogError($"{name}: GameEventSound can't use '{gameEvent.name}', it isn't an event asset dude", this);
        }
        else if (!carriesPosition() && config.spatialBlend > 0f)
        {
            Debug.LogWarning($"{name}: '{gameEvent.name}' has no position so this world sound will play from this object's spot.", this);
        }

        if (clip == null)
        {
            Debug.LogWarning($"{name}: GameEventSound doesn't have a clip...", this);
        }
    }

    // stops a non event asset like a config from being dropped into the slot
    private void OnValidate()
    {
        if (gameEvent != null && !isSupported(gameEvent))
        {
            Debug.LogError($"GameEventSound: '{gameEvent.name}' isn't an event asset so the slot was cleared", this);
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
    }

    private bool isSupported(ScriptableObject asset)
    {
        return asset is GameEvent || asset is BoolGameEvent || asset is FloatGameEvent
            || asset is Vector3GameEvent || asset is PointNormalGameEvent;
    }

    private bool carriesPosition()
    {
        return gameEvent is PointNormalGameEvent || (gameEvent is Vector3GameEvent && vectorIsPosition);
    }

    // one play overload per event type
    // events without a position play from this object
    private void play()
    {
        playAt(transform.position);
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
        if (vectorIsPosition)
        {
            playAt(value);
        }
        else
        {
            play();
        }
    }

    private void play(Vector3 point, Vector3 normal)
    {
        playAt(point);
    }

    private void playAt(Vector3 position)
    {
        SfxPool.play(clip, position, config);
    }
}
