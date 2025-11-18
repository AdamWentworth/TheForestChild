using UnityEngine;
using System.Collections;

public class GrowPlant : MonoBehaviour
{
    private enum PlantType
    {
        Plant,
        Beanstalk
    }

    public enum PlantState
    {
        Ready,      // can be triggered
        Growing,    // currently animating
        Finished    // cannot be triggered again
    }

    [SerializeField]
    [Tooltip("Type determines the animation that will play when interacting with this object")]
    private PlantType type;

    [SerializeField]
    public PlantState state = PlantState.Ready;

    [Header("Growth Settings")]
    public float growthDuration = 1.2f;
    public AnimationCurve growthCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public ParticleSystem growParticles;
    public Soil soil;

    public void Interact()
    {
        // Block re-trigger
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

    private void GrowSmallPlant()
    {
        Debug.Log($"🌱 Growing small plant: {name}");
        // play animation
        // scale up
        // particle effects
        StartCoroutine(PlayGrowthAnimation());
    }

    private void GrowLargeBeanstalk()
    {
        Debug.Log($"🌿 Growing LARGE beanstalk: {name}");
        // play big animation
        // raise beanstalk into the sky
        // enable climbable colliders, etc.
        if (growParticles != null)
            growParticles.Play();
        if (soil != null)
            soil.Seed();
    }


    /// <summary>
    /// Smoothly grows the plant from zero scale.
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
}
