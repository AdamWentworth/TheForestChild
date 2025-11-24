using UnityEngine;

public class ChargeEffectController : MonoBehaviour
{
    [SerializeField] private ParticleSystem chargeParticles;
    [SerializeField] private ParticleSystem leafRightParticles;
    private ParticleSystem.MainModule main;
    private ParticleSystem.EmissionModule emission;
    private Material chargeMaterial;

    [SerializeField] private Renderer chargeRenderer;
    [SerializeField] private Color normalSeedColor = Color.cyan;
    [SerializeField] private Color fireSeedColor = new Color(1f, 0.3f, 0f); // orange-red

    private const float baseEmission = 5f;
    private const float baseSize = 0.1f;
    private readonly Color baseColor = Color.cyan;

    private void Awake()
    {
        if (chargeParticles == null)
            chargeParticles = GetComponent<ParticleSystem>();

        if (chargeRenderer == null)
            chargeRenderer = GetComponentInChildren<Renderer>();

        if (chargeRenderer != null)
            chargeMaterial = chargeRenderer.material;

        main = chargeParticles.main;
        emission = chargeParticles.emission;
    }

    public void Play()
    {
        if (!chargeParticles.isPlaying)
        {
            main.startSize = 1f;
            chargeParticles.Play();
            if (leafRightParticles != null) leafRightParticles.Play();
        }
    }

    public void Stop()
    {
        if (chargeParticles.isPlaying)
        {
            chargeParticles.Stop();
        }
    }


    public void FullyCharged()
    {
        main.startSize = 4f;
    }

    public void SetSeedType(SeedType seedType)
    {
        Color newColor = (seedType == SeedType.Fire) ? fireSeedColor : normalSeedColor;

        if (chargeMaterial != null)
            chargeMaterial.SetColor("_Color", newColor);
    }
}
