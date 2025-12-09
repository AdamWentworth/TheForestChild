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
    private Coroutine floodCoroutine;

    // Track neighbor dry handlers so we can unsubscribe correctly
    private readonly Dictionary<Waterway, Action<Waterway>> neighborDriedHandlers =
        new Dictionary<Waterway, Action<Waterway>>();

    // Guard to avoid starting coroutines while shutting down / inactive
    private bool isShuttingDown = false;

    [Header("Water Properties")]
    public bool flooded = false;  // Is this block currently flooded?
    public bool source = false;   // Is this block a water source?
    public float autoDryTime = 0.25f;        // Time in seconds until a non-source block dries
    private float dryTimer = 0f;             // Current countdown

    [Header("Flood Settings")]
    public float floodDelay = 0.2f; // seconds before this block actually floods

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

        detector.ForEachNearbyBlock(block =>
        {
            if (block == null)
                return;

            Waterway neighbor = block.GetComponent<Waterway>();
            if (neighbor != null)
            {
                SubscribeToNeighbor(neighbor);

                // If neighbor is already flooded, try flood immediately
                if (neighbor.flooded)
                    TryFloodFromNeighbor(neighbor);
            }
        });

        if (source)
            Flood();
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
        if (neighbor == null || neighbor == this)
            return;

        // Already subscribed
        if (neighborDriedHandlers.ContainsKey(neighbor))
            return;

        Action<Waterway> driedHandler = w => CheckDryCondition();
        neighborDriedHandlers[neighbor] = driedHandler;

        neighbor.OnFlooded += TryFloodFromNeighbor;
        neighbor.OnDried += driedHandler;
    }

    private void UnsubscribeFromNeighbor(Waterway neighbor)
    {
        if (neighbor == null || neighbor == this)
            return;

        neighbor.OnFlooded -= TryFloodFromNeighbor;

        if (neighborDriedHandlers.TryGetValue(neighbor, out var driedHandler))
        {
            neighbor.OnDried -= driedHandler;
            neighborDriedHandlers.Remove(neighbor);
        }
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

        bool canFlood =
            myY <= neighborY + epsilon ||
            neighborIsPipe;

        if (canFlood && (gameObject.tag == originalTag || isPipe))
        {
            Flood();
        }
    }

    private void CheckDryCondition()
    {
        if (source || !flooded || isShuttingDown)
            return;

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
        if (!flooded || isShuttingDown || !isActiveAndEnabled)
            return;

        dryTimer = 0f;

        // Kill any running coroutines and clear handles
        StopAllCoroutines();
        periodicDryCheckCoroutine = null;
        floodCoroutine = null;

        StartCoroutine(DryCountdown());
        StartPeriodicDryCheck(); // start periodic dry check while dry
    }

    private IEnumerator DryCountdown()
    {
        while (dryTimer < autoDryTime && !isShuttingDown && isActiveAndEnabled)
        {
            dryTimer += Time.deltaTime;
            yield return null;
        }

        if (!isShuttingDown && isActiveAndEnabled && !IsConnectedToSource())
            Dry();
    }

    public void Flood()
    {
        if (isShuttingDown || !isActiveAndEnabled)
            return;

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
        if (!isShuttingDown && isActiveAndEnabled && CompareTag(originalTag))
        {
            flooded = true;
            UpdateMaterial();
            OnFlooded?.Invoke(this); // notify neighbors
        }

        floodCoroutine = null;
    }

    public void Dry()
    {
        if (!flooded)
            return;

        // Ensure the state is at least consistent even when shutting down,
        // but do not start new coroutines.
        flooded = false;
        UpdateMaterial();

        if (isShuttingDown || !isActiveAndEnabled)
            return;

        OnDried?.Invoke(this); // notify neighbors

        detector.ForEachNearbyBlock(block =>
        {
            if (block == null) return;

            Waterway neighbor = block.GetComponent<Waterway>();
            if (neighbor != null && neighbor != this)
                neighbor.CheckDryCondition();
        });

        StartPeriodicDryCheck(); // start dry updates
    }

    public void BlockWithDirt()
    {
        if (gameObject.tag != "Dirt")
        {
            gameObject.tag = "Dirt";
            Dry();
        }
    }

    public void ResetToWater()
    {
        if (gameObject.tag != originalTag)
        {
            gameObject.tag = originalTag;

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
                    TryFloodFromNeighbor(neighbor);
            });
        }
    }

    private void StartPeriodicDryCheck()
    {
        if (isShuttingDown || !isActiveAndEnabled)
            return;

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
        while (!flooded && !isShuttingDown && isActiveAndEnabled)
        {
            bool hasNearbyDirt = false;
            detector.ForEachNearbyBlock(block =>
            {
                if (block == null) return;
                if (block.CompareTag("Dirt"))
                    hasNearbyDirt = true;
            });

            if (!hasNearbyDirt)
            {
                ResetToWater();

                if (IsConnectedToSource())
                {
                    Flood();
                    break; // stop periodic check after flooding
                }
            }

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

    private void BeginShutdown()
    {
        if (source)
        {
            source = false;
        }
        Dry();
        if (isShuttingDown)
            return;

        isShuttingDown = true;

        StopAllCoroutines();
        periodicDryCheckCoroutine = null;
        floodCoroutine = null;

        // Unsubscribe from all neighbors we know about
        if (neighborDriedHandlers.Count > 0)
        {
            var neighbors = new List<Waterway>(neighborDriedHandlers.Keys);
            foreach (var neighbor in neighbors)
            {
                if (neighbor != null)
                {
                    neighbor.OnFlooded -= TryFloodFromNeighbor;

                    if (neighborDriedHandlers.TryGetValue(neighbor, out var driedHandler))
                        neighbor.OnDried -= driedHandler;
                }
            }

            neighborDriedHandlers.Clear();
        }
    }

    private void OnDisable()
    {
        BeginShutdown();
    }

    private void OnDestroy()
    {
        // IMPORTANT: do NOT call Dry() here — it can start coroutines.
        //Dry();
        BeginShutdown();
    }
}
