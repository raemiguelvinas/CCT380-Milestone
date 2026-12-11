using UnityEngine;
using UnityEngine.UI;

// a plain slider that shows the player's health as a share of the max
// it reads the health every frame so it is always right whatever order the damage and the events come in
public class HealthDisplay : MonoBehaviour
{
    public GameEventSO health;
    public Slider bar;

    private void Update()
    {
        refresh();
    }

    // the hit event still calls this but the bar is also kept right every frame
    public void refresh()
    {
        if (health == null || bar == null)
        {
            return;
        }

        // the slider goes from 0 to 1 so the share of health left is the current health divided by the max
        bar.value = health.currentHealth / Mathf.Max(health.maxHealth, 0.0001f);
    }
}
