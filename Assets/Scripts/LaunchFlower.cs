using UnityEngine;
using System.Collections;

public class LaunchFlower : MonoBehaviour
{
    [Header("Launch Settings")]
    public float holdTime = 1f;       // How long the player is held
    public float launchForce = 15f;   // Upward velocity applied to player
    public string exclude;
    private Collider col;

    private void Start()
    {
        col = GetComponent<Collider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        //if (other.CompareTag(playerTag))
        //{
        //    Debug.Log("Entered Flower");
        //    NemuPlayerController playerController = other.GetComponent<NemuPlayerController>();
        //    Rigidbody playerRb = other.GetComponent<Rigidbody>();

        //    if (playerController != null && playerRb != null)
        //    {
        //        StartCoroutine(LaunchPlayer(playerController, playerRb));
        //    }
        //}

        if (other.CompareTag("Enemy"))
        {
            return;
        }


            if (exclude != string.Empty) if (other.CompareTag(exclude)) return;
            Debug.Log("Entered Flower");
            NemuPlayerController playerController = other.GetComponent<NemuPlayerController>();
            Rigidbody playerRb = other.GetComponent<Rigidbody>();

            if (playerRb != null)
            {
                if (playerController != null)
                    playerController.StopClimbing();
                StartCoroutine(LaunchPlayer(playerController, playerRb));
            }
        
    }

    private IEnumerator LaunchPlayer(NemuPlayerController controller, Rigidbody rb)
    {
        col.enabled = false;
        // Disable movement and jumping
        if (controller != null)
            controller.EnableInput(false);
        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = transform.position;

        // Hold player for holdTime seconds
        yield return new WaitForSeconds(holdTime);

        // Check if Block is still in roughly the same position
        float distanceMoved = Vector3.Distance(rb.position, this.gameObject.transform.position);
        if (distanceMoved > 0.1f) // small tolerance
        {
            // Block moved (e.g., picked up), do nothing
            yield break;
        }

        // Launch player vertically
        rb.isKinematic = false;                // re-enable physics
        rb.linearVelocity = new Vector3(
            0f,
            launchForce,
            0f
        );

        // Wait until the player reaches the peak of their jump
        while (rb.linearVelocity.y > 0)
        {
            yield return null;
        }

        col.enabled = true;

        // Re-enable movement and jumping
        if (controller != null)
            controller.EnableInput(true);
    }
}
