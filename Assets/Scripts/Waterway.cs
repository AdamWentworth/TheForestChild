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

    private void Awake()
    {
        originalTag = gameObject.tag;
        detector = GetComponent<BlockDetector>();
        detector.SetTargetTag(originalTag);
        rend = GetComponent<Renderer>();
    }

    private void Start()
    {
        StartCoroutine(DelayedInitialCheck());
    }

    private IEnumerator DelayedInitialCheck()
    {
        yield return null; // wait 1 frame
        // Add already-overlapping neighbors
        detector.ForEachNearbyBlock(block =>
        {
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
        {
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

        if (!flooded && transform.position.y <= neighbor.transform.position.y + epsilon && gameObject.tag == originalTag)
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

    private bool IsConnectedToSource()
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

        flooded = true;
        rend.material.color = Color.blue;
        //Debug.Log($"{name} is now flooded!");
        OnFlooded?.Invoke(this); // notify neighbors

        floodCoroutine = null;
    }

    public void Dry()
    {
        if (flooded)
        {
            flooded = false;
            rend.material.color = new Color(0.87f, 0.72f, 0.53f, 1f);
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
}
