using UnityEngine;

public class BlockSnap : MonoBehaviour
{
    [Header("Snap Settings")]
    public Transform snapPoint; // position where blocks should snap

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

        Vector3 targetPos = snapPoint != null ? snapPoint.position : transform.position;
        dirt.snapHelper = this; // from BlockSnap script
        dirt.SnapTo(targetPos);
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
