using UnityEngine;
using System.Collections;

public class Cobweb : MonoBehaviour
{
    [Header("Fire Burn Settings")]
    public ParticleSystem fireEffect; // flame particle 
    public ParticleSystem smokeEffect; // smoke particle 
    public float burnDuration = 2f;     // time before cobweb is destroyed
    public float fadeDuration = 1.5f;   // how long the fade-out lasts
    public string damageTag = "FireSeed";

    private bool isBurning = false;
    private Renderer cobwebRenderer;
    private Material cobwebMaterial;
    private Color originalColor;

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

    private void OnTriggerEnter(Collider other)
    {
        if (isBurning) return;

        if (other.CompareTag(damageTag))
        {
            StartCoroutine(BurnAway());
        }
    }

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
