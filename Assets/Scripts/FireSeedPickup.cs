using UnityEngine;

/// <summary>
/// Handles player interaction with a Fire Seed pickup.
/// Adds the seed to the player's skill and notifies the parent tree.
/// </summary>
public class FireSeedPickup : MonoBehaviour
{
    [Header("References")]
    public FireSeedTree parentTree;          // The FireSeedTree this seed belongs to
    [SerializeField] private ConsumableSkill fireSeedSkill; // Player skill to store collected seeds

    /// <summary>
    /// Cache the parent tree reference on start.
    /// </summary>
    private void Start()
    {
        // Parent tree is typically two levels up in the hierarchy
        parentTree = transform.parent?.parent?.GetComponent<FireSeedTree>();
    }

    /// <summary>
    /// Triggered when another collider enters the pickup's collider.
    /// Handles adding the seed to the player and notifying the tree.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (fireSeedSkill != null)
            {
                // Attempt to add the seed to the player's skill
                if (fireSeedSkill.Add())
                {
                    // Notify the parent tree that this seed has been taken
                    if (parentTree != null)
                        parentTree.isTaken = true;

                    // Remove the seed pickup from the scene
                    Destroy(gameObject);
                }
                else
                {
                    Debug.Log("🔥 Fire Seeds at max");
                }
            }
        }
    }
}
