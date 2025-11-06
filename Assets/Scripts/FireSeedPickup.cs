using UnityEngine;

public class FireSeedPickup : MonoBehaviour
{
    public FireSeedTree parentTree;

    private void Start()
    {
        parentTree = transform.parent?.parent?.GetComponent<FireSeedTree>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerInventory inventory = other.GetComponent<PlayerInventory>();
            if (inventory != null && inventory.fireSeedData)
            {
                if (inventory.CollectFireSeed())
                {
                    // Notify parent tree
                    if (parentTree != null)
                        parentTree.isTaken = true;

                    Destroy(gameObject);
                }
                else
                {
                    Debug.Log($"🔥 Fire Seeds at max");
                }
            }
        }
    }
}

