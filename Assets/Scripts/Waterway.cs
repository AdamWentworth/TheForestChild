using System;
using UnityEngine;
using System.Collections;

public class Waterway : MonoBehaviour
{
    private string originalTag;
    private BlockDetector detector;

    [Header("Water Properties")]
    public bool flooded = false;  // Is this block currently flooded?
    public bool source = false;   // Is this block a water source?
    public float autoDryTime = 0.25f;        // Time in seconds until a non-source block dries
    private float dryTimer = 0f;          // Current countdown

    // Events to notify neighbors
    public event Action<Waterway> OnFlooded;
    public event Action<Waterway> OnDried;

    private void Awake()
    {
        originalTag = gameObject.tag;
        detector = GetComponent<BlockDetector>();
        detector.SetTargetTag(originalTag);

        // Subscribe to neighbors' events
        detector.ForEachNearbyBlock(block =>
        {
            Waterway neighbor = block.GetComponent<Waterway>();
            if (neighbor != null)
            {
                neighbor.OnFlooded += NeighborFlooded;
                neighbor.OnDried += NeighborDried;
            }
        });

        if (source)
        {
            Flood();
        }
    }

    private void NeighborFlooded(Waterway neighbor)
    {
        // Only flood if this block is same or lower level
        if (!flooded && transform.position.y <= neighbor.transform.position.y)
        {
            Flood();
        }
    }

    private void NeighborDried(Waterway neighbor)
    {
        // Start dry timer if no other neighbors are flooding
        if (!source)
        {
            bool hasFloodedNeighbor = false;
            detector.ForEachNearbyBlock(block =>
            {
                Waterway w = block.GetComponent<Waterway>();
                if (w != null && w.flooded && transform.position.y <= w.transform.position.y)
                    hasFloodedNeighbor = true;
            });

            if (!hasFloodedNeighbor)
            {
                StartDryTimer();
            }
        }
    }

    private void StartDryTimer()
    {
        if (!flooded) return;
        dryTimer = 0f;
        // Use a coroutine to handle timing
        StopAllCoroutines();
        StartCoroutine(DryCountdown());
    }

    private System.Collections.IEnumerator DryCountdown()
    {
        while (dryTimer < autoDryTime)
        {
            dryTimer += Time.deltaTime;
            yield return null;
        }
        Dry();
    }

    public void Flood()
    {
        if (!flooded)
        {
            flooded = true;
            Debug.Log($"{name} is now flooded!");
            OnFlooded?.Invoke(this);
        }
    }

    public void Dry()
    {
        if (flooded)
        {
            flooded = false;
            Debug.Log($"{name} has dried!");
            OnDried?.Invoke(this);
        }
    }

    public void BlockWithDirt()
    {
        if (gameObject.tag != "Dirt")
        {
            gameObject.tag = "Dirt";
            Debug.Log($"{name} is blocked (tag changed to Dirt).");
            Dry();
        }
    }

    public void ResetToWater()
    {
        if (gameObject.tag != originalTag)
        {
            gameObject.tag = originalTag;
            Debug.Log($"{name} is unblocked (tag reset to {originalTag}).");
        }
    }
}
