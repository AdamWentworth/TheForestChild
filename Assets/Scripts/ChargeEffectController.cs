using UnityEngine;

/// <summary>
/// Controls particle and visual effects for charging a seed.
/// Supports normal and fire seed types, particle scaling, and emission control.
/// </summary>
public class ChargeEffectController : MonoBehaviour
{
    [Header("Particle Systems")]
    /*
     * Particle Systems:
     * - chargeParticles: Primary particle system for the charging effect.
     * - leafRightParticles: Secondary particle system (e.g., leaves) played alongside charge effect.
     */
    [SerializeField] private ParticleSystem chargeParticles;
    [SerializeField] private ParticleSystem leafRightParticles;
    private ParticleSystem.MainModule main;

    [Header("Renderer & Material")]
    /*
     * Renderer & Material:
     * - chargeRenderer: Renderer whose material color changes based on the seed type.
     * - chargeMaterial: Material instance used to update particle color.
     */
    [SerializeField] private Renderer chargeRenderer;
    private Material chargeMaterial;

    [Header("Renderer & Material")]
    /*
     * Renderer & Material:
     * - chargeRenderer: Renderer whose material color changes based on the seed type.
     * - chargeMaterial: Material instance used to update particle color.
     */
    [SerializeField] private Color normalSeedColor = Color.cyan;
    [SerializeField] private Color fireSeedColor = new Color(1f, 0.3f, 0f); // orange-red

    // Base values for particle emission and size
    private const float baseEmission = 5f;
    private const float baseSize = 0.1f;
    private readonly Color baseColor = Color.cyan;

    /// <summary>
    /// Initializes references to particle system modules and renderer material.
    /// </summary>
    private void Awake()
    {
        if (chargeParticles == null)
            chargeParticles = GetComponent<ParticleSystem>();

        if (chargeRenderer == null)
            chargeRenderer = GetComponentInChildren<Renderer>();

        if (chargeRenderer != null)
            chargeMaterial = chargeRenderer.material;

        main = chargeParticles.main;
    }

    /// <summary>
    /// Initializes references to particle system modules and renderer material.
    /// </summary>
    public void Play()
    {
        if (!chargeParticles.isPlaying)
        {
            main.startSize = 1f;
            chargeParticles.Play();
            if (leafRightParticles != null) leafRightParticles.Play();
        }
    }

    /// <summary>
    /// Stops the charge particle effect.
    /// </summary>
    public void Stop()
    {
        if (chargeParticles.isPlaying)
        {
            chargeParticles.Stop();
        }
    }

    /// <summary>
    /// Sets the charge particle size to indicate a fully charged state.
    /// </summary>
    public void FullyCharged()
    {
        main.startSize = 4f;
    }

    /// <summary>
    /// Sets the visual color of the charge effect based on the seed type.
    /// </summary>
    public void SetSeedType(SeedType seedType)
    {
        Color newColor = (seedType == SeedType.Fire) ? fireSeedColor : normalSeedColor;

        if (chargeMaterial != null)
            chargeMaterial.SetColor("_Color", newColor);
    }
}
