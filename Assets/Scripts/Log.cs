using UnityEngine;

public class Log : MonoBehaviour
{
    [Header("References")]
    public DirtBlock linkedDirtBlock; // The dirt block that is supporting this log
    private float threshold = 0.0001f; // (Unused) — velocity threshold if you plan to check settling
    private bool physicsEnabled = false;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            // While the linked dirt block exists, the log should not move
            rb.isKinematic = true;
        }

        if (linkedDirtBlock != null)
        {
            // Unity has no OnDestroyed event, so we poll the reference each frame
            StartCoroutine(CheckDirtBlockDestroyed());
        }
    }

    /// <summary>
    /// Waits until the linked dirt block is destroyed, then restores physics.
    /// </summary>
    private System.Collections.IEnumerator CheckDirtBlockDestroyed()
    {
        // Wait until the linked dirt block is null (destroyed)
        while (linkedDirtBlock != null)
        {
            yield return null;
        }

        // When the dirt block is gone, enable physics again
        if (rb != null)
        {
            rb.isKinematic = false; // Let the log fall
            rb.detectCollisions = true; // Ensure collisions are active
        }

        Debug.Log($"{name}: linked dirt destroyed, physics restored!");
    }   
}