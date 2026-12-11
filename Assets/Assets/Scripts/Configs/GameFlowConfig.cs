using UnityEngine;

// timing and text for dying and winning
// create it from the asset create menu under config
[CreateAssetMenu(menuName = "Config/Game Flow Config", fileName = "GameFlowConfig")]
public class GameFlowConfig : ScriptableObject
{
    [Header("Death")]
    [Tooltip("Seconds between the health reaching 0 and the scene resetting.")]
    public float respawnDelay = 1.5f;

    [Header("Win")]
    [Tooltip("The text shown when every enemy is gone.")]
    public string winMessage = "YOU WIN";
    [Tooltip("Seconds the win text shows before the scene resets.")]
    public float winResetDelay = 4f;
}
