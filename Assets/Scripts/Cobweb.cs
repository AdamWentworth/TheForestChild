using UnityEngine;

public class Cobweb : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Seed"))
        {
            Destroy(gameObject);
        }
    }
}
