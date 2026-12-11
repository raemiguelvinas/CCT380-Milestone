using UnityEngine;

// plays particles between two moments that are marked by events
// a start event turns them on and any of the stop events turns them off and lets the live ones fade out
// it is for effects that last while something is going on like a glow on the hand while an enemy is being pulled in
// put it on the effect object and it controls every particle system on it and below it
public class EventParticles : MonoBehaviour
{
    [Tooltip("This event turns the particles on.")]
    [SerializeField] private GameEvent startEvent;
    [Tooltip("Any of these turn the particles off.")]
    [SerializeField] private GameEvent[] stopEvents;
    [Tooltip("Any of these turn the particles off too. The position they carry is ignored.")]
    [SerializeField] private PointNormalGameEvent[] stopPointEvents;

    private ParticleSystem[] systems;

    private void Awake()
    {
        systems = GetComponentsInChildren<ParticleSystem>(true);

        // they start switched off whatever their own settings say
        foreach (var system in systems)
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void OnEnable()
    {
        if (startEvent != null)
        {
            startEvent.register(onStart);
        }

        foreach (var e in stopEvents)
        {
            if (e != null)
            {
                e.register(onStop);
            }
        }

        foreach (var e in stopPointEvents)
        {
            if (e != null)
            {
                e.register(onStopPoint);
            }
        }
    }

    private void OnDisable()
    {
        if (startEvent != null)
        {
            startEvent.unregister(onStart);
        }

        foreach (var e in stopEvents)
        {
            if (e != null)
            {
                e.unregister(onStop);
            }
        }

        foreach (var e in stopPointEvents)
        {
            if (e != null)
            {
                e.unregister(onStopPoint);
            }
        }
    }

    private void onStart()
    {
        foreach (var system in systems)
        {
            system.Play(false);
        }
    }

    // stop emitting lets the particles already alive finish their life so it fades out and doesn't vanish
    private void onStop()
    {
        foreach (var system in systems)
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void onStopPoint(Vector3 point, Vector3 normal)
    {
        onStop();
    }
}
