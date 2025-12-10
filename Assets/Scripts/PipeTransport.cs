using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Collider))]
public class PipeTransport : MonoBehaviour
{
    [Header("Pipe Settings")]
    public float travelSpeed = 15f;         // Speed at which player travels through the pipe
    public string allowedTag = "Player";    // Only objects with this tag can enter
    public string allowedLayer;             // Optional layer filter

    private BoxCollider pipeCollider;
    [SerializeField] Transform startEmpty;
    [SerializeField] Transform endEmpty;

    [Header("Direction Control")]
    public bool oneWay = false;
    public enum PipeDirection { StartToEnd, EndToStart }
    public PipeDirection allowedDirection = PipeDirection.StartToEnd;
    public bool oneTimeUse = false;
    public bool used = false;               // Tracks if the pipe has been used

    [Header("Pipe Exit Settings")]
    public float exitForce = 0f;            // Impulse applied to player on exit

    [Header("Waterway References (Optional)")]
    [SerializeField] private Waterway startWaterway;
    [SerializeField] private Waterway endWaterway;
    private Waterway bottomWaterway;
    private Waterway topWaterway;

    [Header("Pipe Materials")]
    public Material dryMaterial;
    public Material floodedMaterial;
    public Material usedMaterial;

    private Renderer rend;
    private bool isFlooded = false;

    // Keep track of players currently moving through this pipe
    private HashSet<Transform> transportingPlayers = new HashSet<Transform>();
    private Dictionary<Transform, Vector3> playerTargetEnds = new Dictionary<Transform, Vector3>();

    private void Awake()
    {
        rend = GetComponent<Renderer>();
        rend.material = dryMaterial;
        pipeCollider = GetComponent<BoxCollider>();
        if (pipeCollider != null)
        {
            pipeCollider.isTrigger = true;
        }
    }

    private void Start()
    {
        // Determine which end is lower to assign bottom/top waterways
        if (startEmpty.position.y < endEmpty.position.y)
        {
            bottomWaterway = startWaterway;
            topWaterway = endWaterway;
        }
        else
        {
            bottomWaterway = endWaterway;
            topWaterway = startWaterway;
        }
    }

    private void Update()
    {
        bool startFlooded = startWaterway != null && startWaterway.flooded;

        // Visuals based on start waterway
        rend.material = startFlooded ? floodedMaterial : dryMaterial;
        if (used)
        {
            rend.material = usedMaterial;
        }

        // Propagate flooding/drying to the end
        if (startFlooded)
        {
            // Start flooded, flood end and make it a source
            if (endWaterway != null)
            {
                FloodEnd(endWaterway);
                endWaterway.source = true;
            }
        }
        else
        {
            // Start dry, dry end and remove source
            if (endWaterway != null)
            {
                DryEnd(endWaterway);
                endWaterway.source = false;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used && oneTimeUse)
        {
            return;
        }

        NemuPlayerController nemu = other.GetComponent<NemuPlayerController>();
        if (nemu != null)
        {
            VineLatchController vineLatchController = nemu.GetComponent<VineLatchController>();
            if (nemu.heldBlock || vineLatchController.isSwinging)
            {
                return;
            }
        }

        if (!other.CompareTag(allowedTag)) return;

        // Convert allowed layer string to int
        int allowedLayerIndex = LayerMask.NameToLayer(allowedLayer);

        // Check if the object's layer matches
        if (other.gameObject.layer != allowedLayerIndex && allowedLayer != "")
        {
            // Not the right layer, ignore
            return;
        }

        Transform player = other.transform;

        // Ignore if already moving
        if (transportingPlayers.Contains(player))
        {
            Debug.Log($"{player.name} entered pipe but is already transporting. Ignoring.");
            return;
        }

        // Determine closest pipe end
        float distToStart = Vector3.Distance(player.position, startEmpty.position);
        float distToEnd = Vector3.Distance(player.position, endEmpty.position);

        Transform from, to;

        if (distToStart < distToEnd)
        {
            // --- ONE WAY CHECK (Start  End only) ---
            if (oneWay && allowedDirection == PipeDirection.EndToStart)
                return;

            from = startEmpty;
            to = endEmpty;
            Debug.Log($"{player.name} entered near START, moving to END");
        }
        else
        {
            // --- ONE WAY CHECK (End  Start only) ---
            if (oneWay && allowedDirection == PipeDirection.StartToEnd)
                return;

            from = endEmpty;
            to = startEmpty;
            Debug.Log($"{player.name} entered near END, moving to START");
        }

        transportingPlayers.Add(player);
        playerTargetEnds[player] = to.position;

        StartCoroutine(MoveThroughPipe(player, from, to));
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(allowedTag)) return;

        Transform player = other.transform;
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
            rb.isKinematic = false;
    }

    private IEnumerator MoveThroughPipe(Transform player, Transform start, Transform end)
    {
        Rigidbody rb = player.GetComponent<Rigidbody>();
        Vector3 originalScale = player.localScale;
        if (rb != null)
            rb.isKinematic = true;

        // Shrink for invisibility
        player.localScale = Vector3.zero;

        // Align rotation along pipe direction
        Vector3 direction = (end.position - start.position).normalized;
        player.rotation = Quaternion.LookRotation(direction);

        float distance = Vector3.Distance(start.position, end.position);
        float duration = distance / travelSpeed;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            player.position = Vector3.Lerp(start.position, end.position, t);
            yield return null;
        }

        // Restore original scale and physics
        player.localScale = originalScale;

        if (rb != null)
            rb.isKinematic = false;

        // Push player forward slightly
        if (rb != null)
        {
            Vector3 exitDirection = (end.position - start.position).normalized;
            rb.AddForce(exitDirection * exitForce, ForceMode.Impulse);
        }

        // Player has reached the end, now allow the pipe to detect again
        transportingPlayers.Remove(player);
        playerTargetEnds.Remove(player);
        pipeCollider.enabled = true;

        Debug.Log($"{player.name} finished moving through pipe, collider re-enabled.");
        if (oneTimeUse)
        {
            used = true;
        }
    }

    /// <summary>
    /// Helper to flood the other end.
    /// </summary>
    private void FloodEnd(Waterway target)
    {
        if (target != null && !target.flooded)
        {
            target.Flood();
            target.flooded = true;
        }
    }

    private void DryEnd(Waterway target)
    {
        if (target != null && target.flooded)
        {
            target.Dry();
            target.flooded = false;
        }
    }

    private Vector3 GetPipeEndPoint(int direction)
    {
        float halfLength = transform.localScale.y * 0.5f;
        return transform.position + transform.up * direction * halfLength;
    }
}
