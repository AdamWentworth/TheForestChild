using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    public float health = 3f;
    public float maxHealth = 3f;
    public float delay = 3f;
    private Rigidbody rb;
    public Animator anim;
    public ParticleSystem heal;

    [Header("Invincibility Frames")]
    public float iFrameDuration = 2f;
    public bool isInvincible = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        AbilityUIManager.AbilityInstance.UpdateHealthUI(health);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("Enemy"))
        {
            DamagePlayer();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Enemy"))
        {
            DamagePlayer();
        }
    }

    public void HealPlayer(float amount = 1f)
    {
        health += amount;
        var vignetteFX = GetComponent<PlayerVignetteFX>();
        vignetteFX.PlayHealFlash();
        vignetteFX.UpdateLowHealth(health / maxHealth);

        AbilityUIManager.AbilityInstance.UpdateHealthUI(health);
        Debug.Log("Player Health: " + health);

        if (heal != null)
            heal.Play();

    }

    // -------------------- DAMAGE / DEATH --------------------
    public void DamagePlayer(float amount = 1f)
    {
        if (isInvincible) return; // Ignore damage during i-frames

        health -= amount;
        var vignetteFX = GetComponent<PlayerVignetteFX>();
        vignetteFX.PlayDamageFlash();
        vignetteFX.UpdateLowHealth(health / 3f);

        AbilityUIManager.AbilityInstance.UpdateHealthUI(health);
        Debug.Log("Player Health: " + health);

        if (!anim.GetBool("isDead"))
            anim.SetTrigger("hurt");

        if (health <= 0)
        {
            StartCoroutine(Die());
        }
        else
        {
            StartCoroutine(HandleIFrames());
        }
    }

    private IEnumerator HandleIFrames()
    {
        isInvincible = true;

        // Optional: add visual feedback, e.g., blinking
        float blinkInterval = 0.1f;
        SpriteRenderer sr = GetComponent<SpriteRenderer>(); // if 2D
        MeshRenderer mr = GetComponent<MeshRenderer>(); // if 3D

        float elapsed = 0f;
        while (elapsed < iFrameDuration)
        {
            elapsed += blinkInterval;

            if (sr != null) sr.enabled = !sr.enabled;
            if (mr != null) mr.enabled = !mr.enabled;

            yield return new WaitForSeconds(blinkInterval);
        }

        if (sr != null) sr.enabled = true;
        if (mr != null) mr.enabled = true;

        isInvincible = false;
    }

    private IEnumerator Die()
    {
        if (GetComponent<NemuPlayerController>() != null)
        {
            GetComponent<NemuPlayerController>().isStunned = true;
        }
  
        anim.SetBool("isDead", true);
        rb.linearVelocity = Vector3.zero;

        yield return new WaitForSeconds(delay);

        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }
}
