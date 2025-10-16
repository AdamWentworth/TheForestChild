using UnityEngine;

public class Log : MonoBehaviour
{
    [Header("References")]
    public DirtBlock linkedDirtBlock; // assign in Inspector

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            // Disable physics while the dirt block exists
            rb.isKinematic = true;
        }

        if (linkedDirtBlock != null)
        {
            // Subscribe to destruction event
            // Since Unity doesn't have a built-in OnDestroyed event, we'll use a helper
            StartCoroutine(CheckDirtBlockDestroyed());
        }
    }

    private System.Collections.IEnumerator CheckDirtBlockDestroyed()
    {
        // Wait until the linked dirt block is null (destroyed)
        while (linkedDirtBlock != null)
        {
            yield return null;
        }

        // Restore physics
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.detectCollisions = true;
        }

        Debug.Log($"{name}: linked dirt destroyed, physics restored!");
    }
}
