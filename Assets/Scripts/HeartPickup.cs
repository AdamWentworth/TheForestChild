using UnityEngine;

public class HeartPickup : MonoBehaviour
{
    public HeartPlant parentPlant;
    [SerializeField] private PlayerHealth health;


    private void Start()
    {
        parentPlant = transform.parent?.parent?.GetComponent<HeartPlant>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            health = other.GetComponent<PlayerHealth>();
            if (health != null)
            {
                if (health.health < health.maxHealth)
                {
                    health.HealPlayer(1);
                    // Notify parent tree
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
}
