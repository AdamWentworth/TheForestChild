using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class PlayerVignetteFX : MonoBehaviour
{
    [Header("Auto-Assigned Global Volume")]
    public Volume globalVolume;

    private Vignette vignette;

    [Header("Damage Settings")]
    public Color damageColor = new Color(0.65f, 0.28f, 0.1f); // earthy orange/brown
    public float damageFlashIntensity = 0.55f;
    public float damageDuration = 0.35f;

    [Header("Heal Settings")]
    public Color healColor = new Color(0.2f, 0.7f, 0.2f); // soft forest green
    public float healIntensity = 0.45f;
    public float healDuration = 0.45f;

    [Header("Low Health Pulse")]
    public bool enableLowHealthPulse = true;
    public float lowHealthThreshold = 0.5f;
    public float pulseSpeed = 2f;
    public float pulseIntensity = 0.35f;

    private Coroutine vignetteRoutine;
    private bool pulsing = false;

    void Start()
    {

        // Get Vignette reference
        if (!globalVolume.profile.TryGet(out vignette))
        {
            Debug.LogError("❌ Global Volume has no Vignette override! Add one in the Volume profile.");
        }

        vignette.intensity.value = 0;
    }

    // -------------------------
    //  PUBLIC EVENTS
    // -------------------------

    public void PlayDamageFlash()
    {
        if (vignetteRoutine != null) StopCoroutine(vignetteRoutine);
        vignetteRoutine = StartCoroutine(DamageFlashRoutine());
    }

    public void PlayHealFlash()
    {
        if (vignetteRoutine != null) StopCoroutine(vignetteRoutine);
        vignetteRoutine = StartCoroutine(HealFlashRoutine());
    }

    public void UpdateLowHealth(float healthPercent)
    {
        if (!enableLowHealthPulse) return;

        bool shouldPulse = healthPercent <= lowHealthThreshold;
        if (shouldPulse && !pulsing)
            StartCoroutine(LowHealthPulseRoutine());

        if (!shouldPulse && pulsing)
        {
            pulsing = false;
            vignette.intensity.value = 0;
        }
    }

    // -------------------------
    //  ROUTINES
    // -------------------------

    private IEnumerator DamageFlashRoutine()
    {
        vignette.color.value = damageColor;

        float t = 0;
        while (t < damageDuration)
        {
            float a = Mathf.Sin((t / damageDuration) * Mathf.PI);
            vignette.intensity.value = a * damageFlashIntensity;
            t += Time.deltaTime;
            yield return null;
        }

        vignette.intensity.value = 0;
    }

    private IEnumerator HealFlashRoutine()
    {
        vignette.color.value = healColor;

        float t = 0;
        while (t < healDuration)
        {
            float a = Mathf.Sin((t / healDuration) * Mathf.PI);
            vignette.intensity.value = a * healIntensity;
            t += Time.deltaTime;
            yield return null;
        }

        vignette.intensity.value = 0;
    }

    private IEnumerator LowHealthPulseRoutine()
    {
        pulsing = true;
        vignette.color.value = damageColor; // earthy tired color

        while (pulsing)
        {
            vignette.intensity.value =
                (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f * pulseIntensity;

            yield return null;
        }

        vignette.intensity.value = 0;
    }
}
