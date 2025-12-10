using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles player health, damage, healing, invincibility frames, and death/reload.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    #region Health Settings
    [Header("Health Settings")]
    public float health = 3f;             // Current player health
    public float maxHealth = 3f;          // Maximum health
    public float delay = 3f;              // Delay before respawn
    #endregion

    #region Components
    private Rigidbody rb;
    public Animator anim;
    public ParticleSystem heal;            // Particle effect on healing
    #endregion

    #region Invincibility
    [Header("Invincibility Frames")]
    public float iFrameDuration = 2f;      // Duration of i-frames after taking damage
    public bool isInvincible = false;      // True if player cannot be damaged
    #endregion

    #region Unity Callbacks
    private void Awake()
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
    #endregion

    #region Healing
    /// <summary>
    /// Heal the player by the specified amount.
    /// </summary>
    public void HealPlayer(float amount = 1f)
    {
        health = Mathf.Min(health + amount, maxHealth);

        var vignetteFX = GetComponent<PlayerVignetteFX>();
        vignetteFX.PlayHealFlash();
        vignetteFX.UpdateLowHealth(health / maxHealth);

        AbilityUIManager.AbilityInstance.UpdateHealthUI(health);
        Debug.Log("Player Health: " + health);

        if (heal != null)
            heal.Play();
    }
    #endregion

    #region Damage & Death
    /// <summary>
    /// Inflict damage to the player unless invincible.
    /// </summary>
    public void DamagePlayer(float amount = 1f)
    {
        if (isInvincible) return;

        health -= amount;

        var vignetteFX = GetComponent<PlayerVignetteFX>();
        vignetteFX.PlayDamageFlash();
        vignetteFX.UpdateLowHealth(health / maxHealth);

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

    /// <summary>
    /// Temporarily makes the player invincible after taking damage.
    /// </summary>
    private IEnumerator HandleIFrames()
    {
        isInvincible = true;

        float blinkInterval = 0.1f;
        SpriteRenderer sr = GetComponent<SpriteRenderer>(); // for 2D
        MeshRenderer mr = GetComponent<MeshRenderer>();     // for 3D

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

    /// <summary>
    /// Handles player death and scene reload.
    /// </summary>
    private IEnumerator Die()
    {
        var playerController = GetComponent<NemuPlayerController>();
        if (playerController != null)
        {
            playerController.isStunned = true;
        }

        anim.SetBool("isDead", true);
        rb.linearVelocity= Vector3.zero;

        yield return new WaitForSeconds(delay);

        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }
    #endregion
}
