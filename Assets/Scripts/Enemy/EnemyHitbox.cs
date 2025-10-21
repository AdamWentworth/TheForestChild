using UnityEngine;

public class EnemyHitbox : MonoBehaviour
{
    public float contactKnockbackForce = 6f;
    public float contactStunDuration = 0.5f;
    public float contactCooldown = 1f;

    private float lastContact = 0f;

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player") && Time.time >= lastContact + contactCooldown)
        {
            Vector3 knockbackDirection = (other.gameObject.transform.position - transform.position).normalized;
            Rigidbody playerRb = other.GetComponent<Rigidbody>();
            playerRb.AddForce(Vector3.up * 10f, ForceMode.Impulse);

            lastContact = Time.time;
            Debug.Log("Player hit by enemy!");
        }
    }
}
