using UnityEngine;

/// <summary>
/// Automatically destroys the GameObject after its ParticleSystem has finished playing.
/// </summary>
public class DestroyAfterParticles : MonoBehaviour
{
    [Header("Particle System Reference")]
    private ParticleSystem ps; // The ParticleSystem attached to this GameObject

    /// <summary>
    /// Cache the ParticleSystem component on start.
    /// </summary>
    void Start()
    {
        ps = GetComponent<ParticleSystem>();
    }

    /// <summary>
    /// Check each frame if the particle system is done playing and destroy the GameObject.
    /// </summary>
    void Update()
    {
        // Ensure ParticleSystem exists and is no longer alive
        if (ps && !ps.IsAlive())
        {
            Destroy(gameObject);
        }
    }
}
