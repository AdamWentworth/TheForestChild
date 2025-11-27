using UnityEngine;

public class EnemyHitbox : MonoBehaviour
{
    [Header("Knockback Settings")]
    private float contactKnockbackForce = 6f;
    private float contactStunDuration = 0.5f;
    private float contactCooldown = 1f;
    private float verticalKnockbackMultiplier = 0.5f;

    private float lastContact = 0f;

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player") && Time.time >= lastContact + contactCooldown)
        {
            NemuPlayerController playerController = other.GetComponent<NemuPlayerController>();
            if (playerController != null && !playerController.IsStunned())
            {
                Vector3 knockbackDirection = (other.transform.position - transform.position).normalized;
                knockbackDirection.y = verticalKnockbackMultiplier;
                knockbackDirection = knockbackDirection.normalized;

                playerController.ApplyKnockback(knockbackDirection, contactKnockbackForce, contactStunDuration);

                lastContact = Time.time;
                Debug.Log("Player hit by enemy! Applying knockback and stun.");
            }
        }
    }
}
