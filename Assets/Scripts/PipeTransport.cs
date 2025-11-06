using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Collider))]
public class PipeTransport : MonoBehaviour
{
    [Header("Pipe Settings")]
    public float travelSpeed = 15f;

    private BoxCollider pipeCollider;
    [SerializeField] Transform startEmpty;
    [SerializeField] Transform endEmpty;

    // Keep track of players currently moving through this pipe
    private HashSet<Transform> transportingPlayers = new HashSet<Transform>();
    private Dictionary<Transform, Vector3> playerTargetEnds = new Dictionary<Transform, Vector3>();

    private void Awake()
    {
        pipeCollider = GetComponent<BoxCollider>();
        if (pipeCollider != null)
        {
            pipeCollider.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        Transform player = other.transform;

        // Ignore if already moving
        if (transportingPlayers.Contains(player))
        {
            Debug.Log($"{player.name} entered pipe but is already transporting. Ignoring.");
            return;
        }

        // Compare distances to determine entry point
        float distToStart = Vector3.Distance(player.position, startEmpty.position);
        float distToEnd = Vector3.Distance(player.position, endEmpty.position);

        Transform from, to;

        if (distToStart < distToEnd)
        {
            from = startEmpty;
            to = endEmpty;
            Debug.Log($"{player.name} entered near START, moving to END");
        }
        else
        {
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
        if (!other.CompareTag("Player")) return;

        Transform player = other.transform;
        Rigidbody rb = player.GetComponent<Rigidbody>();
        //if (transportingPlayers.Contains(player))
        //{
        //    transportingPlayers.Remove(player);
        //    playerTargetEnds.Remove(player);
        //    Debug.Log($"{player.name} exited pipe. Now can be detected again.");
        //}
        //pipeCollider.enabled = true;
        if (rb != null)
            rb.isKinematic = false;
    }

    private IEnumerator MoveThroughPipe(Transform player, Transform start, Transform end)
    {
        Rigidbody rb = player.GetComponent<Rigidbody>();
        Vector3 originalScale = player.localScale;
        if (rb != null)
            rb.isKinematic = true;

        // Shrink player so not visible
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

        // Player has reached the end, now allow the pipe to detect again
        transportingPlayers.Remove(player);
        playerTargetEnds.Remove(player);
        pipeCollider.enabled = true;

        Debug.Log($"{player.name} finished moving through pipe, collider re-enabled.");
    }

    private Vector3 GetPipeEndPoint(int direction)
    {
        float halfLength = transform.localScale.y * 0.5f;
        return transform.position + transform.up * direction * halfLength;
    }
}
