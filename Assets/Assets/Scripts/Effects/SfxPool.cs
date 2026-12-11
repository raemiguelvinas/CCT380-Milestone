using UnityEngine;

// plays sound effects through a set of audio sources that are handed out in turn
// every play gets its own source so one sound's pitch and position never changes another that is still playing
// it makes itself the first time something plays so nothing has to be placed in the scene
public class SfxPool : MonoBehaviour
{
    // how many sounds can play at once before the oldest gets cut off
    private const int SourceCount = 24;

    private static SfxPool instance;

    private AudioSource[] sources;
    private int next;

    // plays a clip from a world position using the config for volume and pitch and how much it comes from the world
    public static void play(AudioClip clip, Vector3 position, SoundConfig config)
    {
        if (clip == null || config == null)
        {
            return;
        }

        if (instance == null)
        {
            GameObject go = new GameObject("SfxPool");
            instance = go.AddComponent<SfxPool>();
        }
        instance.playClip(clip, position, config);
    }

    private void Awake()
    {
        sources = new AudioSource[SourceCount];
        for (int i = 0; i < SourceCount; i++)
        {
            GameObject child = new GameObject("Source " + i);
            child.transform.SetParent(transform, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;

            // the doppler effect would bend the pitch of fast things and the random pitch already covers variation
            source.dopplerLevel = 0f;

            // linear means full volume inside the min distance and silent past the max distance
            source.rolloffMode = AudioRolloffMode.Linear;
            sources[i] = source;
        }
    }

    private void playClip(AudioClip clip, Vector3 position, SoundConfig config)
    {
        // take a source that has finished and if every one is busy take over the next in line which is the one that's been going longest
        AudioSource source = null;
        for (int i = 0; i < sources.Length; i++)
        {
            int index = (next + i) % sources.Length;
            if (!sources[index].isPlaying)
            {
                source = sources[index];
                next = (index + 1) % sources.Length;
                break;
            }
        }

        if (source == null)
        {
            source = sources[next];
            next = (next + 1) % sources.Length;
        }

        source.Stop();
        source.transform.position = position;
        source.clip = clip;
        source.volume = config.playbackVolume();
        source.pitch = config.randomPitch();
        source.spatialBlend = config.spatialBlend;
        source.minDistance = config.minDistance;

        // the max has to be above the min or the volume curve breaks
        source.maxDistance = Mathf.Max(config.maxDistance, config.minDistance + 0.01f);
        source.Play();
    }
}
