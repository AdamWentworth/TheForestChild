using UnityEngine;
using System.Collections;

/// <summary>
/// Handles cobweb behavior when interacting with fire-based attacks.
/// Plays fire and smoke effects, fades out the cobweb, and destroys it.
/// </summary>
public class Cobweb : MonoBehaviour
{
    [Header("Fire Burn Settings")]
    /*
     * Particle Systems & Burn Settings:
     * - fireEffect: Flame particle system to play when burning.
     * - smokeEffect: Smoke particle system to play when burning.
     * - burnDuration: Time before cobweb starts fading out.
     * - fadeDuration: Duration of fade-out effect.
     * - damageTag: Tag that triggers burning (e.g., "FireSeed").
     */
    public ParticleSystem fireEffect; // flame particle 
    public ParticleSystem smokeEffect; // smoke particle 
    public float burnDuration = 2f;     // time before cobweb is destroyed
    public float fadeDuration = 1.5f;   // how long the fade-out lasts
    public string damageTag = "FireSeed";

    [Header("Internal State")]
    /*
     * Internal state and references:
     * - isBurning: Tracks if the cobweb is currently burning.
     * - cobwebRenderer: Renderer component of the cobweb.
     * - cobwebMaterial: Material instance for controlling color/fade.
     * - originalColor: Original color of the material for fade calculations.
     */
    private bool isBurning = false;
    private Renderer cobwebRenderer;
    private Material cobwebMaterial;
    private Color originalColor;

    /// <summary>
    /// Initialize renderer and material references.
    /// </summary>
    private void Start()
    {
        cobwebRenderer = GetComponent<Renderer>();

        // Get a copy of the material so we don’t edit the shared one
        if (cobwebRenderer != null)
        {
            cobwebMaterial = cobwebRenderer.material;
            originalColor = cobwebMaterial.color;
        }
    }

    /// <summary>
    /// Trigger burn sequence when an object with the damage tag enters.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (isBurning) return;

        if (other.CompareTag(damageTag))
        {
            StartCoroutine(BurnAway());
        }
    }

    /// <summary>
    /// Handles the burn sequence: particles, fade, and destruction.
    /// </summary>
    private IEnumerator BurnAway()
    {
        isBurning = true;

        // 🔥 Turn on fire particles
        if (fireEffect != null)
            fireEffect.Play();

        if (smokeEffect != null)
            smokeEffect.Play();

        // Optional: delay before fading starts (simulate burning)
        yield return new WaitForSeconds(burnDuration * 0.3f);

        // Start fade-out
        yield return StartCoroutine(FadeOut());

        if (BossVolumeLightManager.Instance != null)
        {
            BossVolumeLightManager.Instance.ActivateLight();
        }
        else
        {
            Debug.Log("Instance not in this scene");
        }


            Destroy(gameObject);
    }

    /// <summary>
    /// Gradually fades the cobweb's material alpha to 0 over fadeDuration.
    /// </summary>
    private IEnumerator FadeOut()
    {
        if (cobwebMaterial == null) yield break;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            Color newColor = originalColor;
            newColor.a = alpha;
            cobwebMaterial.color = newColor;
            yield return null;
        }

        // Ensure fully transparent at the end
        Color finalColor = originalColor;
        finalColor.a = 0f;
        cobwebMaterial.color = finalColor;
    }
}
