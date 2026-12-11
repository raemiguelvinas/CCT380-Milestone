using UnityEngine;

// the numbers for the hit stop freeze
[CreateAssetMenu(fileName = "HitStopConfig", menuName = "Config/Hit Stop")]
public class HitStopConfig : ScriptableObject
{
    [Tooltip("How long the freeze lasts in real seconds. Around 0.04 to 0.09 feels like a punch.")]
    public float duration = 0.07f;
    [Range(0f, 1f)]
    [Tooltip("Game speed during the freeze. 0 stops everything. A small number like 0.05 leaves a tiny crawl, which suits a heavier hit that still feels alive.")]
    public float frozenTimeScale = 0f;
}
