using UnityEngine;
using System.Collections;

public class LaunchFlower : MonoBehaviour
{
    [Header("Launch Settings")]
    public float holdTime = 1f;       // How long the player is held
    public float launchForce = 15f;   // Upward velocity applied to player
    public string playerTag = "Player";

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
        // Disable movement and jumping
        if (controller != null)
            controller.EnableInput(false);
        //rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.position = transform.position;

        // Hold player for holdTime seconds
        yield return new WaitForSeconds(holdTime);

        // Launch player vertically
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, launchForce, rb.linearVelocity.z);

        // Wait until the player reaches the peak of their jump
        while (rb.linearVelocity.y > 0)
        {
            yield return null;
        }

        // Re-enable movement and jumping
        if (controller != null)
            controller.EnableInput(true);
    }
}
