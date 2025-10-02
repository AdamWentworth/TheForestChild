using System;
using UnityEngine;
using System.Collections.Generic;

public class DirtBlock : MonoBehaviour
{
    private BlockDetector detector;
    private Rigidbody rb;
    private bool wasMoving = false;
    private Renderer rend;

    [Header("Dirt Properties")]
    public bool seeded = false;

    private void Awake()
    {
        detector = GetComponent<BlockDetector>();
        detector.SetTargetTag("Dirt");
        rb = GetComponent<Rigidbody>();
    }

    private void OnTriggerEnter(Collider other)
    {
        Waterway water = other.GetComponent<Waterway>();
        if (water != null)
        {
            // Check if this dirt block is above the waterway
            if (transform.position.y > other.transform.position.y)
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
            water.ResetToWater();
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
        seeded = true;
        rend.material.color = Color.green;
        CheckForSeededLine();
    }

    /// <summary>
    /// Check for lines of seeded blocks in 3D space
    /// </summary>
    private void CheckForSeededLine()
    {
        if (!seeded) return;

        Vector3[] axes = { Vector3.right, Vector3.forward, Vector3.up };

        foreach (Vector3 dir in axes)
        {
            List<DirtBlock> line = new List<DirtBlock> { this };
            line.AddRange(GetSeededInDirection(dir, 2));
            line.AddRange(GetSeededInDirection(-dir, 2));

            if (line.Count >= 3)
            {
                DestroyLine(line);
                return; // Stop after destroying one line per event
            }
        }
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
            if (Vector3.Dot(diff.normalized, direction) > 0.9f && dist <= maxDistance + 0.1f)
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
}
