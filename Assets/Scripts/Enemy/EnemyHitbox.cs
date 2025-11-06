using UnityEngine;

public class EnemyHitbox : MonoBehaviour
{
    [Header("Knockback Settings")]
    public float contactKnockbackForce = 6f;
    public float contactStunDuration = 0.5f;
    public float contactCooldown = 1f;
    public float verticalKnockbackMultiplier = 0.3f;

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
