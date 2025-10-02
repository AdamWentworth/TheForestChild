using System;
using System.Collections.Generic;
using UnityEngine;

public class BlockDetector : MonoBehaviour
{
    [SerializeField] private string targetTag = "Block";

    private readonly HashSet<GameObject> nearbyBlocks = new HashSet<GameObject>();

    private void Awake()
    {
        SphereCollider col = GetComponent<SphereCollider>();
        col.isTrigger = true;
    }

    private void Start()
    {
        // Initial check for neighbors when the object spawns
        SphereCollider col = GetComponent<SphereCollider>();
        float radius = col.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);

        Collider[] hits = Physics.OverlapSphere(transform.position, radius);
        foreach (Collider hit in hits)
        {
            if (hit != null && hit.gameObject != gameObject && hit.CompareTag(targetTag))
            {
                nearbyBlocks.Add(hit.gameObject);
            }
        }

        //Debug.Log(nearbyBlocks);
    }

    public void SetTargetTag(string tag)
    {
        targetTag = tag;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(targetTag) && other.gameObject != gameObject)
        {
            nearbyBlocks.Add(other.gameObject);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        //Debug.Log(other.gameObject);
        if (other == null || other.gameObject == null)
            return;

        string otherTag = other.gameObject.tag;

        if (other.CompareTag(targetTag))
        {
            nearbyBlocks.Remove(other.gameObject);
        }
    }

    public IReadOnlyCollection<GameObject> GetNearbyBlocks()
    {
        return nearbyBlocks;
    }

    /// <summary>
    /// Apply a given action to all nearby blocks.
    /// </summary>
    public void ForEachNearbyBlock(Action<GameObject> action)
    {
        //Debug.Log("Block Detector: Checking...");
        foreach (GameObject block in nearbyBlocks)
        {
            if (block != null)
            {
                //Debug.Log("Performing action");
                action(block);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        SphereCollider col = GetComponent<SphereCollider>();
        if (col != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position,
                col.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z));
        }
    }
}
