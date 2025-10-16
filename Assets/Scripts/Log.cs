using UnityEngine;

public class Log : MonoBehaviour
{
    [Header("References")]
    public DirtBlock linkedDirtBlock; // assign in Inspector
    private float threshold = 0.0001f; // velocity threshold to consider it "settled"
    private bool physicsEnabled = false;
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
            if (!physicsEnabled)
            {
                rb.isKinematic = false;
                physicsEnabled = true;
            }
            rb.detectCollisions = true;
        }

        Debug.Log($"{name}: linked dirt destroyed, physics restored!");
    }

    private void Update()
    {
        // Once it has fallen and nearly stopped, disable physics
        //if (physicsEnabled && rb.linearVelocity.sqrMagnitude < threshold)
        //{
        //    rb.isKinematic = true;
        //    physicsEnabled = false;
        //    Debug.Log("Log has settled and physics disabled");
        //}
    }
}
