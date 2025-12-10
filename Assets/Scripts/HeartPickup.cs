using UnityEngine;

/// <summary>
/// Handles player pickup of heart items to restore health.
/// Notifies the parent HeartPlant when collected.
/// </summary>
public class HeartPickup : MonoBehaviour
{
    #region References
    public HeartPlant parentPlant;             // Reference to the parent plant that spawned this heart
    [SerializeField] private PlayerHealth health; // Reference to the player's health component
    #endregion

    #region Unity Callbacks
    private void Start()
    {
        // Attempt to find parent HeartPlant in hierarchy (two levels up)
        parentPlant = transform.parent?.parent?.GetComponent<HeartPlant>();
    }

    private void OnTriggerEnter(Collider other)
    {
        // Only trigger if the collider belongs to the player
        if (other.CompareTag("Player"))
        {
            // Get player's health component
            health = other.GetComponent<PlayerHealth>();

            if (health != null)
            {
                // Heal player only if not at max health
                if (health.health < health.maxHealth)
                {
                    health.HealPlayer(1);

                    // Notify the parent plant that this heart has been collected
                    if (parentPlant != null)
                        parentPlant.isTaken = true;

                    Destroy(gameObject);
                }
                else
                {
                    Debug.Log($"🔥 Health at max");
                }
            }
        }
    }
    #endregion
}

