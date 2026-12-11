using UnityEngine;

// an arrow that flies in a straight line and hurts the player if it hits
// it is launched by the archer which hands it everything it needs
// it checks along its path every frame so a fast arrow can't skip through a thin wall
// anything that isn't the shooter stops it
public class EnemyProjectile : MonoBehaviour
{
    private Vector3 direction;
    private float speed;
    private float damage;
    private float radius;
    private float timeLeft;
    private GameEventSO health;
    private Transform owner;
    private readonly RaycastHit[] hits = new RaycastHit[8];

    public void launch(Vector3 flyDirection, float flySpeed, float hitDamage, float lifetime, float hitRadius, GameEventSO playerHealth, Transform shooter)
    {
        direction = flyDirection.normalized;
        speed = flySpeed;
        damage = hitDamage;
        timeLeft = lifetime;
        radius = hitRadius;
        health = playerHealth;
        owner = shooter;
        transform.rotation = Quaternion.LookRotation(direction);
    }

    private void Update()
    {
        // speed times dt is how far to fly this frame
        float distance = speed * Time.deltaTime;

        int count = Physics.SphereCastNonAlloc(transform.position, radius, direction, hits, distance, ~0, QueryTriggerInteraction.Ignore);

        // the nearest thing hit that isn't the shooter
        float nearest = float.MaxValue;
        Collider nearestCollider = null;
        for (int i = 0; i < count; i++)
        {
            // arrows fly through any enemy and not just the one that shot them
            if (hits[i].collider.GetComponentInParent<EnemyAI>() != null)
            {
                continue;
            }

            if (hits[i].distance < nearest)
            {
                nearest = hits[i].distance;
                nearestCollider = hits[i].collider;
            }
        }

        if (nearestCollider != null)
        {
            if (nearestCollider.CompareTag("Player"))
            {
                // the arrow knocks the player back and stuns them and a hit the player ignores does no damage
                bool landed = true;
                PlayerMovementInput hitPlayer = nearestCollider.GetComponentInParent<PlayerMovementInput>();
                if (hitPlayer != null)
                {
                    landed = hitPlayer.takeHit(transform.position);
                }

                if (landed && health != null)
                {
                    health.subtract(damage);
                }
            }
            Destroy(gameObject);
            return;
        }

        transform.position += direction * distance;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            Destroy(gameObject);
        }
    }
}
