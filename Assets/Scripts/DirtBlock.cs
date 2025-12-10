// DirtBlock.cs
// Handles dirt-block behavior: seeding, snapping, adjacency detection,
// line-matching (3+ connected seeded blocks), and waterway blocking.

using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class DirtBlock : MonoBehaviour
{
    private BlockDetector detector; // Detects nearby dirt blocks
    private Rigidbody rb;           // Physics
    private bool wasMoving = false; // Track movement, detect "stopped"
    private Renderer rend;          // Visual coloring
    public BlockSnap snapHelper;    // Assigned when snapped by a snapper

    [Header("Dirt Properties")]
    public bool seeded = false;     // Whether this block has been seeded
    public bool immovable = false;  // Whether this block can be moved or picked up

    private void Awake()
    {
        detector = GetComponent<BlockDetector>();
        detector.SetTargetTag("Dirt");  // Only detect other dirt blocks

        rb = GetComponent<Rigidbody>();
        rend = GetComponent<Renderer>();

        // Immovable blocks do not simulate physics but still block movement
        if (immovable && rb != null)
        {
            rb.isKinematic = true;
            rb.detectCollisions = true;
        }
    }

    private void Start()
    {
        // Allow physics to initialize before checking neighbors
        StartCoroutine(DelayedInitialCheck());
    }

    private IEnumerator DelayedInitialCheck()
    {
        yield return null;
        // Detect any seeded neighbors touching the block at scene start
        CheckForSeededLine();
    }

    // -------------------------
    // Waterway Blocking Logic
    // -------------------------
    private void OnTriggerEnter(Collider other)
    {
        Waterway water = other.GetComponent<Waterway>();

        // Leaf platforms never interact with dirt logic
        LeafPlatform leaf = other.GetComponent<LeafPlatform>();
        if (leaf != null)
        {
            return;
        }
        if (water != null)
        {
            // If dirt is physically ABOVE the waterway, it blocks the flow
            if (transform.position.y > other.transform.position.y)
            {
                water.BlockWithDirt();
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Waterway water = other.GetComponent<Waterway>();
        LeafPlatform leaf = other.GetComponent<LeafPlatform>();
        if (leaf != null)
        {
            return;
        }
        if (water != null)
        {
            water.ResetToWater();
        }
    }

    private void OnDestroy()
    {
        // If a dirt block blocking a waterway is removed, reset nearby waterways
        foreach (var block in detector.GetNearbyBlocks())
        {
            if (block == null) continue;
            Waterway water = block.GetComponent<Waterway>();
            if (water != null)
            {
                water.ResetToWater();
            }
        }
    }

    // -------------------------
    // Movement + Seeding Logic
    // -------------------------
    private void Update()
    {
        // Visual color feedback
        if (rend != null)
        {
            rend.material.color = seeded 
                ? new Color(0f, 0.4f, 0f) // Green-ish
                : Color.Lerp(new Color(0.4f, 0.25f, 0f), Color.white, 0.2f); // Brown-ish
        }
        if (rb == null || !seeded) return;

        // Detect when the block stops moving
        bool isMoving = rb.linearVelocity.sqrMagnitude > 0.01f;

        if (wasMoving && !isMoving)
        {
            OnStoppedMoving();
        }

        wasMoving = isMoving;
    }

    private void OnStoppedMoving()
    {
        // Check line for THIS block
        CheckForSeededLine();

        // Check nearby seeded neighbors too
        foreach (var block in detector.GetNearbyBlocks())
        {
            DirtBlock neighbor = block.GetComponent<DirtBlock>();
            if (neighbor != null && neighbor.seeded)
            {
                neighbor.CheckForSeededLine();
            }
        }
    }

    // -------------------------
    // Seeding
    // -------------------------
    public void Seed()
    {
        if (seeded) return;
        seeded = true;
        StartCoroutine(DelayedSeedCheck());
    }

    private IEnumerator DelayedSeedCheck()
    {
        yield return new WaitForSeconds(0.05f);
        CheckForSeededLine();
    }

    // -------------------------
    // Line-Matching Logic
    // -------------------------
    private void CheckForSeededLine()
    {
        if (!seeded) return;

        HashSet<DirtBlock> connected = new HashSet<DirtBlock>();
        CollectConnectedSeededBlocks(this, connected);

        if (connected.Count >= 3)
        {
            Debug.Log($"Match found with {connected.Count} blocks!");
            foreach (var block in connected)
            {
                // Destroy blocks
                Destroy(block.gameObject);

                // Destroy associated snap helper if any
                if (block.snapHelper != null)
                {
                    Destroy(block.snapHelper.gameObject);
                }
            }
        }
    }

    /// Recursively collect all adjacent seeded dirt blocks (6-directional)
    private void CollectConnectedSeededBlocks(DirtBlock block, HashSet<DirtBlock> collected)
    {
        if (block == null || collected.Contains(block) || !block.seeded) return;

        collected.Add(block);

        foreach (var neighborObj in block.detector.GetNearbyBlocks())
        {
            DirtBlock neighbor = neighborObj.GetComponent<DirtBlock>();
            if (neighbor == null || !neighbor.seeded) continue;

            Vector3 a = block.transform.position;
            Vector3 b = neighbor.transform.position;
            Vector3 diff = b - a;

            // Only accept if spatially adjacent (grid-ish)
            if (IsAdjacent(block.transform, neighbor.transform))
            {
                CollectConnectedSeededBlocks(neighbor, collected);
            }
        }
    }

    /// Grid-based adjacency (+-X, +-Y, +-Z)
    private bool IsAdjacent(Transform block, Transform neighbor)
    {
        float epsilon = 0.3f;

        // Calculate the world-space difference
        Vector3 diffWorld = neighbor.position - block.position;

        // Convert to local-space of reference block
        Vector3 diffLocal = block.InverseTransformDirection(diffWorld);

        // Expected spacing (average block size)
        float blockScale = Mathf.Max(block.localScale.x, block.localScale.y, block.localScale.z);
        float neighborScale = Mathf.Max(neighbor.localScale.x, neighbor.localScale.y, neighbor.localScale.z);
        float expected = (blockScale + neighborScale) * 0.5f;

        // Stabilize values (avoid float insanity)
        diffLocal = new Vector3(
            Mathf.Round(diffLocal.x * 1000f) / 1000f,
            Mathf.Round(diffLocal.y * 1000f) / 1000f,
            Mathf.Round(diffLocal.z * 1000f) / 1000f
        );

        // Check if neighbor lies exactly 1 block away in any axis
        bool adjacentXPos = Mathf.Abs(diffLocal.x - expected) < epsilon && Mathf.Abs(diffLocal.y) < epsilon && Mathf.Abs(diffLocal.z) < epsilon;
        bool adjacentXNeg = Mathf.Abs(diffLocal.x + expected) < epsilon && Mathf.Abs(diffLocal.y) < epsilon && Mathf.Abs(diffLocal.z) < epsilon;
        bool adjacentYPos = Mathf.Abs(diffLocal.y - expected) < epsilon && Mathf.Abs(diffLocal.x) < epsilon && Mathf.Abs(diffLocal.z) < epsilon;
        bool adjacentYNeg = Mathf.Abs(diffLocal.y + expected) < epsilon && Mathf.Abs(diffLocal.x) < epsilon && Mathf.Abs(diffLocal.z) < epsilon;
        bool adjacentZPos = Mathf.Abs(diffLocal.z - expected) < epsilon && Mathf.Abs(diffLocal.x) < epsilon && Mathf.Abs(diffLocal.y) < epsilon;
        bool adjacentZNeg = Mathf.Abs(diffLocal.z + expected) < epsilon && Mathf.Abs(diffLocal.x) < epsilon && Mathf.Abs(diffLocal.y) < epsilon;

        bool isAdjacent = adjacentXPos || adjacentXNeg || adjacentYPos || adjacentYNeg || adjacentZPos || adjacentZNeg;

        return isAdjacent;
    }

    // -------------------------
    // Snapping
    // -------------------------
    public void SnapTo(Vector3 position)
    {
        if (immovable) return;

        transform.position = position;
        transform.rotation = Quaternion.identity;

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Treat snapping as “movement stopped”
        StartCoroutine(DelayedStoppedMoving());
        Debug.Log($"{name} snapped to position {position}");
    }

    private IEnumerator DelayedStoppedMoving()
    {
        yield return new WaitForSeconds(0.05f);
        OnStoppedMoving();
    }

    // Seed blocks when hit by Seed objects
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Seed"))
        {
            Seed();
        }
    }
}
