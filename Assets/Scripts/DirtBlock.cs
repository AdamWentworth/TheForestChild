using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class DirtBlock : MonoBehaviour
{
    private BlockDetector detector;
    private Rigidbody rb;
    private bool wasMoving = false;
    private Renderer rend;

    [Header("Dirt Properties")]
    public bool seeded = false;
    public bool immovable = false; // NEW: cannot move or be picked up

    private void Awake()
    {
        detector = GetComponent<BlockDetector>();
        detector.SetTargetTag("Dirt");
        rb = GetComponent<Rigidbody>();
        rend = GetComponent<Renderer>();

        if (immovable && rb != null)
        {
            // Disable physics entirely
            rb.isKinematic = true;
            rb.detectCollisions = true; // keep collisions so it blocks movement
        }
    }

    private void Start()
    {
        StartCoroutine(DelayedInitialCheck());
    }

    private IEnumerator DelayedInitialCheck()
    {
        yield return null; // wait 1 frame
        // Add already-overlapping neighbors
        CheckForSeededLine();
    }

    private void OnTriggerEnter(Collider other)
    {
        Waterway water = other.GetComponent<Waterway>();
        if (water != null)
        {
            Vector3 blockPos = RoundToGrid(transform.position);
            Vector3 waterPos = RoundToGrid(other.transform.position);

            // Only block if above and roughly aligned in X/Z
            if (blockPos.y > waterPos.y && Mathf.Abs(blockPos.x - waterPos.x) < 0.1f && Mathf.Abs(blockPos.z - waterPos.z) < 0.1f)
            {
                water.BlockWithDirt();
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Waterway water = other.GetComponent<Waterway>();
        if (water != null)
        {
            Vector3 blockPos = RoundToGrid(transform.position);
            Vector3 waterPos = RoundToGrid(other.transform.position);

            if (Mathf.Abs(blockPos.x - waterPos.x) < 0.1f && Mathf.Abs(blockPos.z - waterPos.z) < 0.1f)
            {
                water.ResetToWater();
            }
        }
    }

    private void OnDestroy()
    {
        // When this dirt block is destroyed, check if it was blocking any waterways
        foreach (var block in detector.GetNearbyBlocks())
        {
            if (block == null) continue; // skip destroyed entries
            Waterway water = block.GetComponent<Waterway>();
            if (water != null)
            {
                water.ResetToWater();
            }
        }
    }


    private void Update()
    {
        // --- NEW: update color automatically when seeded ---
        if (rend != null)
        {
            rend.material.color = seeded ? new Color(0f, 0.4f, 0f) : Color.Lerp(new Color(0.4f, 0.25f, 0f), Color.white, 0.2f);
        }
        if (rb == null || !seeded) return;

        bool isMoving = rb.linearVelocity.sqrMagnitude > 0.01f;

        if (wasMoving && !isMoving)
        {
            // Just stopped moving
            OnStoppedMoving();
        }

        wasMoving = isMoving;
    }

    private void OnStoppedMoving()
    {
        // Check line for this block
        CheckForSeededLine();

        // Check nearby seeded blocks, in case moving this completed a line for them
        foreach (var block in detector.GetNearbyBlocks())
        {
            DirtBlock neighbor = block.GetComponent<DirtBlock>();
            if (neighbor != null && neighbor.seeded)
            {
                neighbor.CheckForSeededLine();
            }
        }
    }

    /// <summary>
    /// Call this to seed the block.
    /// This acts as the "event trigger".
    /// </summary>
    public void Seed()
    {
        if (seeded) return;
        seeded = true;
        StartCoroutine(DelayedSeedCheck());
    }

    private IEnumerator DelayedSeedCheck()
    {
        // Wait a short delay so physics triggers update
        yield return new WaitForSeconds(0.05f);
        CheckForSeededLine();
    }

    /// <summary>
    /// Check for lines of seeded blocks in 3D space
    /// </summary>
    //private void CheckForSeededLine()
    //{
    //    if (!seeded) return;
    //    Debug.Log("Checking line");
    //    Vector3[] axes = { Vector3.right, Vector3.forward, Vector3.up };

    //    foreach (Vector3 dir in axes)
    //    {
    //        List<DirtBlock> line = new List<DirtBlock> { this };
    //        line.AddRange(GetSeededInDirection(dir, 2));
    //        line.AddRange(GetSeededInDirection(-dir, 2));

    //        if (line.Count >= 3)
    //        {
    //            Debug.Log("Line found");
    //            DestroyLine(line);
    //            return; // Stop after destroying one line per event
    //        }
    //    }
    //}

    //private void FixedUpdate()
    //{
    //    CheckForSeededLine();
    //}

    private void CheckForSeededLine()
    {
        //Debug.Log("Checking line");
        if (!seeded) return;

        HashSet<DirtBlock> connected = new HashSet<DirtBlock>();
        CollectConnectedSeededBlocks(this, connected);
        //Debug.Log($"{connected.Count}");
        if (connected.Count >= 3)
        {
            Debug.Log($"Match found with {connected.Count} blocks!");
            foreach (var block in connected)
            {
                Destroy(block.gameObject);
            }
        }
    }

    /// <summary>
    /// Recursively collect all adjacent seeded dirt blocks (6-directional check)
    /// </summary>
    private void CollectConnectedSeededBlocks(DirtBlock block, HashSet<DirtBlock> collected)
    {
        if (block == null || collected.Contains(block) || !block.seeded) return;
        collected.Add(block);

        foreach (var neighborObj in block.detector.GetNearbyBlocks())
        {
            DirtBlock neighbor = neighborObj.GetComponent<DirtBlock>();
            if (neighbor == null || !neighbor.seeded) continue;

            //Vector3 a = RoundToGrid(block.transform.position);
            //Vector3 b = RoundToGrid(neighbor.transform.position);
            Vector3 a = block.transform.position;
            Vector3 b = neighbor.transform.position;
            Vector3 diff = b - a;

            //Debug.Log(block.name + " -> " + neighbor.name + " | diff=" + diff);

            if (IsAdjacent(diff, block.transform.position, neighbor.transform.position))
            {
                //Debug.Log(block.name + " considers " + neighbor.name + " adjacent");
                CollectConnectedSeededBlocks(neighbor, collected);
            }
            else
            {
                //Debug.Log(block.name + " rejects " + neighbor.name + " (not adjacent)");
            }
        }
    }

    private bool IsAdjacent(Vector3 diff, Vector3 blockPos, Vector3 neighborPos)
    {
        float epsilon = 0.2f; // tolerance for small float errors

        // Round for easier readability
        Vector3 roundedDiff = new Vector3(
            Mathf.Round(diff.x * 1000f) / 1000f,
            Mathf.Round(diff.y * 1000f) / 1000f,
            Mathf.Round(diff.z * 1000f) / 1000f
        );

        bool adjacentXPos = Mathf.Abs(diff.x - 1f) < epsilon && Mathf.Abs(diff.y) < epsilon && Mathf.Abs(diff.z) < epsilon;
        bool adjacentXNeg = Mathf.Abs(diff.x + 1f) < epsilon && Mathf.Abs(diff.y) < epsilon && Mathf.Abs(diff.z) < epsilon;
        bool adjacentYPos = Mathf.Abs(diff.y - 1f) < epsilon && Mathf.Abs(diff.x) < epsilon && Mathf.Abs(diff.z) < epsilon;
        bool adjacentYNeg = Mathf.Abs(diff.y + 1f) < epsilon && Mathf.Abs(diff.x) < epsilon && Mathf.Abs(diff.z) < epsilon;
        bool adjacentZPos = Mathf.Abs(diff.z - 1f) < epsilon && Mathf.Abs(diff.x) < epsilon && Mathf.Abs(diff.y) < epsilon;
        bool adjacentZNeg = Mathf.Abs(diff.z + 1f) < epsilon && Mathf.Abs(diff.x) < epsilon && Mathf.Abs(diff.y) < epsilon;

        bool isAdjacent = adjacentXPos || adjacentXNeg || adjacentYPos || adjacentYNeg || adjacentZPos || adjacentZNeg;

        //if (!isAdjacent)
        //{
        //    Debug.Log($"IsAdjacent FAILED between block {blockPos} and neighbor {neighborPos} | diff: {roundedDiff}");
        //}
        //else
        //{
        //    Debug.Log($"IsAdjacent PASSED between block {blockPos} and neighbor {neighborPos} | diff: {roundedDiff}");
        //}

        return isAdjacent;
    }

    private Vector3 RoundToGrid(Vector3 pos, float gridSize = 1f)
    {
        return new Vector3(
            Mathf.Round(pos.x / gridSize) * gridSize,
            Mathf.Round(pos.y / gridSize) * gridSize,
            Mathf.Round(pos.z / gridSize) * gridSize
        );
    }

    private List<DirtBlock> GetSeededInDirection(Vector3 direction, int maxDistance)
    {
        List<DirtBlock> result = new List<DirtBlock>();

        foreach (var block in detector.GetNearbyBlocks())
        {
            DirtBlock dirt = block.GetComponent<DirtBlock>();
            if (dirt == null || !dirt.seeded || dirt == this) continue;

            Vector3 diff = dirt.transform.position - transform.position;
            float dist = diff.magnitude;

            // Roughly in the correct direction and within distance
            if (Vector3.Dot(diff.normalized, direction) > 0.7f && dist <= maxDistance + 0.15f)
            {
                result.Add(dirt);
            }
        }

        return result;
    }

    private void DestroyLine(List<DirtBlock> line)
    {
        foreach (var block in line)
        {
            Debug.Log($"Destroying seeded dirt: {block.name}");
            Destroy(block.gameObject);
        }
    }

    /// <summary>
    /// Public method to snap the block to a position, disable physics, and trigger line checks.
    /// </summary>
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

        // Delay the check slightly after snapping
        StartCoroutine(DelayedStoppedMoving());
        Debug.Log($"{name} snapped to position {position}");
    }

    private IEnumerator DelayedStoppedMoving()
    {
        yield return new WaitForSeconds(0.05f);
        OnStoppedMoving();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Seed"))
        {
            Seed();
        }
    }
}
