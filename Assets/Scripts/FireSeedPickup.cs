using UnityEngine;

public class FireSeedPickup : MonoBehaviour
{
    public FireSeedTree parentTree;
    [SerializeField] private ConsumableSkill fireSeedSkill;


    private void Start()
    {
        parentTree = transform.parent?.parent?.GetComponent<FireSeedTree>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (fireSeedSkill != null)
            {
                if (fireSeedSkill.Add())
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

