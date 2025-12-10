using UnityEngine;
using System.Collections;

/// <summary>
/// Handles growth of plants or beanstalks when interacted with.
/// Plays animations, particle effects, and triggers soil/seed events.
/// </summary>
public class GrowPlant : MonoBehaviour
{
    #region Enums
    // Determines the type of plant for growth animation logic
    private enum PlantType
    {
        Plant,      // Small plant
        Beanstalk   // Large beanstalk
    }

    // Tracks the current growth state of the plant
    public enum PlantState
    {
        Ready,      // Can be triggered to grow
        Growing,    // Currently animating growth
        Finished    // Fully grown; cannot be triggered again
    }
    #endregion

    #region Serialized Fields
    [SerializeField, Tooltip("Type determines the animation that will play when interacting with this object")]
    private PlantType type;  // Internal type of this plant

    [SerializeField]
    public PlantState state = PlantState.Ready; // Current growth state

    [Header("Growth Settings")]
    public float growthDuration = 1.2f;                   // Duration of the growth animation
    public AnimationCurve growthCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // Smooth growth curve
    public ParticleSystem growParticles;                 // Particle system to play during growth
    public Soil soil;                                    // Optional soil object to trigger seed events
    #endregion

    #region Public Methods
    /// <summary>
    /// Interacts with the plant to start growth.
    /// </summary>
    public void Interact()
    {
        // Prevent retriggering if not ready
        if (state != PlantState.Ready)
            return;

        state = PlantState.Growing;

        switch (type)
        {
            case PlantType.Plant:
                GrowSmallPlant();
                break;

            case PlantType.Beanstalk:
                GrowLargeBeanstalk();
                break;
        }
    }
    #endregion

    #region Private Methods
    /// <summary>
    /// Handles growth logic for small plants.
    /// </summary>
    private void GrowSmallPlant()
    {
        Debug.Log($"🌱 Growing small plant: {name}");
        // Play growth animation
        StartCoroutine(PlayGrowthAnimation());
    }

    /// <summary>
    /// Handles growth logic for large beanstalks.
    /// </summary>
    private void GrowLargeBeanstalk()
    {
        Debug.Log($"🌿 Growing LARGE beanstalk: {name}");

        if (growParticles != null)
            growParticles.Play();

        // Notify soil that seed has grown
        if (soil != null)
            soil.Seed();

        // Additional beanstalk logic: enable climbable colliders, animations, etc.
    }
    #endregion

    #region Coroutines
    /// <summary>
    /// Smoothly scales the plant from current size to a larger size.
    /// Plays particles during growth.
    /// </summary>
    public IEnumerator PlayGrowthAnimation()
    {
        state = PlantState.Growing;

        Vector3 start = transform.localScale;
        Vector3 end = start * 1.5f;

        float t = 0f;

        if (growParticles != null)
            growParticles.Play();

        while (t < growthDuration)
        {
            t += Time.deltaTime;
            float curveValue = growthCurve.Evaluate(t / growthDuration);

            transform.localScale = Vector3.LerpUnclamped(start, end, curveValue);
            yield return null;
        }

        transform.localScale = end;

        state = PlantState.Finished;
    }
    #endregion
}
