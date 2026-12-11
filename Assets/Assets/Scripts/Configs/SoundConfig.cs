using UnityEngine;

// settings for one sound effect
// every sound effect gets its own config asset so its volume and pitch and world setup can be tuned on their own
// create it from the asset create menu under config
[CreateAssetMenu(menuName = "Config/Sound Config", fileName = "SoundConfig")]
public class SoundConfig : ScriptableObject
{
    // the top of the volume slider
    public const float MaxVolume = 1.5f;

    [Header("Volume")]
    [Tooltip("How loud this sound is. 1 is the normal level and 0.5 is half as loud and 1.5 is half again louder. The engine can't play a clip above its own full volume so 1.5 is the clip at full volume and 1 is two thirds of that.")]
    [Range(0.5f, MaxVolume)] public float volume = 1f;

    [Header("Pitch")]
    [Tooltip("Lowest pitch a sound can get. 1 is the normal pitch.")]
    [Range(0.5f, 1.5f)] public float minPitch = 0.95f;
    [Tooltip("Highest pitch a sound can get. 1 is the normal pitch.")]
    [Range(0.5f, 1.5f)] public float maxPitch = 1.05f;

    [Header("In The World")]
    [Tooltip("0 plays the sound flat like it's inside your head. 1 plays it from where it happened so it pans left and right and gets quieter with distance. Only sounds from events that carry a position can come from the world.")]
    [Range(0f, 1f)] public float spatialBlend = 0f;
    [Tooltip("Inside this distance in meters the sound is at full volume. Only matters for sounds in the world.")]
    public float minDistance = 8f;
    [Tooltip("Past this distance in meters the sound is silent. Only matters for sounds in the world.")]
    public float maxDistance = 40f;

    // the engine's volume goes from silent to the clip's full volume
    // dividing by the slider's top setting puts the top setting on full volume and the normal setting on two thirds
    public float playbackVolume()
    {
        return Mathf.Clamp01(volume / MaxVolume);
    }

    // a pitch of 1 is the normal sound and 2 is an octave higher and 0.5 is an octave lower
    // so small changes around 1 sound like natural variation and not a different sound
    public float randomPitch()
    {
        // swap them if they were entered the wrong way round
        float low = Mathf.Min(minPitch, maxPitch);
        float high = Mathf.Max(minPitch, maxPitch);
        return Random.Range(low, high);
    }
}
