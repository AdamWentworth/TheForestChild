using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;

/// <summary>
/// Controls vignette visual effects for player damage, healing, and low-health pulsing.
/// </summary>
public class PlayerVignetteFX : MonoBehaviour
{
    #region Volume & Component References
    [Header("Auto-Assigned Global Volume")]
    public Volume globalVolume;            // Global volume containing Vignette override
    private Vignette vignette;             // Reference to the Vignette override
    #endregion

    #region Damage Settings
    [Header("Damage Settings")]
    public Color damageColor = new Color(0.65f, 0.28f, 0.1f); // Earthy orange/brown
    public float damageFlashIntensity = 0.55f;
    public float damageDuration = 0.35f;
    #endregion

    #region Heal Settings
    [Header("Heal Settings")]
    public Color healColor = new Color(0.2f, 0.7f, 0.2f);     // Soft forest green
    public float healIntensity = 0.45f;
    public float healDuration = 0.45f;
    #endregion

    #region Low Health Pulse
    [Header("Low Health Pulse")]
    public bool enableLowHealthPulse = true;
    public float lowHealthThreshold = 0.5f;                  // Health % to start pulsing
    public float pulseSpeed = 2f;
    public float pulseIntensity = 0.35f;

    private bool pulsing = false;
    #endregion

    #region Runtime Variables
    private Coroutine vignetteRoutine;      // Currently running flash coroutine
    #endregion

    #region Unity Callbacks
    private void Start()
    {
        // Get Vignette reference from the global volume
        if (!globalVolume.profile.TryGet(out vignette))
        {
            Debug.LogError("❌ Global Volume has no Vignette override! Add one in the Volume profile.");
        }

        vignette.intensity.value = 0f; // Start fully transparent
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Play a quick flash effect when player takes damage.
    /// </summary>
    public void PlayDamageFlash()
    {
        if (vignetteRoutine != null) StopCoroutine(vignetteRoutine);
        vignetteRoutine = StartCoroutine(DamageFlashRoutine());
    }

    /// <summary>
    /// Play a quick flash effect when player heals.
    /// </summary>
    public void PlayHealFlash()
    {
        if (vignetteRoutine != null) StopCoroutine(vignetteRoutine);
        vignetteRoutine = StartCoroutine(HealFlashRoutine());
    }

    /// <summary>
    /// Enable or disable low-health pulsing based on current health percentage.
    /// </summary>
    public void UpdateLowHealth(float healthPercent)
    {
        if (!enableLowHealthPulse) return;

        bool shouldPulse = healthPercent <= lowHealthThreshold;
        if (shouldPulse && !pulsing)
            StartCoroutine(LowHealthPulseRoutine());

        if (!shouldPulse && pulsing)
        {
            pulsing = false;
            vignette.intensity.value = 0f;
        }
    }
    #endregion

    #region Coroutines
    private IEnumerator DamageFlashRoutine()
    {
        vignette.color.value = damageColor;

        float t = 0f;
        while (t < damageDuration)
        {
            float a = Mathf.Sin((t / damageDuration) * Mathf.PI);
            vignette.intensity.value = a * damageFlashIntensity;
            t += Time.deltaTime;
            yield return null;
        }

        vignette.intensity.value = 0f;
    }

    private IEnumerator HealFlashRoutine()
    {
        vignette.color.value = healColor;

        float t = 0f;
        while (t < healDuration)
        {
            float a = Mathf.Sin((t / healDuration) * Mathf.PI);
            vignette.intensity.value = a * healIntensity;
            t += Time.deltaTime;
            yield return null;
        }

        vignette.intensity.value = 0f;
    }

    private IEnumerator LowHealthPulseRoutine()
    {
        pulsing = true;
        vignette.color.value = damageColor; // Low-health color

        while (pulsing)
        {
            vignette.intensity.value =
                (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f * pulseIntensity;
            yield return null;
        }

        vignette.intensity.value = 0f;
    }
    #endregion
}
