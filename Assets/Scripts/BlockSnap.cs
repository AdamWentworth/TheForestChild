// BlockSnap.cs

using UnityEngine;

public class BlockSnap : MonoBehaviour
{
    [Header("Snap Settings")]
    public Transform snapPoint; // position where blocks should snap
    public bool snapped = false;
    private GameObject heldBlock = null;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        DirtBlock dirt = other.GetComponent<DirtBlock>();
        if (dirt == null) return;

        // Only snap blocks that are not immovable
        if (dirt.immovable) return;

        // --- Determine snap position & rotation ---
        Vector3 targetPos = snapPoint != null ? snapPoint.position : transform.position;
        Quaternion targetRot = snapPoint != null ? snapPoint.rotation : transform.rotation;

        // --- Assign reference and snap ---
        dirt.snapHelper = this; // remember which snapper caught it
        dirt.SnapTo(targetPos);

        // --- Apply rotation as well ---
        dirt.transform.rotation = targetRot;
        snapped = true;
    }

    // Optional: allow releasing the block
    public void ReleaseBlock()
    {
        if (heldBlock == null) return;

        Rigidbody rb = heldBlock.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;

        heldBlock = null;
    }
}
