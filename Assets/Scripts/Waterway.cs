// Waterway.cs

using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Waterway : MonoBehaviour
{
    private string originalTag;
    private BlockDetector detector;
    private Renderer rend;
    private Coroutine periodicDryCheckCoroutine;

    [Header("Water Properties")]
    public bool flooded = false;  // Is this block currently flooded?
    public bool source = false;   // Is this block a water source?
    public float autoDryTime = 0.25f;        // Time in seconds until a non-source block dries
    private float dryTimer = 0f;          // Current countdown

    [Header("Flood Settings")]
    public float floodDelay = 0.2f; // seconds before this block actually floods
    private Coroutine floodCoroutine;

    // Events for neighbors
    public event Action<Waterway> OnFlooded;
    public event Action<Waterway> OnDried;

    [Header("Materials")]
    public Material dryMaterial;
    public Material floodedMaterial;

    private void Awake()
    {
        originalTag = gameObject.tag;
        detector = GetComponent<BlockDetector>();
        // If this is a pipe, make it detect water blocks instead of other pipes
        if (originalTag == "Pipe")
            detector.SetTargetTag("Water");
        else
            detector.SetTargetTag(originalTag);
        rend = GetComponent<Renderer>();
    }

    private void Start()
    {
        UpdateMaterial();
        StartCoroutine(DelayedInitialCheck());
    }

    private IEnumerator DelayedInitialCheck()
    {
        yield return null; // wait 1 frame

        //Debug.Log($"{name}: Starting DelayedInitialCheck. Nearby blocks count: {detector.GetNearbyBlocks().Count}");
        //detector.RefreshNearbyBlocks();

        // Add already-overlapping neighbors
        detector.ForEachNearbyBlock(block =>
        {
            if (block == null)
            {
                //Debug.Log($"{name}: Skipping null block.");
                return;
            }

            Waterway neighbor = block.GetComponent<Waterway>();
            if (neighbor != null)
            {
                //Debug.Log($"{name}: Found neighbor {neighbor.name} with tag {neighbor.gameObject.tag}, flooded: {neighbor.flooded}");

                SubscribeToNeighbor(neighbor);

                // If neighbor is already flooded, try flood immediately
                if (neighbor.flooded)
                {
                    //Debug.Log($"{name}: Neighbor {neighbor.name} is flooded, trying to flood from neighbor...");
                    TryFloodFromNeighbor(neighbor);
                }
            }
            else
            {
                //Debug.Log($"{name}: Block {block.name} has no Waterway component.");
            }
        });

        if (source)
        {
            //Debug.Log($"{name}: Is source, calling Flood()");
            Flood();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Waterway neighbor = other.GetComponent<Waterway>();
        if (neighbor != null)
        {
            SubscribeToNeighbor(neighbor);

            if (neighbor.flooded)
                TryFloodFromNeighbor(neighbor);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Waterway neighbor = other.GetComponent<Waterway>();
        if (neighbor != null)
        {
            UnsubscribeFromNeighbor(neighbor);

            if (!source)
                CheckDryCondition();
        }
    }

    private void SubscribeToNeighbor(Waterway neighbor)
    {
        neighbor.OnFlooded += TryFloodFromNeighbor;
        neighbor.OnDried += (w) => CheckDryCondition();
    }

    private void UnsubscribeFromNeighbor(Waterway neighbor)
    {
        neighbor.OnFlooded -= TryFloodFromNeighbor;
        neighbor.OnDried -= (w) => CheckDryCondition();
    }

    private void TryFloodFromNeighbor(Waterway neighbor)
    {
        float epsilon = 0.2f; // allow small height difference tolerance

        // Skip if already flooded
        if (flooded)
            return;

        // Allow pipes to flood even if their tag differs
        bool isPipe = originalTag == "Pipe";
        bool neighborIsPipe = neighbor.CompareTag("Pipe");

        float myY = transform.position.y;
        float neighborY = neighbor.transform.position.y;

        // Check if flooding is allowed based on height or pipe rules
        bool canFlood =
            myY <= neighborY + epsilon ||
            neighborIsPipe;

        // Normal waterways only flood from equal/lower neighbors.
        // Pipes can carry water upward.

        // DEBUG INFO
        //Debug.Log(
        //    $"{name}: Checking flood from {neighbor.name}\n" +
        //    $"- Self tag: {gameObject.tag}, Original tag: {originalTag}, IsPipe: {isPipe}\n" +
        //    $"- Neighbor tag: {neighbor.gameObject.tag}, NeighborIsPipe: {neighborIsPipe}\n" +
        //    $"- MyY: {myY:F2}, NeighborY: {neighborY:F2}, Epsilon: {epsilon}\n" +
        //    $"- canFlood: {canFlood}"
        //);

        if (canFlood && (gameObject.tag == originalTag || isPipe))
        {
            Flood();
        }
    }

    private void CheckDryCondition()
    {
        if (source || !flooded) return;

        if (!IsConnectedToSource())
            StartDryTimer();
    }

    public bool IsConnectedToSource()
    {
        HashSet<Waterway> visited = new HashSet<Waterway>();
        Queue<Waterway> queue = new Queue<Waterway>();

        queue.Enqueue(this);
        visited.Add(this);

        while (queue.Count > 0)
        {
            Waterway current = queue.Dequeue();

            if (current.source)
                return true;

            current.detector.ForEachNearbyBlock(block =>
            {
                if (block == null) return;

                Waterway neighbor = block.GetComponent<Waterway>();
                if (neighbor != null && neighbor.flooded && !visited.Contains(neighbor))
                {
                    visited.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            });
        }

        return false;
    }

    private void StartDryTimer()
    {
        if (!flooded) return;
        dryTimer = 0f;
        StopAllCoroutines();
        StartCoroutine(DryCountdown());
        StartPeriodicDryCheck(); // start periodic dry check while dry
    }

    private IEnumerator DryCountdown()
    {
        while (dryTimer < autoDryTime)
        {
            dryTimer += Time.deltaTime;
            yield return null;
        }
        if (!IsConnectedToSource())
            Dry();
    }

    public void Flood()
    {
        if (!flooded)
        {
            StopPeriodicDryCheck(); // stop periodic dry check while flooding

            // Cancel any existing flood coroutine
            if (floodCoroutine != null)
                StopCoroutine(floodCoroutine);

            floodCoroutine = StartCoroutine(FloodDelayed());
        }
    }

    private IEnumerator FloodDelayed()
    {
        yield return new WaitForSeconds(floodDelay);

        // Only flood if this object is NOT tagged "Dirt"
        if (CompareTag(originalTag))
        {
            flooded = true;
            UpdateMaterial();
            // Debug.Log($"{name} is now flooded!");
            OnFlooded?.Invoke(this); // notify neighbors
        }

        floodCoroutine = null;
    }

    public void Dry()
    {
        if (flooded)
        {
            flooded = false;
            UpdateMaterial();
            //Debug.Log($"{name} has dried!");
            OnDried?.Invoke(this); // notify neighbors
            detector.ForEachNearbyBlock(block =>
            {
                if (block == null) return;

                Waterway neighbor = block.GetComponent<Waterway>();
                //Debug.Log($"{neighbor} check dry condition");
                if (neighbor != null && neighbor != this)
                {
                    neighbor.CheckDryCondition();
                }
            });

            StartPeriodicDryCheck(); // start dry updates
        }
    }

    public void BlockWithDirt()
    {
        //Debug.Log($"{name} Block with Dirt!");
        if (gameObject.tag != "Dirt")
        {
            gameObject.tag = "Dirt";
            //Debug.Log($"{name} is blocked (tag changed to Dirt).");
            Dry();
        }
    }

    public void ResetToWater()
    {
        if (gameObject.tag != originalTag)
        {
            gameObject.tag = originalTag;
            //Debug.Log($"{name} is unblocked (tag reset to {originalTag}).");

            if (source)
            {
                Flood();
                return;
            }

            // After unblocking, try flooding again if any neighbors are flooded
            detector.ForEachNearbyBlock(block =>
            {
                Waterway neighbor = block.GetComponent<Waterway>();
                if (neighbor != null && neighbor.flooded)
                {
                    TryFloodFromNeighbor(neighbor);
                }
            });
        }
    }

    private void StartPeriodicDryCheck()
    {
        if (periodicDryCheckCoroutine == null)
            periodicDryCheckCoroutine = StartCoroutine(PeriodicDryCheck());
    }

    private void StopPeriodicDryCheck()
    {
        if (periodicDryCheckCoroutine != null)
        {
            StopCoroutine(periodicDryCheckCoroutine);
            periodicDryCheckCoroutine = null;
        }
    }

    private IEnumerator PeriodicDryCheck()
    {
        while (!flooded)
        {
            // Check if any neighboring dirt blocks exist
            bool hasNearbyDirt = false;
            detector.ForEachNearbyBlock(block =>
            {
                if (block == null) return;
                if (block.CompareTag("Dirt"))
                    hasNearbyDirt = true;
            });

            if (!hasNearbyDirt)
            {
                // No dirt blocking, reset tag and attempt to flood
                ResetToWater();
                // No dirt blocking, check for connection to a source
                if (IsConnectedToSource())
                {
                    Flood();
                    yield break; // stop periodic check after flooding
                }
            }

            // Check every 0.5 seconds (adjust as needed)
            yield return new WaitForSeconds(1f);
        }

        periodicDryCheckCoroutine = null;
    }

    private void UpdateMaterial()
    {
        if (rend == null) return;

        if (flooded)
            rend.material = floodedMaterial != null ? floodedMaterial : rend.material;
        else
            rend.material = dryMaterial != null ? dryMaterial : rend.material;
    }

    private void OnDestroy()
    {
        Dry();
    }
}
