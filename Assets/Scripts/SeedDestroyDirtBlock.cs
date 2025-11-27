using UnityEngine;

/// <summary>
/// Attach to a DirtBlock that should disappear when seeded.
/// No changes to DirtBlock / NemuPlayerController / ThrowSeed needed.
/// </summary>
[RequireComponent(typeof(DirtBlock))]
public class SeedDestroyDirtBlock : MonoBehaviour
{
    [Tooltip("Destroy the block the first time it becomes seeded.")]
    public bool destroyOnFirstSeed = true;

    [Tooltip("Force this dirt block to be immovable so the player cannot pick it up.")]
    public bool forceImmovable = true;

    [Tooltip("Radius used to find overlapping Waterway tiles just before destruction.")]
    public float waterCheckRadius = 0.6f;

    private DirtBlock dirt;
    private bool hasHandledSeed;

    private void Awake()
    {
        dirt = GetComponent<DirtBlock>();

        if (forceImmovable)
        {
            // This makes NemuPlayerController.HandleInteract skip this block
            dirt.immovable = true;
        }
    }

    private void Update()
    {
        if (!destroyOnFirstSeed || hasHandledSeed)
            return;

        // DirtBlock.Seed() sets dirt.seeded = true when a seed hits it
        if (dirt.seeded)
        {
            hasHandledSeed = true;
            ClearWaterUnderMe();
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Optionally make sure any Waterway directly under this block is unblocked
    /// right before we destroy the block.
    /// </summary>
    private void ClearWaterUnderMe()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, waterCheckRadius);
        foreach (Collider hit in hits)
        {
            var waterway = hit.GetComponent<Waterway>();
            if (waterway == null)
                continue;

            // Only unblock if we are above it, same logic as DirtBlock.OnTriggerEnter
            if (transform.position.y > waterway.transform.position.y)
            {
                waterway.ResetToWater();
            }
        }
    }
}
