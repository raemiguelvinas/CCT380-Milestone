using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// handles dying and winning
// when the health hits 0 the scene reloads and the player starts at the checkpoint
// when every enemy is gone a win message shows and then the scene reloads from the normal start
// the checkpoint is just an object in the scene so move it wherever the respawn should be
// it runs before everything else so the player is already in place when the camera and the rest set themselves up
[DefaultExecutionOrder(-100)]
public class GameFlow : MonoBehaviour
{
    // this survives the scene reloading so the new scene knows the player died and didn't win
    private static bool respawnAtCheckpoint;

    [SerializeField] private GameFlowConfig config;
    [SerializeField] private GameEventSO health;
    [SerializeField] private Transform player;
    [Tooltip("Where the player respawns after dying. Move this object to move the respawn.")]
    [SerializeField] private Transform checkpoint;
    [SerializeField] private TMP_Text winText;

    private EnemyAI[] enemies;
    private bool finished;

    // statics can outlive a play session when domain reload is off so this clears it
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void resetStatics()
    {
        respawnAtCheckpoint = false;
    }

    private void Awake()
    {
        if (config == null)
        {
            Debug.LogError($"{name}: No GameFlowConfig assigned. Using defaults.", this);
            config = ScriptableObject.CreateInstance<GameFlowConfig>();
        }

        // a hit stop could still be holding the time still when the scene reloads
        Time.timeScale = 1f;

        // the health asset keeps its value between scene loads so it has to be refilled by hand
        if (health != null)
        {
            health.reset();
        }
        else
        {
            Debug.LogError($"{name}: No health assigned so dying won't work.", this);
        }

        if (winText != null)
        {
            winText.gameObject.SetActive(false);
        }

        if (respawnAtCheckpoint)
        {
            placePlayerAtCheckpoint();
        }
        respawnAtCheckpoint = false;
    }

    private void Start()
    {
        // the enemies are counted once everything has woken up
        enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
    }

    private void Update()
    {
        if (finished)
        {
            return;
        }

        if (health != null && health.currentHealth <= 0f)
        {
            StartCoroutine(deathRoutine());
            return;
        }

        if (allEnemiesGone())
        {
            StartCoroutine(winRoutine());
        }
    }

    // a scene with no enemies at all doesn't count as a win
    private bool allEnemiesGone()
    {
        if (enemies == null || enemies.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && !enemies[i].IsDead)
            {
                return false;
            }
        }
        return true;
    }

    private IEnumerator deathRoutine()
    {
        finished = true;
        yield return new WaitForSecondsRealtime(config.respawnDelay);
        reload(true);
    }

    private IEnumerator winRoutine()
    {
        finished = true;

        if (winText != null)
        {
            winText.text = config.winMessage;
            winText.gameObject.SetActive(true);
        }

        yield return new WaitForSecondsRealtime(config.winResetDelay);
        reload(false);
    }

    private void reload(bool atCheckpoint)
    {
        respawnAtCheckpoint = atCheckpoint;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void placePlayerAtCheckpoint()
    {
        if (player == null || checkpoint == null)
        {
            Debug.LogError($"{name}: The player or the checkpoint isn't assigned so the respawn stays at the normal start.", this);
            return;
        }

        // the character controller has to be off while it is moved or it pushes the position back
        CharacterController body = player.GetComponent<CharacterController>();
        if (body != null)
        {
            body.enabled = false;
        }

        player.SetPositionAndRotation(checkpoint.position, checkpoint.rotation);

        if (body != null)
        {
            body.enabled = true;
        }
    }

    // draws the checkpoint in the scene view so it's easy to see and move
    private void OnDrawGizmos()
    {
        if (checkpoint == null)
        {
            return;
        }

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(checkpoint.position, 0.5f);
        Gizmos.DrawRay(checkpoint.position, checkpoint.forward * 1.5f);
    }
}
