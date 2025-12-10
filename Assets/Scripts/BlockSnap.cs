// BlockSnap.cs
//
// This component marks a position in the world where falling DirtBlock objects
// should automatically snap into place whenever they enter the trigger area.
// Useful for puzzle blocks, sockets, or grid-based placement.

using UnityEngine;

public class BlockSnap : MonoBehaviour
{
    [Header("Snap Settings")]
    public Transform snapPoint;             // The exact position & rotation the block should snap to.
    public bool snapped = false;            // True when a block has snapped into this snapper.
    private GameObject heldBlock = null;    // (Optional) reference if this snapper "holds" a block.

    private void Reset()
    {
        // Ensure the snapper’s collider works as a trigger.
        // Reset() runs when the component is first added in the editor.
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Check whether the entering object is a DirtBlock
        DirtBlock dirt = other.GetComponent<DirtBlock>();
        if (dirt == null) return;   // Not a dirt block, ignore

        // Ignore blocks that are marked immovable
        if (dirt.immovable) return;

        // Determine where the block will snap:
        // Prefer the optional snapPoint transform; otherwise use this object's transform.
        Vector3 targetPos = snapPoint != null ? snapPoint.position : transform.position;
        Quaternion targetRot = snapPoint != null ? snapPoint.rotation : transform.rotation;

        // Tell the DirtBlock which snapper grabbed it
        dirt.snapHelper = this;

        // Snap the block's position using the block’s internal method
        dirt.SnapTo(targetPos);

        // Also apply rotation
        dirt.transform.rotation = targetRot;

        // Mark that this snapper currently has a block snapped onto it
        snapped = true;
    }

    // Optional method: allows manually releasing a snapped block
    public void ReleaseBlock()
    {
        if (heldBlock == null) return;

        // Re-enable physics so the block can move again
        Rigidbody rb = heldBlock.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;

        heldBlock = null;
    }
}
