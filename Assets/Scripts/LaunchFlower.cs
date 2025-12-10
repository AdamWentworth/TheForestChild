using UnityEngine;
using System.Collections;

public class LaunchFlower : MonoBehaviour
{
    [Header("Launch Settings")]
    public float holdTime = 1f;       // How long the player stays frozen before launch
    public float launchForce = 15f;   // Upward impulse
    public string exclude;            // Optional: a tag to ignore
    private Collider col;

    private void Start()
    {
        col = GetComponent<Collider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ignore enemies entirely
        if (other.CompareTag("Enemy"))
        {
            return;
        }

        // Optional exclusion tag
        if (exclude != string.Empty && other.CompareTag(exclude)) return;
            Debug.Log("Entered Flower");
            NemuPlayerController playerController = other.GetComponent<NemuPlayerController>();
            Rigidbody playerRb = other.GetComponent<Rigidbody>();

        // Only launch objects with a Rigidbody
        if (playerRb != null)
            {
            // If player is climbing, stop climbing before launch
            if (playerController != null)
                    playerController.StopClimbing();
                StartCoroutine(LaunchPlayer(playerController, playerRb));
            }
        
    }

    private IEnumerator LaunchPlayer(NemuPlayerController controller, Rigidbody rb)
    {
        col.enabled = false; // Prevent re-triggering during launch sequence

        // Temporarily disable input + freeze physics
        if (controller != null)
            controller.EnableInput(false);

        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Snap player onto the flower before launching
        rb.position = transform.position;

        // Hold the player for dramatic lift-up
        yield return new WaitForSeconds(holdTime);

        // --- SAFETY CHECK ---
        // If player moved significantly (block carried away), cancel launch
        float distanceMoved = Vector3.Distance(rb.position, this.gameObject.transform.position);
        if (distanceMoved > 0.1f) // small tolerance
        {
            // Block moved (e.g., picked up), do nothing
            yield break;
        }

        // Launch player vertically
        rb.isKinematic = false;         
        rb.linearVelocity = new Vector3(
            0f,
            launchForce,
            0f
        );

        // Wait until upward momentum stops (peak of jump)
        while (rb.linearVelocity.y > 0)
        {
            yield return null;
        }

        // Re-enable collider for future triggers
        col.enabled = true; // Re-enable collider so flower works again

        // Re-enable player input
        if (controller != null)
            controller.EnableInput(true);
    }
}
